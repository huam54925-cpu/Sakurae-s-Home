using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    public partial class CompanionUI {
        public const float DayDuration=120f,SleepDuration=30f;
        public string ClockText=>timeLabel?timeLabel.text:"";
        float eveningMinute=1080,bedtimeMinute=1080;
        bool interruptedNight;
        public float DaySeconds=>daySeconds;
        public bool Night=>Observing&&phase>=Stage.Nightfall;
        float daySeconds;
        bool ateToday;
        RectTransform timePill;
        Text timeLabel;
        Image atmosphere;
        int clockMinute;
        void BuildClock(){
            var veil=RectOf(canvas.transform,"Light through the day",0,0,0,0);
            veil.anchorMin=Vector2.zero;veil.anchorMax=Vector2.one;
            veil.SetSiblingIndex(safe.GetSiblingIndex());
            atmosphere=veil.gameObject.AddComponent<Image>();
            atmosphere.raycastTarget=false;veil.gameObject.SetActive(false);
            timePill=RectOf(safe,"Time",0,-60,330,62,.5f,1);
            Shape(timePill,PillGlass,32,"box",1.5f).raycastTarget=false;
            clockIcon=Shape(RectOf(timePill,"Sun",-129,0,35,35),"D38B60",0,"sun");
            BuildEveningActions();
            IconButton(timePill,"设置",133,0,54,"settings",OpenPreferences,false);
            timeLabel=Label(timePill,"",0,0,215,50,22,"8B465C",TextAnchor.MiddleCenter);
            timePill.gameObject.SetActive(false);
        }
        void StartClock(){
            clockMinute=-1;
            timePill.gameObject.SetActive(true);
            jobToggle.transform.parent.gameObject.SetActive(true);
            atmosphere.gameObject.SetActive(true);
            ApplyTime(daySeconds>=DayDuration?NightLight():DuskLight());
        }
        float DuskLight()=>Mathf.SmoothStep(0,.38f,(daySeconds-DayDuration+10)/10);
        float NightLight()=>eveningMinute<1320?Mathf.Lerp(.38f,1,(eveningMinute-1080)/130):
            Mathf.SmoothStep(1,0,(eveningMinute-1740)/60);
        // Exit cancels the actor's bed routine, not the hands of the clock.
        // A later visit can play freely until morning without forcing another bed transfer.
        void RememberNight(){
            if(!Night)return;
            interruptedNight=true;ResetEvening();
            if(phase==Stage.GetUp||phase==Stage.Dawn)NewMorning();
        }
        void NewMorning(){
            ClearPlan();daySeconds=0;ateToday=false;interruptedNight=false;clockMinute=-1;seen=0;
            eveningMinute=bedtimeMinute=SunsetMinute;ResetEvening();
        }
#if UNITY_EDITOR
        public void ResetObservationTimeForTest(float seconds=0){
            if(Observing)throw new System.InvalidOperationException("Finish observation before resetting time");
            NewMorning();daySeconds=Mathf.Clamp(seconds,0,DayDuration);
        }
#endif
        void EndClock(){
            bedtimeRequested=false;quickBlend=0;
            timePill.gameObject.SetActive(false);
            atmosphere.gameObject.SetActive(false);
            Studio.RestoreDaylight();
        }
        void ApplyTime(float dark){
            nightShade=dark;RefreshAppearance();
            float progress=daySeconds/DayDuration;
            Studio.Daylight(progress,dark);
            float evening=Mathf.SmoothStep(0,1,(progress-.64f)*3);
            var amber=new Color(1,.50f,.35f,.11f*evening+.05f*Mathf.Max(0,1-progress*5));
            float opacity=Night||Studio.Park||Studio.Lake?.47f:Studio.Bedroom||Studio.Level?.23f:.32f;
            atmosphere.color=Color.Lerp(amber,new Color(.085f,.113f,.29f,opacity),dark);
            SyncEveningActions();
            int minute=360+Mathf.FloorToInt(progress*720);
            if(daySeconds>=DayDuration)minute=Mathf.FloorToInt(eveningMinute)%1440;
            minute-=minute%5;
            if(clockMinute==minute)return;
            clockMinute=minute;
            string period=minute<360||minute>=1140?"夜晚":minute<540?"清晨":minute<690?"上午":minute<810?"午间":minute<990?"午后":"黄昏";
            timeLabel.text=$"{seasonNames[SeasonIndex]}   {period}  {minute/60:00}:{minute%60:00}";
        }
        bool ClockTick(float dt){
            if(phase==Stage.Leaving)return false;
            if(!Night){
                if(ScheduleLocked&&!bedtimeRequested&&(phase==Stage.Pause||phase==Stage.Start&&!playerJob)){
                    ApplyTime(daySeconds>=DayDuration?NightLight():DuskLight());return false;
                }
                if(interruptedNight){
                    eveningMinute+=dt*(eveningMinute<1320?28:480f/SleepDuration);
                    if(eveningMinute>=1800){NewMorning();EnsurePlan();}
                    ApplyTime(interruptedNight?NightLight():0);
                    return false;
                }
                if(daySeconds<DayDuration&&lightsOut>0)ResetEvening();
                daySeconds=Mathf.Min(DayDuration,daySeconds+dt);
                if(daySeconds<DayDuration){ApplyTime(DuskLight());return false;}
                return TickEvening(dt);
            }
            float prev=elapsedDay;
            elapsedDay+=dt;
            float t=elapsedDay;
            switch(phase){
                case Stage.Nightfall: case Stage.BedWalk: case Stage.BedFade: case Stage.LyingDown:
                    eveningMinute=Mathf.Min(SunriseMinute-1,eveningMinute+dt*3);break;
                case Stage.Asleep: eveningMinute=Mathf.Lerp(bedtimeMinute,SunriseMinute,t/SleepDuration);break;
                case Stage.GetUp: eveningMinute=SunriseMinute;break;
            }
            float moon=phase==Stage.Nightfall?Mathf.SmoothStep(Mathf.Lerp(.38f,1,(bedtimeMinute-1080)/130),1,t):
                phase==Stage.GetUp?Mathf.SmoothStep(1,.36f,t/1.73f):phase==Stage.Dawn?Mathf.SmoothStep(.36f,0,t):1;
            ApplyTime(moon);
            void Fade(float intensity){
                fadeSheet.color=new Color(.245f,.169f,.31f,Mathf.SmoothStep(0,1,intensity));
            }
            switch(phase){
                case Stage.Nightfall:
                    Fade(Mathf.Min(t,1.2f-t)/.48f);
                    if(prev<.54f&&t>=.54f){
                        ReleaseActivity();
                        SetBed(0);
                        VisitRoom(1);Studio.SetFree(true);
                        CollectTopics();Refresh();
                        Studio.DayView(32,13,3.13f);
                        task=DayTask.Sleep;
                    }
                    if(t>=1.2f){
                        fadeSheet.gameObject.SetActive(false);
                        controller.Approach(2);
                        SetStage(Stage.BedWalk,"准备休息","被子还带着太阳的味道。");
                    }
                    break;
                case Stage.BedWalk:
                    if(controller.Moving)break;
                    SetStage(Stage.BedFade,"晚安","留一盏小灯就好。");
                    fadeSheet.gameObject.SetActive(true);Fade(0);
                    break;
                case Stage.BedFade:
                    Fade(Mathf.Min(t,.82f-t)/.32f);
                    if(prev<.39f&&t>=.39f){SetBed(2);controller.Tick(0);}
                    if(t>=.82f){
                        fadeSheet.gameObject.SetActive(false);
                        SetStage(Stage.LyingDown,"躺下","明早，想听见鸟叫。");
                    }
                    break;
                case Stage.LyingDown:
                    if(controller.Lying<.999f)break;
                    controller.activity=DayTask.Sleep;
                    controller.activityTime=0;
                    bedtimeMinute=eveningMinute;
                    SetStage(Stage.Asleep,"睡着了","房间里只剩下轻轻的呼吸声。");
                    break;
                case Stage.Asleep:
                    controller.activityTime=t;
                    if(t+.0001f<SleepDuration)break;
                    controller.EndDayTask();
                    controller.Rest(0);
                    RecordActivity(DayTask.Sleep);
                    SetStage(Stage.GetUp,"醒来","早呀，昨晚做了个好长的梦。");
                    break;
                case Stage.GetUp:
                    if(!controller.ReadyToLeaveBed)break;
                    fadeSheet.gameObject.SetActive(true);Fade(0);
                    SetStage(Stage.Dawn,"天亮了","今天先去哪儿好呢？");
                    break;
                case Stage.Dawn:
                    Fade(Mathf.Min(t,1-t)/.39f);
                    if(prev<.45f&&t>=.45f){
                        SetBed(0);
                        NewMorning();
                        int next=MorningRoom();
                        VisitRoom(next);Studio.SetFree(true);
                        CollectTopics();Refresh();
                    }
                    if(t>=1){
                        fadeSheet.gameObject.SetActive(false);
                        jobToggle.transform.parent.gameObject.SetActive(true);
                        routeArrival=true;
                        BeginVisit(stopIndex==1?route[0].job:DayTask.None);ApplyTime(0);
                    }
                    break;
            }
            return true;
        }
    }
}