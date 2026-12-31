using System;
using UnityEngine;

namespace PinkCompanion {
    public partial class CompanionUI {
        enum CareEvent { None, Pollen, Heat, Period, Cold }
        [Serializable] sealed class HealthMemory {
            public int season=-1, meal=-1, repeats, air, water=-1, cared;
            public float heat, outdoors, pollen, rest, manualOff;
            public bool cold, lamp;
            public int eventSeason=-1,lastMeal=-1;
            public CareEvent episode;
            public float remaining;
            public bool comforted;
        }
        const string HealthKey="home.care.v1";
        public const float CareDuration=5*60;
        const float RecoveryLength=DayDuration+SleepDuration;
        HealthMemory care=new HealthMemory();
        public bool Cold=>care.cold;
        public bool Allergic=>care.episode==CareEvent.Pollen&&!care.comforted;
        public bool Period=>care.episode==CareEvent.Period;
        public float CareSeconds=>care.remaining;
        public bool Comforted=>care.comforted;
        public int AirMode=>care.air;
        public float Heat=>care.heat;
        public float RestProgress=>care.rest/RecoveryLength;
        public int RepeatedMeals=>care.repeats;
        public bool TiredOfFood=>care.repeats>=3&&care.meal<2;
        bool winterWet,orderedByPlayer,airTarget;
        float autoDelay;
        string careNotice;
        bool BedJob=>task==DayTask.Nap||task==DayTask.Recover;
        bool Recovering=>Observing&&task==DayTask.Recover&&phase==Stage.Activity;
        bool QuietCare=>HasShawl||care.episode!=CareEvent.None;
        DayTask arrivalJob;
        string AirLabel=>care.air!=0?"关空调":Cold||SeasonIndex==3?"开暖气":"开空调";
        static bool DirectJob(DayTask j)=>j==DayTask.PlayPom||j==DayTask.Nap||j>=DayTask.Drink;
#if UNITY_EDITOR
        public void ResetHealthForTest(){
            care=new HealthMemory();autoDelay=0;careNotice=null;SyncCareSeason();ApplyCarePose();
        }
        public void RoundTripHealthForTest(){
            care=JsonUtility.FromJson<HealthMemory>(JsonUtility.ToJson(care));SyncCareSeason();ApplyCarePose();
        }
#endif
        void LoadCare(bool upgrade){
            if(saveHouse)JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(HealthKey,"{}"),care);
            SyncCareSeason();
            if(upgrade){
                double prior=(PlaySeconds%SeasonDuration)*900/SeasonDuration;
                if(Cold)BeginCare(CareEvent.Cold,false);
                else if(SeasonIndex==0&&care.pollen>0)BeginCare(CareEvent.Pollen,false);
                else if(SeasonIndex==1&&Heat>=60)BeginCare(CareEvent.Heat,false);
                else if(SeasonIndex==2&&prior>=150){
                    if(prior<450){
                        BeginCare(CareEvent.Period,false);
                        care.comforted=care.water==care.season;
                    }else care.eventSeason=care.season;
                }
                care.lastMeal=care.meal;
            }
            ApplyCarePose();
        }
        void SaveCare(){
            if(saveHouse)PlayerPrefs.SetString(HealthKey,JsonUtility.ToJson(care));
        }
        void SyncCareSeason(){
            int season=(int)(PlaySeconds/SeasonDuration);
            if(season==care.season)return;
            care.season=season;care.outdoors=care.manualOff=0;
            // A late start carries its own clock over midnight and season boundaries.
            if(care.episode!=CareEvent.Heat)care.heat=0;
            if(!Cold&&care.episode!=CareEvent.Heat)SetAir(0);
        }
        void BeginCare(CareEvent episode,bool record=true){
            care.episode=episode;care.eventSeason=care.season;
            care.remaining=CareDuration;care.comforted=false;
            quietActivityWait=27;
            if(episode==CareEvent.Cold){care.cold=true;care.heat=0;care.rest=0;}
            if(!record)return;
            RecordHealth(episode switch {
                CareEvent.Heat=>DiaryHealth.Heat,CareEvent.Cold=>DiaryHealth.Cold,
                CareEvent.Pollen=>DiaryHealth.Pollen,_=>DiaryHealth.Period
            });
            careNotice=CareRequest();
            SaveCare();
        }
        void FeelBetter(){
            if(care.episode==CareEvent.None||Comforted)return;
            care.comforted=true;careNotice=null;
            if(care.episode==CareEvent.Heat)care.heat=0;
            if(care.episode==CareEvent.Pollen)care.pollen=0;
            if(care.episode==CareEvent.Cold){care.cold=false;care.rest=0;}
            RecordHealth(DiaryHealth.Recovered);SaveCare();
        }
        void EndCare(){
            FeelBetter();
            careNotice=care.episode switch{
                CareEvent.Pollen=>"鼻子不痒了。我把手帕叠好，收在口袋里啦。",
                CareEvent.Heat=>"慢慢凉快下来了。等太阳下山再去散步吧。",
                CareEvent.Cold=>"手脚都暖过来了，可以陪你坐一会儿啦。",
                _=>"现在轻松多啦。谢谢你一直陪着我。"
            };
            if((care.episode==CareEvent.Heat&&SeasonIndex!=1)||(care.episode==CareEvent.Cold&&SeasonIndex!=3))SetAir(0);
            care.heat=0;care.remaining=0;care.episode=CareEvent.None;care.comforted=false;
            SaveCare();
        }
        // Menus, sleep, travel and time off-screen cannot spend the chance to help.
        bool CanTend=>!ActivityOverlay&&!Night&&!ChangingRoom&&!Traveling&&
            (Observing?phase!=Stage.Leaving&&controller.Furniture!=2&&!ConfirmingChoice:
            (tool==0||tool==9||tool==2)&&!controller.Moving&&!controller.Resting);
        void TickHealth(float dt){
            SyncCareSeason();
            bool available=CanTend;
            float active=available?dt:0;
            bool helping=Observing&&!Comforted&&(task==DayTask.Recover&&Cold||task==DayTask.Drink&&Period||
                task==DayTask.Tissue&&Allergic||task==DayTask.Air&&airTarget&&Heat>=60);
            if(care.episode!=CareEvent.None&&!helping){
                care.remaining=Mathf.Max(0,care.remaining-active);
                if(care.remaining<=0&&!Recovering)EndCare();
            }
            double local=PlaySeconds%SeasonDuration;
            if(care.episode==CareEvent.None&&care.eventSeason!=care.season){
                // An open window brings pollen indoors too. Each seasonal story
                // can start once, even if the player never goes to the lake.
                if(SeasonIndex==0){
                    if(Studio.Lake||Studio.Park)care.outdoors+=active;
                    if(care.outdoors>=60||local>=300)BeginCare(CareEvent.Pollen);
                }else if(SeasonIndex==2&&local>=150)BeginCare(CareEvent.Period);
            }
            if((SeasonIndex==1&&care.episode==CareEvent.None&&care.eventSeason!=care.season)||
               care.episode==CareEvent.Heat){
                float old=Heat;
                if(AirMode==1){
                    care.heat=Mathf.Max(0,old-dt*10);
                    if(!Comforted&&care.episode==CareEvent.Heat)FeelBetter();
                }else if(active>0&&(!(Studio.Lake||Studio.Park)||local>=300||care.episode==CareEvent.Heat)){
                    care.heat=Mathf.Min(240,old+active);
                    if(old<60&&Heat>=60){
                        if(care.episode==CareEvent.None)BeginCare(CareEvent.Heat);
                        else care.comforted=false;
                    }
                    if(old<180&&Heat>=180)careNotice="热得有点生气啦！帮我打开卧室的空调，好不好？";
                    else if(old<120&&Heat>=120)careNotice="额头全是汗，头发都贴住了。帮我开空调好吗？";
                }
            }
            care.manualOff=Mathf.Max(0,care.manualOff-active);
            autoDelay=Mathf.Max(0,autoDelay-active);
            if(Observing)quietActivityWait=Mathf.Max(0,quietActivityWait-active);
            ApplyCarePose();
            if(careNotice!=null&&available){
                if(tool==0&&!busy&&!controller.IsSpeaking&&PendingChoices==0){
                    Show(careNotice,true);careNotice=null;
                    controller.React(CompanionAction.None,Heat>=180?CompanionExpression.Angry:
                        QuietCare&&!Comforted?CompanionExpression.Concern:CompanionExpression.Smile,2.3f);
                }else if(Observing&&phase==Stage.Pause){
                    activityText.text=careNotice;careNotice=null;
                }
            }
            TickCareProps(dt);RefreshCareButtons();RefreshCarePrompt();
        }
        void ApplyCarePose(){
            controller.HealthBlush=Allergic?.9f:Cold?.43f:Heat>119&&!Comforted?.3f:0;
            controller.Sick=care.episode==CareEvent.Cold;
            controller.Sneeze=care.episode==CareEvent.Pollen;
            controller.PeriodRest=Period;
            controller.Hot=care.episode==CareEvent.Heat&&Comforted?60:Heat;
            controller.WearingShawl=HasShawl;
            controller.Comforted=Comforted;
        }
        void NoteMeal(){
            int food=(int)servedMeal;
            bool relieved=TiredOfFood&&food!=care.meal;
            bool alreadyUpset=TiredOfFood;
            care.lastMeal=food;ateToday=true;
            if(!orderedByPlayer||food==2){care.repeats=0;care.meal=-1;}
            else{
                care.repeats=care.meal==food?Math.Min(4,care.repeats+1):1;
                care.meal=food;
            }
            if(TiredOfFood){
                controller.SetMood(8);
                activityText.text=food==0?(care.repeats>3?"明天让我选吧……我想吃碗热汤面。":"又是三明治呀……明天换个口味，好不好？"):
                    (care.repeats>3?"布丁还是甜甜的，可我想吃点咸的了。":"喜欢布丁，也不想每顿都吃呀……");
            }else if(relieved){controller.SetMood(1);activityText.text="你记得我想换口味！这一口真好吃。";}
            else if(care.repeats==2)activityText.text="和上次一样呢，下一餐我来挑好不好？";
            if(TiredOfFood&&!alreadyUpset)RecordHealth(DiaryHealth.Upset);
            else RecordMeal(servedMeal);
            SaveCare();
        }
        void AfterSwimming(){
            if(!winterWet)return;
            winterWet=false;
            if(!Cold)BeginCare(CareEvent.Cold);
        }
        // Do not cancel a player request. At the next safe point, care wins
        // over a randomly selected activity, transfer or idle gesture.
        bool TrySelfCare(){
            if(!Observing||!CanTend||ScheduleLocked||autoDelay>0||controller.Moving||controller.Resting||
                daySeconds>=DayDuration&&!Cold&&!interruptedNight||
                phase!=Stage.Pause&&phase!=Stage.Start||phase==Stage.Start&&playerJob)return false;
            if(Cold){CareJob(DayTask.Recover,true);return true;}
            if(Heat>=120&&AirMode!=1&&care.manualOff<=0){
                airTarget=true;CareJob(DayTask.Air,true);return true;
            }
            if(Allergic){
                if(Studio.Park&&ParkDay&&daySeconds<ParkUntil)return false;
                CareJob(DayTask.Tissue,true);return true;
            }
            if(Period&&!Comforted){CareJob(DayTask.Drink,true);return true;}
            return PlanLunch();
        }
        float quietDuration,quietActivityWait;
        int quietLine;
        void SettleDown(){
            controller.EndDayTask();
            task=DayTask.None;playerJob=false;
            quietDuration=UnityEngine.Random.Range(7f,12f);
            int n=quietLine++%3;
            string title=Cold?"暖暖手":Allergic?"揉揉鼻子":Period?"捂着肚子":
                Heat>=60&&!Comforted?"扇扇风":HasShawl?"拢拢毯子":"缓一口气";
            string line=Comforted?ComfortLine(n):Period||Cold||Allergic||Heat>=60?HealthLine(n):
                n==0?"毛毯还暖着，想再披一会儿。":n==1?"把边边拉到肩上，就没有风钻进来啦。":"喜欢这样安安静静地陪着你。";
            SetStage(Stage.Pause,title,line);
        }
        void QuietBreak(){
            if(ScheduleLocked||ConfirmingChoice)return;
            // Spaced-out, gentle activities after relief. Between them the
            // same pose continues, including across the end of a dialogue.
            if(!Cold&&!Allergic&&(Comforted||care.episode==CareEvent.None)&&quietActivityWait<=0&&daySeconds<DayDuration-20){
                quietActivityWait=UnityEngine.Random.Range(36f,54f);
                if(Studio.Kitchen&&LunchDue&&!PlayerLeads){orderedLunch=true;Schedule(DayTask.Eat);return;}
                if(Studio.Level){Schedule(Period||HasShawl||UnityEngine.Random.value<.5f?DayTask.Hug:DayTask.Television);return;}
                if(Studio.Bedroom&&(Period||HasShawl)){CareJob(DayTask.Hug,true);return;}
                if(Period&&!HasShawl){CareJob(DayTask.Wrap,true);return;}
                if(Studio.Lake||Studio.Park){TravelTo(2);return;}
                CareJob(DayTask.Drink,true);return;
            }
            SettleDown();
        }
        static int CareRoom(DayTask j)=>j switch{
            DayTask.Air or DayTask.Recover or DayTask.Nap or DayTask.Hug or DayTask.Wrap=>1,
            DayTask.Dry or DayTask.Brush or DayTask.Wipe=>4,
            _=>-1
        };
        void CareJob(DayTask job,bool automatic=false){
            if(ChangingRoom||Night||ActivityOverlay||phase==Stage.Leaving&&Observing)return;
            if(job==DayTask.Wrap&&wrapped){RemoveShawl();return;}
            if(!automatic){if(Observing)PlayerChoice();autoDelay=12;if(job==DayTask.Air)airTarget=AirMode==0;}
            if(job==DayTask.Recover&&!Cold)job=DayTask.Nap;
            int room=Studio.Level&&(job==DayTask.Hug||job==DayTask.Wrap)?2:CareRoom(job);
            if(Studio.Park&&room<0)room=2;
            if(!Observing){
                if(controller.Moving||controller.Resting)return;
                if(tool!=0&&tool!=2)Panel(0);
                if(room>=0&&Studio.RoomId!=room)EnterRoom(room);
                ObserveActivity(job);
            }else{
                CloseChoices();
                if(room>=0&&Studio.RoomId!=room){TravelTo(room);arrivalJob=job;}
                else Schedule(job);
            }
        }
        void BeginRecovery(){
            // The clock advances only by the time newly spent in this bed visit.
            recoveryFrom=care.rest;
            recoveryMinute=daySeconds<DayDuration?360+daySeconds/DayDuration*720:eveningMinute;
            SetAir(2);SetLamp(false);care.cared|=4;
            skipRest.transform.parent.gameObject.SetActive(true);
            clockMinute=-1;
            if(!covered)ToggleQuilt();
            RefreshRecoveryClock();
        }
        float recoveryMinute,recoveryFrom;
        float CareMinute=>Mathf.Repeat(recoveryMinute-360+1440*(care.rest-recoveryFrom)/RecoveryLength,1440)+360;
        void CommitSleepClock(){
            float now=CareMinute;
            if(now<1080){
                if(now<recoveryMinute)seen=0;
                daySeconds=(now-360)/720*DayDuration;
                interruptedNight=false;eveningMinute=bedtimeMinute=1080;
            }else{
                daySeconds=DayDuration;eveningMinute=now;interruptedNight=true;
            }
            skipRest.transform.parent.gameObject.SetActive(false);clockMinute=-1;
            ApplyTime(interruptedNight?NightLight():DuskLight());
        }
        void InterruptRecovery(){
            CommitSleepClock();autoDelay=18;SaveCare();
        }
        void RefreshRecoveryClock(){
            // Show a full local day. Sleeping does not accelerate the seasons.
            int minute=(int)CareMinute%1440;
            float dark=Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Abs(minute-720)-330)/140f));
            Studio.Daylight(Mathf.Clamp01((minute-360)/720f),dark);
            nightShade=dark;
            atmosphere.color=new Color(.085f,.113f,.29f,.47f*dark);
            if(clockMinute==minute)return;
            clockMinute=minute;
            timeLabel.text=$"{seasonNames[SeasonIndex]}   休养  {minute/60:00}:{minute%60:00}";
            activityText.text=$"暖气开着，轻轻地呼吸……已休息 {Mathf.FloorToInt(24*RestProgress)} / 24 小时";
        }
        bool RecoveryTick(float dt){
            care.rest=Mathf.Min(RecoveryLength,care.rest+dt);
            RefreshRecoveryClock();
            if(care.rest<RecoveryLength)return false;
            CommitSleepClock();ateToday=false;FeelBetter();autoDelay=15;
            if(SeasonIndex!=3)SetAir(0);
            careNotice=null;
            SaveCare();return true;
        }
    }
}
