using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PinkPark.Seasons;

namespace PinkCompanion {
    public partial class CompanionUI {
        int parkOrigin;
        Text parkPlace;
        readonly Queue<Vector3> parkPath=new Queue<Vector3>();
        static readonly string[][] parkLabels={
            new[]{"慢跑一圈","短跑","跳房子","原地跳","跨水洼","去凉亭"},
            new[]{"买水休息","坐长椅","荡秋千","读公告寄信","坐下野餐","饮水台"}
        };
        static readonly DayTask[] parkObjects={DayTask.ParkWater,DayTask.ParkBench,DayTask.ParkSwing,DayTask.ParkLetter,DayTask.ParkPicnic,DayTask.ParkTap};
        static readonly string[] sports={"lap","dash","hop","jump","puddle"};
        ParkLife site=>Studio.ParkSite;
        ParkCourse course;
        int parkPart,parkNext,usedCourses,shelterBeat;
        bool shelterJump;
        Vector3 shelterFoot,shelterForward;
        // Keep the normal spring, landing and foot contacts, but anchor the
        // stationary three-hop exercise to the dry floor under the pavilion.
        bool StartShelterJumps(){
            var foot=controller.transform.position;
            if((foot-site.Anchor("Shelter_Center").position).sqrMagnitude>.16f||site.NeedsUmbrella(foot))return false;
            controller.EndDayTask();
            shelterFoot=foot;shelterForward=controller.transform.forward;
            shelterJump=playedSport=true;
            task=controller.activity=DayTask.ParkJump;
            course=site.Course("jump");
            SetStage(Stage.Activity,"亭下小跳","踩着屋檐滴水的节奏，轻轻跳三下。");
            return true;
        }
        DayTask parkLast;
        const float ParkPause=.72f;
        DayTask ParkSuggestion(){
            // Mix up the exercises, but prefer starting points close to the
            // last finish. Long detours to the vending machine are occasional.
            if(parkNext>0&&parkNext%3==0&&parkLast!=DayTask.ParkWater&&
               ParkUntil-daySeconds>27&&ParkAllowed(1,0))return DayTask.ParkWater;
            int options=0;
            for(int i=0;i<sports.Length;i++){
                if(localJobs[6][i]!=parkLast&&ParkAllowed(0,i))options|=1<<i;
            }
            if((options&~usedCourses)==0)usedCourses=0;
            options&=~usedCourses;
            float best=float.MaxValue;
            DayTask pick=DayTask.None;
            for(int i=0;i<sports.Length;i++){
                if((options&(1<<i))==0)continue;
                Vector3 start=site.Anchor(site.Course(sports[i]).start).position;
                float score=Vector3.Distance(controller.transform.position,start)+Random.Range(0f,4.5f);
                if(score<best){best=score;pick=localJobs[6][i];}
            }
            if(pick==DayTask.None&&ParkAllowed(1,3)&&parkLast!=DayTask.ParkLetter)return DayTask.ParkLetter;
            return pick==DayTask.None?DayTask.ParkShelter:pick;
        }
        Transform parkLetter;
        LineRenderer fountainStream;
        DayTask afterLanding;
        float parkHold;
        int ParkSport=>System.Array.IndexOf(localJobs[6],task);
        string ParkTitle=>ParkSport>=0?parkLabels[0][ParkSport]:parkLabels[1][System.Array.IndexOf(parkObjects,task)];
        void LayoutParkMenu(int section){
            bool places=section==2;
            menuTabs[0].text=Studio.Park?"运动":"日常";
            parkPlace.transform.parent.gameObject.SetActive(places);
            parkPlace.transform.parent.GetComponent<Button>().interactable=!Studio.Park;
            for(int i=0;i<6;i++){
                var label=jobLabels[i];
                bool first=places&&i<4;
                float w=first?149:198;
                var rect=(RectTransform)label.transform.parent;
                rect.sizeDelta=new Vector2(w,61);
                rect.anchoredPosition=first?new Vector2((i-1.5f)*159,4):
                    places?new Vector2((i-5)*212,-70):new Vector2((i%3-1)*212,4-i/3*74);
                label.rectTransform.sizeDelta=new Vector2(w-10,58);
            }
        }
        bool ParkAllowed(int page,int i){
            if(page==0)return i==5||site.Available(site.Course(sports[i]));
            if(i==4)return site.Available(site.Course("picnic"));
            if(i==1||i==2)return site.weather==ParkLife.Weather.Clear;
            return site.weather!=ParkLife.Weather.Rain&&site.weather!=ParkLife.Weather.Snow;
        }
        void ParkMenu(int page){
            for(int i=0;i<6;i++){
                bool active=ParkAllowed(page,i);
                var label=jobLabels[i];
                label.transform.parent.gameObject.SetActive(true);
                label.text=parkLabels[page][i];
                if(page==0&&i==4&&!active)label.text="跨水洼 · 雨后";
                label.color=C(active?"874D55":"9C878A");
                label.transform.parent.GetComponent<Button>().interactable=active;
                label.transform.parent.GetComponent<PetalGraphic>().color=C(active?"FBE3EB":"EEEAE7");
            }
            jobList.gameObject.SetActive(true);jobToggle.text="收起";
        }
        void SelectParkJob(int page,int i){
            if(!ParkAllowed(page,i))return;
            PlayerChoice();CloseChoices();
            var choice=page==0?localJobs[6][i]:parkObjects[i];
            if(controller.ParkAirborne||controller.OnMat){afterLanding=choice;return;}
            ChoosePark(choice,true);
        }
        void BeginParkVisit(){
            if(!parkWeatherField&&driftSeeds){
                parkWeatherField=ShoreDecoration("Park weather",site.transform,driftSeeds,driftPaint);
                var roof=new MaterialPropertyBlock();
                roof.SetFloat("_ParkRoof",1);
                parkWeatherField.GetComponent<Renderer>().SetPropertyBlock(roof);
            }
            if(!parkLetter){
                parkLetter=PlaceItem("Envelope_01",site.transform,site.Anchor("Mail_Letter").position,Quaternion.identity);
                parkLetter.gameObject.SetActive(false);
                var flow=new GameObject("Drinking fountain");
                flow.transform.SetParent(site.transform,false);
                fountainStream=flow.AddComponent<LineRenderer>();
                fountainStream.positionCount=2;
                fountainStream.startWidth=.012f;fountainStream.endWidth=.008f;
                var tip=site.Anchor("Fountain_Spout").position;
                fountainStream.SetPosition(0,tip);fountainStream.SetPosition(1,tip-Vector3.up*.094f);
                fountainStream.sharedMaterial=site.Anchor("Fountain_BasinTile").GetComponent<MeshRenderer>().sharedMaterial;
                fountainStream.enabled=false;
            }
            SyncOutdoorWeather();
            controller.EndDayTask();
            task=DayTask.None;
            Studio.DayView(-19,5.5f,4.2f,.16f);
            SetStage(Stage.Pause,"抵达公园",site.weather==ParkLife.Weather.Rain?"下雨了。去凉亭听一会儿雨吧。":
                site.weather==ParkLife.Weather.Snow?"下雪啦，今天去凉亭赏雪吧。":
                site.weather==ParkLife.Weather.AfterRain?"雨停了！去草地上跨水洼吧。":ScheduleLocked?"想做哪项运动，点「选活动」吧。":"先活动一下，看看今天跑哪条路。");
            parkNext=usedCourses=shelterBeat=0;manualVisit=playerJob=false;parkLast=DayTask.None;
        }
        void ChoosePark(DayTask chosen,bool byHand){
            ClearParkActivity();
            controller.EndDayTask();
            parkLast=task=chosen;playerJob=byHand;parkPart=0;
            int i=ParkSport;
            course=i>=0&&i<5?site.Course(sports[i]):null;
            if(chosen==DayTask.ParkWater)site.PrepareVending();
            ParkApproach();
        }
        string ParkTarget(){
            if(course!=null)return course.start;
            return task switch{
                DayTask.ParkShelter=>parkPart==0?"Shelter_Entry":"Shelter_Center",
                DayTask.ParkWater=>parkPart==0?"Vend_Approach":parkPart==1?"Bench_Approach":"TrashBin_Approach",
                DayTask.ParkBench=>"Bench_Approach",DayTask.ParkSwing=>"Swing_Approach",
                DayTask.ParkLetter=>parkPart==0?"Notice_Approach":"Mail_Approach",
                DayTask.ParkPicnic=>"Picnic_Approach",_=>"Fountain_Approach"
            };
        }
        void ParkApproach(){
            var goal=site.Anchor(ParkTarget());
            controller.EndDayTask();
            controller.StopParkMotion();
            var destination=goal.position;
            if(task==DayTask.ParkPicnic)destination=Studio.PicnicStand;
            if(task==DayTask.ParkTap)destination=site.Anchor("Fountain_Knob").position+new Vector3(.596f,0,-.082f);
            destination.y=0;
            if(!Studio.RoutePark(controller.transform.position,destination,parkPath)){
                ParkFinish("前面有东西挡着。换个方向走吧。");return;
            }
            SetStage(Stage.Approach,ParkTitle,"我先走到"+(course!=null?"起点":ParkStopName())+"。");
            ParkCamera();WalkParkPath();
        }
        string ParkStopName()=>ParkTarget() switch{
            "Shelter_Entry"=>"亭子前面","Shelter_Center"=>"屋檐下","Vend_Approach"=>"售货机旁",
            "Bench_Approach"=>"长椅边","Swing_Approach"=>"秋千前面","TrashBin_Approach"=>"回收桶边",
            "Notice_Approach"=>"公告板前","Mail_Approach"=>"信箱旁","Picnic_Approach"=>"野餐垫旁",_=>"饮水台边"
        };
        static float ParkYaw(Vector3 forward)=>Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg;
        float ParkHeading(){
            if(course!=null)return ParkYaw(course.Sample(site,0).forward);
            if(task==DayTask.ParkPicnic)return ParkYaw(Studio.PicnicForward);
            if(task==DayTask.ParkTap)return -90;
            if(ParkTarget()=="Bench_Approach"||task==DayTask.ParkSwing)return ParkYaw(site.Anchor(task==DayTask.ParkSwing?"Seat_Swing":"Seat_Bench").TransformDirection(Vector3.up));
            return ParkYaw(site.Anchor(ParkTarget()).TransformDirection(Vector3.up));
        }
        void WalkParkPath(){
            while(parkPath.Count>0){
                var next=parkPath.Dequeue();
                if(Vector3.Distance(controller.transform.position,next)<.036f)continue;
                if(controller.WalkDay(next,parkPath.Count==0?ParkHeading():ParkYaw(parkPath.Peek()-next),true))return;
                ParkFinish("等我站稳再来一次吧。");return;
            }
            controller.TurnTo(ParkHeading());
            parkHold=.4f;
        }
        void ParkCamera(){
            if(phase==Stage.Approach||task==DayTask.None){Studio.DayView(-25,phase==Stage.Approach?14:7,3.86f,.08f);return;}
            if(task==DayTask.ParkWater&&parkPart==0)Studio.DayView(-82,12,2.95f,-.06f);
            else if(task==DayTask.ParkSwing)Studio.DayView(-22,12,3.65f,.08f);
            else if(task==DayTask.ParkPicnic)Studio.DayView(137,21,2.82f,-.225f,-.05f);
            else if(task==DayTask.ParkTap)Studio.DayView(151,18,2.98f,-.02f);
            else if(task==DayTask.ParkLetter)Studio.DayView(-68,15,3.2f);
            else if(ParkTarget()=="Bench_Approach")Studio.DayView(62,12,2.92f,-.14f);
            else if(task==DayTask.ParkRun)Studio.DayView(-36,19,4.60f,.15f);
            else if(task==DayTask.ParkHop)Studio.DayView(20,24,3.75f,.06f);
            else if(task==DayTask.ParkDash)Studio.DayView(-22,17,4.05f,.15f);
            else if(task==DayTask.ParkShelter)Studio.DayView(8,9,3.28f,.1f);
            else Studio.DayView(-24,15,3.28f,.07f);
        }
        void ClearParkActivity(){
            parkPath.Clear();course=null;shelterJump=false;parkHold=0;afterLanding=DayTask.None;
            if(parkLetter)parkLetter.gameObject.SetActive(false);
            if(fountainStream)fountainStream.enabled=false;
            if(!Studio.Park)return;
            controller.StopParkMotion();
            Studio.PackPicnic();
            site.Anchor("Bottle_Cap").gameObject.SetActive(true);
            site.swing=site.mailbox=site.tap=site.basket=0;
            site.Tick(0);
            if(site.Bottle!=ParkLife.BottleState.AtBench)site.ReturnToBench();
        }
        void ParkFinish(string line){
            string title=ParkTitle;
            manualVisit=false;
            ClearParkActivity();controller.EndDayTask();playerJob=false;
            task=DayTask.None;
            if(ScheduleLocked)WaitForCommand();else SetStage(Stage.Pause,title,line);
        }
        void ParkTick(float dt){
            elapsedDay+=dt;
            if(phase==Stage.Pause){
                if(PlayerLeads||elapsedDay<ParkPause||daySeconds>=DayDuration)return;
                if(ParkDay&&StopReady&&NextStop())return;
                if(!ParkDay&&parkNext>=2){
                    if(!NextStop())Transition();
                    return;
                }
                var next=ParkSuggestion();
                if(next==DayTask.ParkShelter&&parkLast==next){
                    if(elapsedDay<3.1f)return;
                    int beat=shelterBeat++%3;
                    if(beat==0&&StartShelterJumps())return;
                    controller.Perform(beat==0?CompanionAction.SideBend:beat==1?CompanionAction.Hair:CompanionAction.Stretch,
                        CompanionExpression.Smile,controller.transform.eulerAngles.y);
                    SetStage(Stage.Pause,"凉亭小憩",beat==0?"在屋檐下，也能慢慢拉伸。":
                        beat==1?"风把刘海吹乱啦。":"松松肩膀，等地面干一点再走。");
                    return;
                }
                parkNext++;
                ChoosePark(next,false);return;
            }
            if(phase!=Stage.Activity&&phase!=Stage.Approach)return;
            if(afterLanding!=DayTask.None&&!controller.ParkAirborne&&!controller.OnMat){ChoosePark(afterLanding,true);return;}
            int i=ParkSport;
            if(!shelterJump&&!ParkAllowed(i>=0?0:1,i>=0?i:System.Array.IndexOf(parkObjects,task))){
                if(controller.OnMat)afterLanding=DayTask.ParkShelter;
                else if(!controller.ParkAirborne){ChoosePark(DayTask.ParkShelter,false);return;}
            }
            if(phase==Stage.Approach){
                if(controller.Moving)return;
                if(parkHold<=0){WalkParkPath();return;}
                parkHold-=dt;
                if(parkHold>0)return;
                if(task==DayTask.ParkShelter&&parkPart==0){parkPart++;ParkApproach();return;}
                if(course!=null){playedSport=true;usedCourses|=1<<i;}
                controller.activity=task;
                SetStage(Stage.Activity,ParkTitle,ParkLine());
                ParkCamera();
            }
            if(controller.OnMat&&afterLanding!=DayTask.None&&elapsedDay<6.4f)
                elapsedDay=CompanionStudio.PicnicSeconds-elapsedDay;
            float t=controller.activityTime=elapsedDay;
            if(course!=null){
                var frame=course.Sample(site,t);
                if(shelterJump){
                    float lift=frame.position.y-site.Anchor(course.start).position.y;
                    frame.position=new Vector3(shelterFoot.x,Mathf.Max(0,lift),shelterFoot.z);
                    frame.forward=shelterForward;
                }
                controller.TrackSport(course,frame,t);
                if(task==DayTask.ParkHop&&frame.step.action=="jump")activityText.text=frame.step.feet=="both"?"两只脚，一起落！":frame.step.feet=="left"?"这格用左脚。":"换右脚。";
                if(frame.complete)ParkFinish(task==DayTask.ParkRun?"一整圈跑完啦，慢慢把气喘匀。":"落稳啦。接下来换个节奏。");
                return;
            }
            float length=task switch{
                DayTask.ParkWater=>parkPart==0?4.05f:parkPart==1?7.6f:2.3f,DayTask.ParkBench=>9f,
                DayTask.ParkSwing=>12f,DayTask.ParkPicnic=>CompanionStudio.PicnicSeconds,DayTask.ParkLetter=>4.6f,DayTask.ParkTap=>4.2f,_=>6f
            };
            controller.UseParkProp(task,parkPart,t,length,site);
            if(fountainStream)fountainStream.enabled=site.tap>.32f;
            if(task==DayTask.ParkLetter&&parkPart==1&&t>=1.45f){
                parkLetter.gameObject.SetActive(true);
                float feed=Mathf.SmoothStep(0,1,(t-1.6f)/1.10f);
                Vector3 lip=site.Anchor("Mail_Slot").position;
                Vector3 finish=site.Anchor("Mail_Letter").position;
                parkLetter.position=Vector3.Lerp(lip+Vector3.forward*.105f,finish,feed);
            }
            if(task==DayTask.ParkPicnic){
                activityText.text=t<3.35f?"在花格毯上坐一会儿。":t<6f?"今天带了樱花大福。":
                    t<9.45f?"淡淡的樱花香，刚好一口。":"把点心盒收回篮子，草地上什么都不留。";
                if(t>=length&&afterLanding!=DayTask.None){ChoosePark(afterLanding,true);return;}
            }
            if(t<length)return;
            if((task==DayTask.ParkWater&&parkPart<2)||(task==DayTask.ParkLetter&&parkPart==0)){
                parkPart++;ParkApproach();return;
            }
            ParkFinish(task==DayTask.ParkWater?"空瓶也回收好啦。":task==DayTask.ParkLetter?"这封信，就留给下个季节的我们吧。":"陪我再待一会儿吧。");
        }
        string ParkLine(){
            if(course!=null)return task==DayTask.ParkRun?"沿着粉色跑道，慢慢跑一圈。":task==DayTask.ParkPuddle?"雨停了，看看我能不能跨过去。":"准备好了，数到三！";
            return ParkTarget() switch{
                "Vend_Approach"=>"想喝上面那瓶蓝色的水。","Bench_Approach"=>parkPart==1?"拧开瓶盖，喝一小口。":"坐一会儿，看看秋千。",
                "TrashBin_Approach"=>"空瓶放在这一格。","Swing_Approach"=>"轻轻荡一下，风就过来了。",
                "Notice_Approach"=>"公告板说，这里可以给下个季节寄信。","Mail_Approach"=>"想把今天记住的事写进去。",
                "Picnic_Approach"=>"在花格毯上坐一会儿。","Fountain_Approach"=>"转一转水龙头，洗洗手。",
                _=>new[]{"听，花瓣落在亭顶上。","等风铃再响一次。","枫叶慢慢飘到长椅旁了。","屋檐下，能看清雪花的样子。"}[SeasonIndex]
            };
        }
    }
}