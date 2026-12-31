using UnityEngine;

namespace PinkCompanion {
    // Original Part01 (desk electronics) and Part12 (rolling chair) are in
    // room coordinates. All anchors below use the bedroom's orthogonal basis.
    public partial class CompanionUI {
        static Vector3 AtDesk(float x,float y,float z)=>DeskLayout.BedRotation*new Vector3(x,y,z);
        static readonly Vector3 DeskAisle=AtDesk(1.355f,0,1.392f);
        static readonly Vector3 StationApproach=AtDesk(2.31f,0,1.31f);
        static readonly Vector3 DesktopScreenCenter=AtDesk(3.3208f,1.041f,1.914f);
        Transform stationChair;
        Vector3 stationRest;
        Renderer stationDisplay;
        MaterialPropertyBlock stationProps;
        float tvDuration;
        int stationView;
        bool stationGame;
        public bool DesktopActive=>Observing&&workingChair&&workingChair==stationChair;
        void BuildStation(){
            stationChair=Studio.bedroom.transform.Find("Part12");
            stationRest=stationChair.localPosition;
            // The monitor is tilted back 8.93 degrees and toed in 4.42 degrees.
            // Keep its original shell, glass, stand, mouse and keyboard.
            var panel=HomePart(Studio.bedroom.transform,"Display surface",PrimitiveType.Quad,Vector3.zero,new Vector3(.638f,.378f,1),"FFFFFF");
            panel.SetPositionAndRotation(DesktopScreenCenter,DeskLayout.BedRotation*Quaternion.Euler(8.93f,85.58f,0));
            stationDisplay=panel.GetComponent<Renderer>();stationDisplay.sharedMaterial=homeDisplay;
            stationProps=new MaterialPropertyBlock();stationProps.SetFloat("_Mode",4);
            stationDisplay.SetPropertyBlock(stationProps);stationDisplay.enabled=false;
            RegisterSpot(1,DesktopScreenCenter,new Vector3(.52f,.416f,.375f),"台式电脑",RequestComputer);
            RegisterItem(1,stationChair,"坐转椅",RequestComputer,()=>!DesktopActive);

        }
        public void RequestComputer(){
            if(!Studio.Bedroom||Night||ChangingRoom||ActivityOverlay||RestMode||WordOpen||QuietTime||
                Observing&&phase==Stage.Leaving)return;
            if(Observing&&task==DayTask.Computer&&
                (phase==Stage.Start||phase==Stage.Approach||phase==Stage.Activity)){
                if(DesktopActive)CycleStationView();
                return;
            }
            if(Observing){PlayerChoice();CloseChoices();autoDelay=15;Schedule(DayTask.Computer);}
            else ObserveActivity(DayTask.Computer);
        }
        void StationCamera(){
            if(stationView==1)Studio.DayView(-98,14,2.44f,.068f,.31f);
            else if(stationView==2)Studio.DayView(-46,14,1.95f,.149f,.322f);
            else Studio.DayView(-67,18,Studio.lens.aspect<.51f?2.64f:2.43f,.034f,.252f);
        }
        public void CycleStationView(){
            stationView=(stationView+1)%3;
            StationCamera();
        }
        void BeginStation(){
            workingChair=stationChair;
            DeskDuration=playerJob||AwakeEvening?42:23;
            controller.atDesktop=true;
            controller.BeginDesk(AtDesk(2.464f,0,1.862f),.689f,DeskDuration,servedMeal);
            stationDisplay.enabled=true;
            stationGame=false;
            HomeStart(DayTask.Computer);
            activityName.text="粉色卧室  ·  台式电脑";
            activityText.text=Notebook.ticketStep==1?"票画好啦，点「聊聊天」帮我盖个章吧。":"画板打开啦。坐这边，刚好能看见。";
        }
        void TickStation(float t){
            float slide=DeskLayout.Roll(t,DeskDuration);
            stationChair.localPosition=stationRest+AtDesk(-slide,0,-slide*.17f);
            stationProps.SetFloat("_Mode",stationGame?5:TicketMode);
            stationProps.SetFloat("_Age",Mathf.Max(0,t-2.85f));
            stationDisplay.SetPropertyBlock(stationProps);
        }
        void EndStation(){
            stationChair.localPosition=stationRest;
            stationDisplay.enabled=false;stationView=0;
        }
        void WindDownSeat(){
            if(phase!=Stage.Activity)return;
            if(task==DayTask.Television)tvDuration=Mathf.Min(tvDuration,elapsedDay+1f);
            if(task==DayTask.Computer){
                DeskDuration=Mathf.Min(DeskDuration,Mathf.Max(7f,elapsedDay+4.2f));
                controller.SetDeskLength(DeskDuration);
            }
        }
    }
    public partial class CharacterCompanionController {
        internal void SetDeskLength(float length)=>deskLength=length;
        void StationPose(float t,float remaining){
            float weight=HomeMotion.Ramp(Mathf.Min(t,remaining),2.75f,.78f);
            if(weight<=0)return;
            // Move the right hand between the key bed and mouse. The left
            // wrist follows an independent series of brief presses.
            float mouse=Mathf.SmoothStep(0,1,Mathf.Clamp01(.5f+1.68f*Mathf.Sin((t-3.1f)*.90f)));
            float glance=.5f+.5f*Mathf.Cos(t*1.44f);
            Bone("spine").localRotation*=Quaternion.Euler((12+2*glance)*weight,0,0);
            Bone("head").localRotation*=Quaternion.Euler((2+9*glance*glance)*weight,(2.4f*Mathf.Sin(t)-2)*weight,0);
            for(int i=0;i<2;i++){
                int sign=i==0?1:-1;
                float tap=Mathf.Max(0,Mathf.Sin(13*t+i*2.1f));
                var wrist=deskSeat+new Vector3(sign*.094f+.011f*Mathf.Sin(t*3.2f+i),.769f-.007f*tap,.272f+.012f*Mathf.Cos(t*3.4f+i));
                if(i==0){
                    wrist=Vector3.Lerp(wrist,deskSeat+new Vector3(.277f+.005f*Mathf.Sin(t*2.2f),.769f-.003f*tap,.291f),mouse);
                    wrist.y+=.031f*4*mouse*(1-mouse);
                }
                HomeReach(i,wrist,new Vector3(-sign*.10f,-.26f,1),Vector3.left*sign,weight,.82f+.22f*tap,.14f);
            }
        }
    }
}
