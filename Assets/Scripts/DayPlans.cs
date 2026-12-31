using UnityEngine;

namespace PinkCompanion {
    public enum DayPlan { Unset, Home, Laundry, Lakeside, Sport, Postcard, Cozy, Trail }

    public partial class CompanionUI {
        // A shuffled week. No repeat across a deck boundary.
        readonly DayPlan[] days={DayPlan.Home,DayPlan.Laundry,DayPlan.Lakeside,DayPlan.Sport,
            DayPlan.Postcard,DayPlan.Cozy,DayPlan.Trail};
        int dayIndex=int.MaxValue,stopIndex;
        DayPlan today,lastDay;
        struct Stop {
            public int room;
            public DayTask job;
            public float earliest;
            public Stop(int room,DayTask job,float earliest=0){this.room=room;this.job=job;this.earliest=earliest;}
        }
        Stop[] route;
        float lunchAt;
        bool orderedLunch;
        bool playedSport;
        float eveningStay;
        bool manualVisit;
        bool routeArrival;
        DayTask followUp;
        public DayPlan Today=>today;
        public string DayLabel=>today switch{
            DayPlan.Home=>"在家做饭",DayPlan.Laundry=>"洗晒整理",
            DayPlan.Lakeside=>"湖畔散心",DayPlan.Sport=>"公园运动",
            DayPlan.Postcard=>"湖畔来信",DayPlan.Cozy=>"洗衣与午茶",DayPlan.Trail=>"从跑道到湖边",_=>"随心安排"
        };
        // Looking around or browsing a menu is never a command. Only a specific
        // confirmation (winter swim / food order) holds the current interaction.
        bool ConfirmingChoice=>jobList.gameObject.activeSelf&&menuSection>=5;
        bool PlayerLeads=>ScheduleLocked||ConfirmingChoice;
        bool ParkDay=>today==DayPlan.Sport||today==DayPlan.Trail;
        float ParkUntil=>today==DayPlan.Trail?36:78;
        // One detour (for tea, for example) should not consume the entire
        // sports block. Leave a useful stretch of time before heading back.
        bool ResumePark=>ParkDay&&!Studio.Park&&stopIndex==1&&daySeconds+15<ParkUntil;
        bool StopReady=>!AwakeEvening&&route!=null&&stopIndex<route.Length&&
            (ResumePark||route[stopIndex].earliest<=daySeconds);
        void PlayerChoice(){
            if(!Observing)return;
            followUp=DayTask.None;
            autoDelay=Mathf.Max(autoDelay,3);
            manualVisit=true;
            if(bedtimeRequested){bedtimeRequested=false;lightsOut=Mathf.Max(lightsOut,eveningMinute+115);}
        }
        void TickIntent(float dt){
            if(!ChangingRoom&&!PlayerLeads)eveningStay=Mathf.Max(0,eveningStay-dt);
        }
        void ClearPlan(){
            route=null;today=DayPlan.Unset;eveningStay=0;stopIndex=0;
            manualVisit=orderedLunch=routeArrival=playedSport=false;followUp=DayTask.None;
        }
        DayPlan DrawPlan(){
            if(dayIndex>=days.Length){
                for(int i=days.Length-1;i>0;i--){
                    int k=Random.Range(0,i+1);(days[k],days[i])=(days[i],days[k]);
                }
                if(days[0]==lastDay)(days[0],days[1])=(days[1],days[0]);
                dayIndex=0;
            }
            return days[dayIndex++];
        }
        void EnsurePlan(DayPlan forced=DayPlan.Unset){
            if(route!=null)return;
            today=lastDay=forced==DayPlan.Unset?DrawPlan():forced;
            lunchAt=Random.Range(49f,63f);
            DayTask One(DayTask a,DayTask b)=>Random.value<.5f?a:b;
            route=today switch{
                DayPlan.Home=>new[]{new Stop(2,One(DayTask.Phone,DayTask.Television)),
                    new Stop(3,DayTask.Cook,27),new Stop(3,DayTask.Eat,lunchAt),
                    Random.value<.5f?new Stop(1,DayTask.Computer,70):new Stop(2,DayTask.Hug,70)},
                DayPlan.Laundry=>new[]{new Stop(4,DayTask.Toilet),new Stop(4,DayTask.Wash),
                    new Stop(4,DayTask.Laundry),new Stop(0,One(DayTask.Window,DayTask.Stretch)),
                    new Stop(4,DayTask.Shower,68)},
                DayPlan.Lakeside=>new[]{new Stop(0,DayTask.Window),new Stop(5,One(DayTask.LakeWatch,DayTask.LakePhoto)),
                    new Stop(5,SeasonIndex==3||Cold?DayTask.Wish:One(DayTask.Swim,DayTask.WaterPlant)),
                    new Stop(4,DayTask.Shower,70)},
                DayPlan.Postcard=>new[]{new Stop(0,DayTask.Window),new Stop(5,DayTask.LakePhoto),
                    new Stop(3,DayTask.Tea,32),new Stop(3,DayTask.Write),new Stop(1,DayTask.Computer,66)},
                DayPlan.Cozy=>new[]{new Stop(4,DayTask.Laundry),new Stop(0,One(DayTask.Stretch,DayTask.Window)),
                    new Stop(3,DayTask.Tea,35),new Stop(2,DayTask.Hug,53),new Stop(2,DayTask.Phone,76)},
                DayPlan.Trail=>new[]{new Stop(6,DayTask.None),new Stop(5,One(DayTask.LakePhoto,DayTask.LakeWatch),ParkUntil),
                    new Stop(4,DayTask.Sweat,65),new Stop(4,DayTask.Shower)},
                _=>new[]{new Stop(6,DayTask.None),new Stop(4,DayTask.Sweat,ParkUntil),new Stop(4,DayTask.Shower)}
            };
        }
        // A morning outing chosen by the player becomes the day's plan.
        void ChooseDestination(int room){
            TravelTo(room);
            if(AwakeEvening){eveningStay=IdleDelay;return;}
            if(ScheduleLocked||daySeconds>=70||room!=5&&room!=6)return;
            var plan=room==6?DayPlan.Sport:DayPlan.Lakeside;
            if(today!=plan){route=null;stopIndex=0;EnsurePlan(plan);}
            stopIndex=Mathf.Max(stopIndex,1);
            if(room==5&&stopIndex==1)arrivalJob=route[stopIndex++].job;
        }
        string NextActivityLine(){
            if(!playerJob&&!manualVisit&&!AwakeEvening){
                if(today==DayPlan.Home){
                    if(task==DayTask.Cook)return "刚才想好了，午饭做点热乎的吧。";
                    if(task==DayTask.Eat)return "开饭啦。坐下来陪我吃一会儿吧。";
                    if(ateToday&&task==DayTask.Hug)return "吃饱了，想窝在沙发上歇一会儿。";
                }
                if(today==DayPlan.Laundry){
                    if(task==DayTask.Laundry)return "洗手巾也该换了，一起洗吧。";
                    if(Studio.RoomId==0)return "趁着衣服还在洗，来窗边透透气。";
                }
                if(today==DayPlan.Lakeside){
                    if(task==DayTask.Window)return "今天想去湖边，先看看外面的天色。";
                    if(task==DayTask.Shower)return "湖边的风吹了一路，回来冲个热水澡吧。";
                }
                if(today==DayPlan.Postcard){
                    if(task==DayTask.Window)return "想拍一张湖景，做成今天的明信片。";
                    if(task==DayTask.Tea)return "照片挑好了，泡杯茶，慢慢想写些什么。";
                    if(task==DayTask.Write)return "就写，今天的湖面跟茶杯里一样亮。";
                    if(task==DayTask.Computer)return "把照片和写好的话排在一起吧。";
                }
                if(today==DayPlan.Cozy){
                    if(task==DayTask.Tea)return "洗衣机还在转，正好煮一壶红茶。";
                    if(task==DayTask.Hug)return "把沙发上最软的那只抱枕留给你。";
                }
                if(today==DayPlan.Trail&&Studio.Lake)return "离开跑道，到湖边吹一会儿风。";
                if(ParkDay&&task==DayTask.Shower)return "换下外出的衣服，冲个澡就舒服了。";
            }
            return "接下来想"+JobName(task)+"。";
        }
        // A stop is consumed only when dispatched or already satisfied by the player.
        void ReconcilePlan(DayTask finished){
            if(finished==DayTask.Eat)orderedLunch=true;
            if(route!=null&&stopIndex<route.Length&&route[stopIndex].room==Studio.RoomId&&route[stopIndex].job==finished)
                stopIndex++;
            if(!playerJob&&!manualVisit&&today!=DayPlan.Home){
                if(finished==DayTask.Shower)followUp=DayTask.Dry;
                if(ParkDay&&(finished==DayTask.Sweat||finished==DayTask.Wipe)&&
                   stopIndex<route.Length&&route[stopIndex].job==DayTask.Shower)followUp=DayTask.Shower;
            }
            manualVisit=false;
        }
        void SendToStop(Stop stop){
            controller.EndDayTask();
            if(stop.room==Studio.RoomId){
                task=stop.job;playerJob=false;manualVisit=false;
                ApproachTask();
            }else{
                TravelTo(stop.room);routeArrival=true;arrivalJob=stop.job;
            }
        }
        // The five-minute care window remains intact. Once the sneezing
        // subsides, a shower can wash off the pollen before resting.
        bool OutdoorRinse=>care.episode==CareEvent.Pollen&&Comforted&&!HasShawl&&!manualVisit&&
            (ParkDay||today==DayPlan.Lakeside)&&route!=null&&
            (stopIndex<route.Length&&(route[stopIndex].job==DayTask.Sweat||route[stopIndex].job==DayTask.Shower)||
             Studio.Bath&&(task==DayTask.Shower||task==DayTask.Dry||task==DayTask.Wipe||task==DayTask.Sweat));
        bool RestForCare=>QuietCare&&!OutdoorRinse;
        bool CanPlan=>!PlayerLeads&&!bedtimeRequested&&!RestForCare&&!Recovering&&!ChangingRoom&&!Night;
        bool LunchDue=>today==DayPlan.Home&&!ateToday&&!orderedLunch&&daySeconds>=lunchAt&&daySeconds<88;
        bool PlanLunch(){
            if(!CanPlan||!LunchDue||Studio.Park||manualVisit&&phase==Stage.Start)return false;
            orderedLunch=true;stopIndex=Mathf.Max(stopIndex,3);
            SendToStop(new Stop(3,DayTask.Eat));return true;
        }
        bool NextStop(){
            if(!CanPlan||route==null||daySeconds>=DayDuration)return false;
            if(ResumePark){SendToStop(route[0]);return true;}
            if(PlanLunch())return true;
            while(stopIndex<route.Length){
                var stop=route[stopIndex];
                if(stop.room==6&&Studio.Park){stopIndex++;continue;}
                if(stop.job==DayTask.Eat&&(ateToday||orderedLunch||daySeconds>=88)){stopIndex++;continue;}
                if(stop.earliest>daySeconds)return false;
                if(daySeconds>=97&&stop.job!=DayTask.Shower&&stop.job!=DayTask.Sweat){stopIndex++;continue;}
                if(stop.job==DayTask.Sweat&&!playedSport)stop.job=DayTask.Wipe;
                if(stop.job==DayTask.Swim&&(Cold||SeasonIndex==3))stop.job=DayTask.Wish;
                if(stop.job==DayTask.Eat)orderedLunch=true;
                stopIndex++;
                SendToStop(stop);return true;
            }
            return false;
        }
        // A short, related gesture can run across sunset, but is never a deferred player command.
        bool FinishRoutine(){
            if(task==DayTask.Tissue&&OutdoorRinse&&NextStop())return true;
            if(followUp==DayTask.None)return false;
            var job=followUp;followUp=DayTask.None;
            if(!Studio.Bath||!CanPlan)return false;
            SendToStop(new Stop(4,job));return true;
        }
        int MorningRoom(){
            EnsurePlan();
            if(QuietCare||Cold)return 2;
            stopIndex=1;
            return route[0].room;
        }
#if UNITY_EDITOR
        public bool BetweenActivities=>phase==Stage.Pause;
        public void TestPlan(DayPlan plan){
            if(Observing)throw new System.InvalidOperationException("Finish observation first");
            ClearPlan();EnsurePlan(plan);
        }
#endif
    }
}
