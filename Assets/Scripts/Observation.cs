using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    public enum DayTask { None, Window, Stretch, Television, Tea, Wash, Mirror, Roam, Cook, Eat, Write, Computer, Phone, Laundry, Shower, Toilet, LakeWatch, LakePhoto, WaterPlant, Sleep, Chair, Swim, PlayPom, Nap, Wish, ParkRun, ParkDash, ParkHop, ParkJump, ParkPuddle, ParkShelter, ParkWater, ParkLetter, ParkTap, ParkBench, ParkSwing, ParkPicnic, Drink, Air, Brush, Dry, Wipe, Hug, Wrap, Tissue, Sweat, Recover }

    public partial class CompanionUI {
        enum Stage { Start, Approach, Seat, Activity, Stand, Wander, Pause, Transfer, Leaving, Nightfall, BedWalk, BedFade, LyingDown, Asleep, GetUp, Dawn }
        Stage phase;
        DayTask task;
        float elapsedDay;
        bool viaHome,playerJob;
        int extraWalks,extraJobs;
        bool SofaCareTask=>Studio.Level&&(task==DayTask.Hug||task==DayTask.Wrap);
        bool SofaTask=>task==DayTask.Television||task==DayTask.Phone||SofaCareTask;
        bool CounterTask=>task==DayTask.Tea||task==DayTask.Cook||task==DayTask.Write;
        int seen,followingRoom;
        RectTransform observation;
        Text activityName,activityText,scheduleButton;
        PetalGraphic scheduleIcon;
        public bool ScheduleLocked {get;private set;}
        void SyncLock(){
            scheduleButton.text=ScheduleLocked?"手动":"自动";
            scheduleIcon.glyph=ScheduleLocked?"lock":"unlock";
            scheduleIcon.color=scheduleButton.color=C(ScheduleLocked?"FFFFFF":"236459");
            scheduleIcon.SetVerticesDirty();
            scheduleButton.transform.parent.GetComponent<PetalGraphic>().color=C(ScheduleLocked?SakuraAccent:ChoiceMint);
        }
        void ToggleScheduleLock(){
            if(!Observing||Night||ChangingRoom||phase==Stage.Leaving||Recovering||bedtimeRequested)return;
            ScheduleLocked=!ScheduleLocked;
            SyncLock();
            if(ScheduleLocked){
                activityText.text="已锁定。做完手上的事，等你选下一项。";
            }else{
                if(phase==Stage.Pause)elapsedDay=1.1f;
                activityText.text="继续今天的安排 · "+DayLabel;
            }
        }
        void WaitForCommand(){
            controller.EndDayTask();task=DayTask.None;manualVisit=playerJob=false;
            SetStage(Stage.Pause,"手动锁定","点「选活动」安排下一项，或点「手动」恢复自动。");
        }
        Button startLife;
        public bool Observing=>tool==8;
        public DayTask Activity=>Observing?controller.activity:DayTask.None;
        public int Roams {get;private set;}
        public int Visits {get;private set;}
        public bool ChangingRoom=>Observing&&phase==Stage.Transfer;
        void BuildObservation(){
            startLife=Pill(cameraTray,"观察模式",0,-72,602,61,Observe,"A83F69","FFFFFF",26,"view").transform.parent.GetComponent<Button>();
            observation=Tray("Observe",206);
            Shape(RectOf(observation,"Mark",-300,62,8,27),"C74C75",4);
            activityName=Label(observation,"小粉的日常",-181,63,209,48,24,"913657");
            FitWord(activityName,16,24);
            scheduleButton=Pill(observation,"日程锁",-13,62,108,52,ToggleScheduleLock,ChoiceMint,"236459",21,"unlock");
            scheduleIcon=scheduleButton.transform.parent.Find("unlock").GetComponent<PetalGraphic>();
            SyncLock();
            activityText=Label(observation,"",0,7,606,57,23,"5D3947");
            FitWord(activityText,18,23);
            Pill(observation,"净屏",89,62,78,52,()=>ClearView(true),"F2E9EC","754658",21);
            Pill(observation,"复位镜头",177,62,80,52,()=>{if(Studio.Flying)Studio.ResetFlight();else {stationView=0;ResetDayView();}},"F2E9EC","754658",21).text="复位";
            Pill(observation,"结束观察",267,62,82,52,StopObservation,"FBE1E7","923453",21).text="结束";
            observation.gameObject.SetActive(false);
            BuildChoices();BuildClock();BuildFlight();BuildDeviceActions();
        }
        void SetStage(Stage state,string title,string text){
            phase=state;elapsedDay=0;
            activityName.text=rooms[Studio.RoomId]+"  ·  "+title;
            activityText.text=text;
        }
        public void Observe()=>ObserveActivity(DayTask.None);
        public void ObserveActivity(DayTask first){
            if(controller.Moving||controller.Resting||Observing||(tool!=2&&(tool!=0||first==DayTask.None)))return;
            if(controller.CloseUp)controller.ToggleView();
            ClearBranch();RevealLine();
            Studio.Observing=true;
            Studio.SetFree(true);
            Panel(8);
            phase=Stage.Start;ScheduleLocked=false;SyncLock();StartClock();StartFlight();seen=0;Visits=Roams=0;
            requestedNext=DayTask.None;
            EnsurePlan(Studio.Park?DayPlan.Sport:Studio.Lake?DayPlan.Lakeside:DayPlan.Unset);
            if(first!=DayTask.None)PlayerChoice();
            BeginVisit(first);
        }
        void BeginVisit(DayTask first=DayTask.None){
            Visits++;
            if(Studio.Park){
                if(ParkDay&&stopIndex==0)stopIndex=1;
                routeArrival=false;BeginParkVisit();return;
            }
            seen|=1<<Studio.RoomId;
            if(ScheduleLocked&&first==DayTask.None){WaitForCommand();ResetDayView();return;}
            if(AwakeEvening&&manualVisit&&first==DayTask.None){
                first=Studio.Kitchen?DayTask.Tea:Studio.Bath?DayTask.Wash:Studio.Lake?DayTask.LakeWatch:
                    Studio.Level?DayTask.Hug:Studio.Bedroom?DayTask.Stretch:DayTask.Window;
            }
            playerJob=first!=DayTask.None&&!routeArrival;
            if(!manualVisit&&first==DayTask.None&&!QuietCare&&stopIndex==0&&route[0].room==Studio.RoomId)
                first=route[stopIndex++].job;
            routeArrival=false;
            task=first==DayTask.None&&QuietCare?DayTask.None:DirectJob(first)?first:PickJob(first);
            extraWalks=Random.value<.48f?1:0;
            extraJobs=Random.value<(Studio.Kitchen||Studio.Bath?.66f:.27f)?1:0;
            controller.EndDayTask();
            ResetDayView();
            SetStage(Stage.Start,playerJob?"准备出发":DayLabel,NextActivityLine());
            if(!playerJob&&RestForCare)SettleDown();
        }
        void ResetDayView(){
            if(Studio.Park&&!Night){ParkCamera();return;}
            if(!Night&&SofaCareTask){
                // The sofa faces the room. Ease into a front three-quarter view
                // once seated, compensating for the hips moving back 48 cm.
                if(controller.Furniture==1)Studio.DayView(165,14,2.03f,.015f,.11f);
                else Studio.DayView(144,12,3.16f);
                return;
            }
            if(!Night&&task>=DayTask.Drink&&task!=DayTask.Recover){
                float yaw=task switch{DayTask.Air=>DirectionAtGoal-37,DayTask.Drink=>-28,DayTask.Brush=>-26,DayTask.Dry=>8,_=>-14};
                Studio.DayView(yaw,6,task==DayTask.Air?2.32f:2.12f,.24f);return;
            }
            if(!Night&&task==DayTask.PlayPom){Studio.DayView(0,6,2.87f,.02f);return;}
            if(task==DayTask.Wish&&!Night){Studio.DayView(-21.2f,5.6f,5.95f,.28f,-.44f);return;}
            if(Night){Studio.DayView(61,15,3.22f);return;}
            if(IsDeskJob(task)){DeskView(task);return;}
            if(task==DayTask.Swim){Studio.DayView(-36,26,3.7f,.18f);return;}
            if(task==DayTask.Television&&controller.Furniture==1){faceTV=false;Studio.DayView(-16,10,3.45f,-.015f,.135f);}
            else if(task==DayTask.Phone&&controller.Furniture==1)Studio.DayView(155,26,2.45f,-.04f);
            else if(task==DayTask.Laundry)Studio.DayView(-143,15,2.9f,.02f);
            else if(task==DayTask.Toilet)Studio.DayView(133,14,2.78f,-.07f);
            else if(task==DayTask.Shower)Studio.DayView(45,9,3.22f,.15f);
            else if(task==DayTask.Wash||task==DayTask.Mirror)Studio.DayView(56,13,2.78f,.025f);
            else if(CounterTask)Studio.DayView(-55,18,2.8f);
            else if(task==DayTask.WaterPlant)Studio.DayView(-27,15,2.88f);
            else if(task==DayTask.LakePhoto||task==DayTask.LakeWatch)Studio.DayView(23,9,3.64f);
            else Studio.DayView(0,9,3.22f);
        }
        Vector3 Goal=>SofaTask?CharacterCompanionController.SofaSide:
            task>=DayTask.Drink&&!BedJob?(Studio.Bath?Studio.bathSpot:controller.HomePosition):task==DayTask.Wish?new Vector3(.06f,.002f,-3.32f):BedJob?CharacterCompanionController.BedSide:task==DayTask.PlayPom?controller.HomePosition:task==DayTask.Swim?SwimGoal:IsDeskJob(task)?DeskGoal(task):
            CounterTask?new Vector3(.135f,0,-.315f):Studio.Bath?BathGoal(task):
            task==DayTask.WaterPlant?new Vector3(-1.72f,.002f,-.85f):
            task==DayTask.LakePhoto?new Vector3(.12f,.002f,-3.27f):controller.PresetPosition;
        float DirectionAtGoal=>SofaTask?180:
            task>=DayTask.Drink&&!BedJob?(task==DayTask.Air?Mathf.Atan2(airUnit.position.x-Goal.x,airUnit.position.z-Goal.z)*Mathf.Rad2Deg:0):task==DayTask.Wish?157:BedJob?61.64f:task==DayTask.PlayPom?0:task==DayTask.Swim?SwimAngle:IsDeskJob(task)?DeskAngle(task):task==DayTask.Window?-142:task==DayTask.WaterPlant?-90:
            Studio.Bath?BathAngle(task):Studio.Bedroom?Studio.BedroomAngle:180;
        void ApproachTask(){
            viaHome=false;
            string title=BedJob?"走到床边":task==DayTask.PlayPom?"拿毛球":IsDeskJob(task)?"走向椅子":SofaTask?"走向沙发":CounterTask?"走向料理台":task==DayTask.Wash||task==DayTask.Mirror?"去洗手台":
                task==DayTask.Window?"去窗边":task==DayTask.WaterPlant?"去花盆旁":Studio.Lake?"走上栈桥":Studio.Bedroom?"走到地毯旁":"准备"+JobName(task);
            SetStage(Stage.Approach,title,NextActivityLine());
            var delta=controller.transform.position-Goal;delta.y=0;
            if(delta.sqrMagnitude<.0013f){controller.TurnTo(DirectionAtGoal);return;}
            if(controller.WalkDay(Goal,DirectionAtGoal))return;
            if(Studio.Bedroom&&controller.WalkDay(DeskAisle,61.64f)){viaHome=true;return;}
            if(controller.WalkDay(controller.HomePosition,0)){viaHome=true;return;}
            Debug.LogWarning("Cannot approach "+task+" from "+controller.transform.position);
            BeginRoam();
        }
        void StartActivity(){
            if(task==DayTask.Shower||task==DayTask.Swim)ShowerChange(true);
            controller.activity=task;controller.activityTime=0;
            if(task>=DayTask.Drink){StartCareAction();return;}
            if(task==DayTask.Phone)remotePhone.gameObject.SetActive(false);
            if(task==DayTask.Television)tvDuration=playerJob||AwakeEvening?36:11;
            switch(task){
                case DayTask.PlayPom:
                    SetStage(Stage.Activity,"玩毛球","拖动粉色毛球，松开看看它怎么弹回来。");
                    controller.pom.EnableToy();
                    break;
                case DayTask.Nap:
                    SetStage(Stage.Activity,"小睡","让我眯一会儿。可以帮我盖上被子吗？");
                    break;
                case DayTask.Television:
                    faceTV=false;SetDayProps(true,false);
                    SetStage(Stage.Activity,"看电视",TVLine);
                    controller.SetMood(1);
                    break;
                case DayTask.Tea:
                    SetDayProps(false,true);
                    SetStage(Stage.Activity,"搅拌红茶","慢慢搅两圈，让蜂蜜化开。");
                    break;
                case DayTask.Wash:
                    SetStage(Stage.Activity,"洗手","把指缝里的小泡泡也冲掉吧。");
                    break;
                case DayTask.Mirror:
                    SetStage(Stage.Activity,"整理发梢","左边一缕，右边一缕。好啦！");
                    break;
                case DayTask.Stretch:
                    SetStage(Stage.Activity,"舒展肩膀","伸一伸，今天也要好好放松。");
                    controller.Perform(CompanionAction.SideBend,CompanionExpression.Smile,DirectionAtGoal);
                    break;
                case DayTask.Window:
                    SetStage(Stage.Activity,"看窗外","一只麻雀落在花盆边上了。");
                    controller.Perform(CompanionAction.ShadeEyes,CompanionExpression.Curious,DirectionAtGoal);
                    break;
                default:
                    SetStage(Stage.Activity,JobName(task),JobNote(task));
                    if(IsDeskJob(task))DeskStart(task);
                    else if(task==DayTask.Swim)SwimStart();
                    else if(Studio.Bath)BathStart(task);
                    else if(Studio.Lake){
                        LakeStart(task);
                        if(task==DayTask.Wish)controller.Perform(CompanionAction.Clasp,CompanionExpression.Smile,DirectionAtGoal);
                        if(task==DayTask.LakeWatch)controller.Perform(CompanionAction.ShadeEyes,CompanionExpression.Curious,DirectionAtGoal);
                    }else HomeStart(task);
                    break;
            }
        }
        void BeginRoam(){
            ReleaseActivity();
            task=DayTask.Roam;controller.activity=task;
            if(Studio.Bedroom&&(controller.transform.position-StationApproach).sqrMagnitude<.035f&&controller.WalkDay(DeskAisle,0)){
                SetStage(Stage.Wander,"回到床边","伸伸懒腰，歇一会儿。");Roams++;return;
            }
            Studio.DayView(0,9,3.22f);
            var home=controller.HomePosition;
            var here=controller.transform.position;
            SetStage(Stage.Wander,"四处走走","今天想换条路走走。");
            for(int i=0;i<28;i++){
                Vector2 dir=Random.insideUnitCircle;
                var goal=home+new Vector3(dir.x,0,dir.y)*(Studio.Bath?1.69f:Studio.Kitchen?2.6f:Studio.Level?3.08f:2.26f);
                if(Studio.Lake)goal=Random.value<.45f?new Vector3(Random.Range(-.41f,.41f),0,Random.Range(-6.47f,-1.8f)):
                    new Vector3(Random.Range(-2.5f,2.5f),0,Random.Range(-1.56f,1.54f));
                if((goal-here).sqrMagnitude<.42f||!controller.floor.CanWalk(goal,home,out _))continue;
                if(controller.WalkDay(goal,Random.Range(-112f,112f))){Roams++;return;}
            }
            if(controller.WalkDay(home,0))Roams++;
        }
        static readonly CompanionAction[] idleActions={CompanionAction.Heart,CompanionAction.Clap,CompanionAction.Hair,CompanionAction.Wave,CompanionAction.Think,CompanionAction.Stretch};
        static readonly string[] idleNames={"比个心","拍拍手","理一理头发","挥手","想事情","伸懒腰"};
        void PauseWalk(){
            if(QuietCare){SettleDown();return;}
            int i=Random.Range(0,idleActions.Length);
            if(Studio.Bedroom&&Random.value<.64f){
                controller.Perform(CompanionAction.Yawn,CompanionExpression.Neutral,0);
                SetStage(Stage.Pause,"打哈欠","刚才那个哈欠有点长。");
            }else{
                controller.Perform(idleActions[i],i==1?CompanionExpression.Laugh:CompanionExpression.Smile,0);
                SetStage(Stage.Pause,idleNames[i],"歇一会儿，想想接下来做什么。");
            }
        }
        void Transition(){
            if((seen&((1<<HomeRooms)-1))==(1<<HomeRooms)-1)seen=Studio.Park?0:1<<Studio.RoomId;
            int eligible=0;
            for(int i=0;i<HomeRooms;i++)if((seen&(1<<i))==0&&Random.Range(0,++eligible)==0)followingRoom=i;
            TravelTo(followingRoom);
        }
        void TravelTo(int room){
            if(Recovering)InterruptRecovery();
            requestedNext=DayTask.None;arrivalJob=DayTask.None;routeArrival=false;followingRoom=room;CloseChoices();
            SetStage(Stage.Transfer,"换个地方","接下来去"+rooms[followingRoom]+"。");
            fadeSheet.color=new Color(1,.91f,.94f,0);fadeSheet.gameObject.SetActive(true);
        }
        void ObserveTick(float dt){
            if(!Observing)return;
            TickIntent(dt);DriveCamera(dt);Studio.EaseView(Mathf.Min(dt,.10f));
            if(ConfirmingChoice)return;
            if(!ScheduleLocked&&!Studio.Park&&!playerJob&&RestForCare&&(phase==Stage.Start||
                phase==Stage.Pause&&task!=DayTask.None||
                phase==Stage.Approach&&!controller.Moving||
                phase==Stage.Activity&&task==DayTask.Stretch))SettleDown();
            if(TrySelfCare())return;
            if(!Recovering&&ClockTick(Mathf.Clamp(dt,0,.33f)))return;
            if(Studio.Park&&!Night&&!ChangingRoom&&phase!=Stage.Leaving){ParkTick(Mathf.Clamp(dt,0,.1f));return;}
            float prev=elapsedDay;
            elapsedDay+=Mathf.Clamp(dt,0,.10f);
            switch(phase){
                case Stage.Start:
                    if(elapsedDay>.65f&&(!ScheduleLocked||playerJob))ApproachTask();
                    break;
                case Stage.Approach:
                    if(controller.Moving)return;
                    if(viaHome){ApproachTask();return;}
                    if(elapsedDay<.53f)return;
                    ResetDayView();
                    if(BedJob){
                        SetBed(2);SetStage(Stage.Seat,"躺下","枕头好软呀。");
                    }else if(SofaTask){
                        controller.UseFurniture(1);ResetDayView();
                        SetStage(Stage.Seat,"坐下","沙发上这个位置刚刚好。");
                    }else StartActivity();
                    break;
                case Stage.Seat:
                    if(BedJob?controller.Lying>.999f:controller.Sitting>.99f)StartActivity();
                    break;
                case Stage.Activity:
                    float t=elapsedDay;
                    controller.activityTime=t;
                    if(task==DayTask.Recover){
                        if(!RecoveryTick(Mathf.Clamp(dt,0,.33f)))return;
                    }else if(task>=DayTask.Drink){
                        if(!TickCareAction(prev,t))return;
                    }else{
                    if(task==DayTask.Wash)BathProps(true,t);
                    if(task==DayTask.Tea)StirSpoon();
                    if(IsDeskJob(task))DeskTick(task,t);
                    else if(task==DayTask.Swim)SwimTick(t);
                    else {HomeTick(task,t);BathTick(task,t);LakeTick(task,t);}
                    DayReaction(prev,t);
                    if(prev<5&&t>=5){
                        if(task==DayTask.LakeWatch)controller.Perform(CompanionAction.Wave,CompanionExpression.Smile,DirectionAtGoal);
                        if(task==DayTask.Wish){controller.Perform(CompanionAction.Bow,CompanionExpression.Shy,DirectionAtGoal);activityText.text=WishLine();}
                        if(task==DayTask.LakePhoto){activityText.text="拍到了！云和倒影刚好凑成一对。";controller.SetMood(7);}
                        if(task==DayTask.Write)activityText.text="落款的旁边，再画一颗小星星。";
                        if(task==DayTask.Phone)activityText.text="跳上去啦！这次终于没踩空。";
                        if(task==DayTask.Laundry)activityText.text="听，滚筒已经转起来了。";
                    }
                    if(task==DayTask.Wish&&prev<7.4f&&t>=7.4f){
                        controller.Perform(CompanionAction.Wave,CompanionExpression.Smile,DirectionAtGoal);
                        activityText.text="嘘，铃铛把愿望收下了。";
                    }
                    if(task==DayTask.Television&&TVOn&&prev<4.3f&&t>=4.3f){
                        controller.SetMood(Random.value>.5f?6:9);
                        activityText.text=Notebook.ticketStep==2?"检票啦。点「聊聊天」把票根拿给我吧。":TVLine;
                    }
                    if((task==DayTask.Window||task==DayTask.Stretch)&&prev<3.43f&&t>=3.43f)
                        controller.Perform(task==DayTask.Stretch?CompanionAction.Yawn:CompanionAction.Wave,CompanionExpression.Smile,DirectionAtGoal);
                    float duration=task==DayTask.PlayPom?24:BedJob?SleepDuration:IsDeskJob(task)?DeskDuration:task==DayTask.Swim?24:task==DayTask.Shower?26:task==DayTask.Toilet?20:task==DayTask.Television?tvDuration:task==DayTask.Wash||task==DayTask.Mirror?6:
                        task==DayTask.Tea||task==DayTask.Stretch||task==DayTask.Window?6.85f:10;
                    if(t<duration||(task==DayTask.PlayPom&&controller.pom.Held))return;
                    RecordActivity(task);
                    }
                    ReconcilePlan(task);
                    ReleaseActivity();
                    if(FinishRoutine())break;
                    if(SofaTask||controller.Resting){
                        controller.Rest(0);
                        SetStage(Stage.Stand,"起身",task==DayTask.Recover?"睡了整整一天，好多了！谢谢你替我盖好被子。":"起来走一走吧。");
                    }else if(task==DayTask.Wash&&!ScheduleLocked){
                        task=DayTask.Mirror;StartActivity();
                    }else AfterStanding();
                    break;
                case Stage.Stand:
                    if(!controller.Resting||controller.ReadyToLeaveBed){
                        bool fromSofa=SofaTask;
                        if(controller.ReadyToLeaveBed){SetBed(0);controller.Tick(0);}
                        AfterStanding();
                        // A quiet pause skips BeginRoam's usual camera reset.
                        if(fromSofa&&phase==Stage.Pause)ResetDayView();
                    }
                    break;
                case Stage.Wander:if(!controller.Moving){if(ScheduleLocked)WaitForCommand();else PauseWalk();}break;
                case Stage.Pause:
                    if(ScheduleLocked)break;
                    if(RestForCare){
                        if(elapsedDay>=quietDuration)QuietBreak();
                        break;
                    }
                    if(elapsedDay>(StopReady?.75f:1.25f)){
                        if(NextStop())break;
                        if(daySeconds>=DayDuration||extraWalks>0||stopIndex<route.Length){
                            if(extraWalks>0)extraWalks--;
                            BeginRoam();
                        }else if(extraJobs>0&&daySeconds<DayDuration-20){
                            extraJobs--;controller.EndDayTask();task=PickJob(DayTask.None);ApproachTask();
                        }else BeginRoam();
                    }
                    break;
                case Stage.Transfer:
                    if(prev<.38f&&elapsedDay>=.38f){
                        ReleaseActivity();
                        SetBed(0);
                        VisitRoom(followingRoom);Studio.SetFree(true);
                        CollectTopics();Refresh();
                    }
                    fadeSheet.color=new Color(1,.91f,.94f,Mathf.SmoothStep(0,1,Mathf.Min(elapsedDay,.8f-elapsedDay)/.34f));
                    if(elapsedDay>=.8f){fadeSheet.gameObject.SetActive(false);BeginVisit(arrivalJob);arrivalJob=DayTask.None;}
                    break;
                case Stage.Leaving:if(!controller.Resting)EndObservation();break;
            }
        }
        public void StopObservation(){
            if(!Observing||phase==Stage.Leaving)return;
            ClearView(false);manualVisit=ScheduleLocked=false;eveningStay=0;followUp=DayTask.None;RememberNight();CloseChoices();requestedNext=DayTask.None;
            fadeSheet.gameObject.SetActive(false);
            ReleaseActivity();
            if(controller.Furniture==2){SetBed(0);controller.Tick(0);}
            if(controller.Resting){
                controller.Rest(0);SetStage(Stage.Leaving,"起身","等我站稳就好啦。");
            }else EndObservation();
        }
        void EndObservation(){
            if(controller.Furniture!=0)SetBed(0);
            if(Studio.Park)VisitRoom(parkOrigin);
            StopFlight();EndClock();ClearEveningLight();Studio.Observing=false;Studio.SetFree(false);
            controller.FaceMe();
            tool=0;RefreshAppearance();Panel(0);CollectTopics();
            Show(CareSeconds>0?CareRequest():HasShawl?"毛毯暖和着呢。坐到沙发上一起聊聊吧？":"回来啦。刚才我在做什么，你看到了吗？",true);Refresh();
        }
    }

    public partial class CharacterCompanionController {
        public DayTask activity;
        public float activityTime;
        public bool WalkDay(Vector3 point,float angle,bool brisk=false){
            if(!TryWalk(point,brisk))return false;
            exitAngle=angle;turnOut=TurnDuration(heading,exitAngle);speak=0;
            return true;
        }
        public void TurnTo(float angle){targetYaw=angle;}
        public void Perform(CompanionAction pose,CompanionExpression exp,float angle){
            React(pose,exp,0);targetYaw=angle;
        }
        public void EndDayTask(){
            if(Moving){
                Moving=false;AtWindow=false;AtCustom=CustomWalk=true;Destination=spot;WalkAmount=0;
            }
            activity=DayTask.None;activityTime=0;SetMood(0);
            action=CompanionAction.None;gestureTime=emoteTime=100;speak=0;blending=false;
        }
        void DayPose(){
            if(studio.Park||Moving||!studio.Observing)return;
            float t=activityTime;
            if(activity==DayTask.Swim)SwimPose(t);
            else if(activity==DayTask.Eat||activity==DayTask.Computer||activity==DayTask.Chair)DeskPose(activity,t);
            else if(studio.Bath)BathPose(activity,t);
            else if(studio.Lake)LakePose(activity,t);
            else HomePose(activity,t);
            if(activity==DayTask.Television){
                var local=transform.InverseTransformPoint(new Vector3(2.325f,1.355f,-2.065f))-transform.InverseTransformPoint(Bone("head").position);
                float yawToTV=Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg;
                Bone("head").localRotation*=Quaternion.Euler(-3.3f+Mathf.Sin(t*2)*1.25f,yawToTV+3*Mathf.Sin(t*.95f),Mathf.Sin(t*1.34f)*3.1f);
                float point=Gate(t-2.3f,.55f,2.24f,.62f);
                if(point>0)Reach(true,new Vector3(.154f,1.18f,.375f),new Vector3(1,-.6f,0),Vector3.forward,Vector3.up,point);
            }else if(activity==DayTask.Wash||activity==DayTask.Mirror){
                SinkPose(t,activity==DayTask.Mirror);
            }else if(activity==DayTask.Tea){
                float k=Gate(t,.72f,6.8f,.83f);
                float a=t*4.5f;
                Bone("spine").localRotation*=Quaternion.Euler(8*k,0,0);
                Bone("head").localRotation*=Quaternion.Euler(17*k,4*k,Mathf.Sin(t)*2*k);
                Reach(true,new Vector3(.114f+.037f*Mathf.Cos(a),1.121f+.008f*Mathf.Sin(a*2),.395f+.033f*Mathf.Sin(a)),
                    new Vector3(.86f,-1,-.4f),new Vector3(.01f,-.33f,1),Vector3.up,k);
                Curl(0,1+1.3f*k,0);
                Reach(false,new Vector3(-.046f,1.069f,.37f),new Vector3(-1,-.55f,-.48f),
                    new Vector3(.89f,-.3f,.39f),Vector3.up,k);
            }
        }
    }
}
