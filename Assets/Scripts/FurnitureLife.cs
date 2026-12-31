using System.Collections.Generic;
using UnityEngine;

namespace PinkCompanion {
    public static class DeskLayout {
        public static readonly Quaternion BedRotation=Quaternion.Euler(0,61.64f,0);
        public static readonly Vector3 Wardrobe=new Vector3(.99f,0,2.00f);
        public static readonly Vector3 Dining=new Vector3(.473f,0,1.87f);
        public const float Pull=.29f, StationPull=.282f;
        public static float Roll(float t,float duration){
            var phase=Mathf.Min(t,duration-t);
            return .315f*HomeMotion.Ramp(phase,.31f,.85f)-.033f*HomeMotion.Ramp(phase,2.18f,.65f);
        }
        public static float Slide(float t,float duration){
            float phase=Mathf.Min(t,duration-t);
            return .413f*HomeMotion.Ramp(phase,.37f,.79f)-(.413f-Pull)*HomeMotion.Ramp(phase,2.4f,.59f);
        }
    }
    public partial class CharacterCompanionController {
        public float DeskSit {get;private set;}
        public Vector3 DeskFocus {get;private set;}
        public Vector3 WorkOffset {get;private set;}
        Vector3 deskSeat;
        bool usingDesk;
        internal bool atDesktop;
        float deskLength;
        MealKind meal;
        internal void BeginDesk(Vector3 seat,float height,float duration,MealKind food){
            usingDesk=true;
            deskLength=duration;meal=food;
            WorkOffset=transform.InverseTransformPoint(seat+Vector3.up*(height-HomeMotion.Counter));
            deskSeat=transform.InverseTransformPoint(seat);
        }
        public void EndDesk(){
            if(!usingDesk)return;
            usingDesk=atDesktop=false;
            Sitting=DeskSit=0;Furniture=0;RestHem(0);
            DeskFocus=WorkOffset=Vector3.zero;
            Bone("upperChest").localRotation=rest[Bone("upperChest")];
        }
        void DeskPose(DayTask job,float t){
            if(!usingDesk)return;
            float remaining=deskLength-t;
            var phase=Mathf.Min(t,remaining);
            // On rising, plant both feet under the knees, tip the torso first,
            // then lift the hips. Start stepping away only once the seat is clear.
            bool rising=remaining<3.15f;
            float sit=DeskSit=Sitting=rising?HomeMotion.Ramp(remaining,1.73f,1.04f):HomeMotion.Ramp(phase,1.85f,1.09f);
            // Two short side steps. Reversing the path makes the outside foot
            // lead on exit too. The stance foot stays planted during each step.
            float travel=4*Mathf.Clamp01(rising?(remaining-.65f)/1.08f:(phase-.93f)/1.18f);
            float Advance(float phaseOfFoot)=>.5f*(Ease(phaseOfFoot)+Ease(phaseOfFoot-2));
            float step=(Advance(travel)+Advance(travel-1))*.5f;
            float slide=atDesktop?DeskLayout.StationPull-DeskLayout.Roll(t,deskLength):DeskLayout.Pull-DeskLayout.Slide(t,deskLength);
            float bend=Mathf.Sin(sit*Mathf.PI);
            float brace=Gate(3.13f-remaining,.58f,1.61f,.69f);
            float pause=job==DayTask.Eat&&deskLength>16?Gate(t-12.89f,.68f,deskLength-16.15f,.72f):0;
            // Release the rail as the chair stops, before the hip passes the hand.
            float pull=HomeMotion.Ramp(phase,0,.39f)*(1-HomeMotion.Ramp(phase,.79f,.35f));
            Furniture=1;Lying=0;RestHem(sit);
            var start=transform.InverseTransformPoint(waist.position);
            var chair=deskSeat+Vector3.forward*slide;
            var center=Vector3.Lerp(start,new Vector3(chair.x,start.y,deskSeat.z+(atDesktop?.145f:.30f)),step);
            center=Vector3.Lerp(center,chair+Vector3.up*(atDesktop?.554f:.645f),sit);
            center.z+=.044f*brace;
            center.y+=.016f*bend+.012f*Mathf.Sin(step*Mathf.PI*2);
            waist.position=transform.TransformPoint(center);
            DeskFocus=transform.TransformVector(new Vector3(center.x,0,center.z));
            RestOrient(waist,RestAngle(0,-6),sit);
            Contact FootTarget(Leg leg,int sign){
                var end=leg.sole;
                float phaseOfFoot=travel-(sign*deskSeat.x>=0?0:1);
                float f=Advance(phaseOfFoot);
                end.x=Mathf.Lerp(end.x,deskSeat.x+sign*.076f,f);
                end.z=Mathf.Lerp(end.z,deskSeat.z+(atDesktop?.293f:.36f)-.038f*brace,f);
                var at=transform.TransformPoint(new Vector3(end.x,0,end.z));
                float lift=Mathf.Sin(2*Mathf.PI*f);
                end.y+=floor.Height(at)-at.y+.038f*lift*lift+(yogaOutfit?0:sit*.009f);
                return new Contact(end,Quaternion.Euler(yogaOutfit?0:9*sit,0,0));
            }
            var rightTarget=FootTarget(right,1);
            var leftTarget=FootTarget(left,-1);
            float settle=Mathf.Max(0,Mathf.Max(Clearance(right,rightTarget),Clearance(left,leftTarget)));
            waist.position-=Vector3.up*settle;
            center.y-=settle;
            PoseLeg(right,rightTarget);PoseLeg(left,leftTarget);
            float fold=(rising?15:24)*bend-3*sit+12*brace-4*pause;
            Bone("upperChest").localRotation=rest[Bone("upperChest")];
            RestOrient(Bone("spine"),RestAngle(0,fold),sit+bend*.4f);
            RestOrient(Bone("chest"),RestAngle(0,fold+1.3f*Mathf.Sin(clock*1.6f)),sit+bend*.4f);
            RestOrient(Bone("head"),RestAngle(-4+5*Mathf.Sin(t*1.6f),3+7*brace-6*pause,-2+16*pause*Mathf.Sin((t-13)*.96f)),sit);
            if(pull>0){
                Bone("chest").localRotation*=Quaternion.Euler(8*pull,26*pull,0);
                Bone("head").localRotation*=Quaternion.Euler(14*pull,25*pull,0);
                var rail=chair+(atDesktop?new Vector3(.134f,.785f,-.216f):new Vector3(-.173f,.976f,-.298f));
                HomeReach(0,rail,new Vector3(.7f,-.7f,.18f),Vector3.forward,pull,2.15f);
            }
            for(int i=0;i<2;i++){
                int sign=i==0?1:-1;
                var wrist=center+new Vector3(sign*(.12f+.115f*bend),.081f,.187f+.089f*bend);
                if(yogaOutfit&&job==DayTask.Chair)wrist.y-=.016f*sit;
                wrist+=new Vector3(-sign*.02f,-.017f,.049f)*brace;
                HomeReach(i,wrist,new Vector3(-sign*.15f,-.41f,1),Vector3.left*sign,Mathf.Max(sit,brace*.76f),.68f);
            }
            if(pause>0&&job==DayTask.Eat){
                // A little pat after lunch, followed by a slow look out of the window.
                var chest=transform.InverseTransformPoint(Bone("spine").position);
                var pat=chest+new Vector3(.058f,.035f+.018f*Mathf.Sin(t*4.3f),.161f);
                var fingers=new Vector3(-.91f,-.32f,-.09f);
                if(yogaOutfit){
                    // Clear the thigh on the way to the abdomen and back.
                    pat+=new Vector3(0,.054f,.015f);
                    fingers.y=.05f;
                }
                HomeReach(0,pat,fingers,Vector3.up,pause,.72f);
            }
            if(atDesktop)StationPose(t,remaining);
            else if(t>=3&&t<=13)HomePose(job,t-3);
        }
    }

    public partial class CompanionUI {
        Transform diningChair,workingChair;
        public float DeskDuration {get;private set;}=16f;
        bool IsDeskJob(DayTask job)=>job==DayTask.Chair||job==DayTask.Eat||job==DayTask.Computer;
        Vector3 DeskGoal(DayTask job)=>job==DayTask.Computer?StationApproach:new Vector3(1.16f,0,1.28f);
        float DeskAngle(DayTask job)=>job==DayTask.Computer?151.64f:-90f;
        void DeskView(DayTask job){
            if(job==DayTask.Computer)StationCamera();
            else if(job==DayTask.Eat)Studio.DayView(-134,19,2.53f,-.016f,.045f);
            else Studio.DayView(-152,16,2.69f,-.055f);
        }
        void DeskStart(DayTask job){
            if(job==DayTask.Computer){BeginStation();return;}
            workingChair=diningChair;
            var seat=workingChair.position-Quaternion.Euler(0,DeskAngle(job),0)*Vector3.forward*DeskLayout.Pull;
            DeskDuration=16;
            if(job==DayTask.Eat)ChooseMeal();
            controller.BeginDesk(seat,.818f,DeskDuration,servedMeal);
            HomeStart(job);
        }
        void DeskTick(DayTask job,float t){
            if(!workingChair)return;
            if(workingChair==stationChair){TickStation(t);return;}
            workingChair.localPosition=DeskLayout.Dining+Vector3.right*DeskLayout.Slide(t,DeskDuration);
            HomeTick(job,Mathf.Clamp(t-3,0,10));
            if(job==DayTask.Eat&&t>=12.6f&&!mealFinished){
                mealFinished=true;
                controller.FinishMeal();NoteMeal();
            }
        }
        void DeskStop(){
            orderedMeal=null;
            if(!workingChair)return;
            if(workingChair==stationChair)EndStation();
            else workingChair.localPosition=DeskLayout.Dining;
            workingChair=null;
            controller.EndDesk();
            HomeStop();
        }
        sealed class MovingPart {
            public Transform piece;
            public Vector3 start,travel;
            public float angle,fraction;
            public bool open;
            public MovingPart other;
            public float clearance;
        }
        readonly List<MovingPart> doors=new List<MovingPart>();
        MovingPart Door(int room,Transform piece,string label,float angle,Vector3 travel=default,float clearance=0){
            var moving=new MovingPart{piece=piece,start=piece.localPosition,angle=angle,travel=travel,clearance=clearance};
            doors.Add(moving);
            RegisterItem(room,piece,label,()=>{
                moving.open=!moving.open;
                if(moving.open&&moving.other!=null)moving.other.open=false;
            });
            return moving;
        }
        void TickFurnishings(float dt){
            foreach(var p in doors){
                // An open drawer or swing door should yield to a passing actor.
                if(p.open&&p.clearance>0&&p.piece.gameObject.activeInHierarchy){
                    var offset=p.piece.parent.InverseTransformPoint(controller.transform.position+controller.DeskFocus)-p.start;
                    if(offset.x*offset.x+offset.z*offset.z<p.clearance*p.clearance)p.open=false;
                }
                float goal=p.open?1:0;
                if(p.fraction==goal)continue;
                p.fraction=Mathf.MoveTowards(p.fraction,goal,dt*(p.open?1.58f:2.6f));
                float ease=Mathf.SmoothStep(0,1,p.fraction);
                p.piece.localRotation=Quaternion.Euler(0,ease*p.angle,0);
                p.piece.localPosition=p.start+p.travel*ease;
            }
        }
        Transform PanelPiece(Transform parent,string name,Vector3 at,Vector3 size,string color)=>
            HomePart(parent,name,PrimitiveType.Cube,at,size,color);
        void FurnishInteractive(){
            var kitchen=Studio.kitchen.transform;
            diningChair=kitchen.Find("DiningChair");
            RegisterItem(3,diningChair,"拉椅坐下",()=>RequestJob(DayTask.Chair));
            RegisterSpot(3,new Vector3(.19f,.832f,1.87f),new Vector3(.49f,.1f,.49f),"坐下吃饭",()=>RequestJob(DayTask.Eat));
            var fridge=Door(3,kitchen.Find("FridgeHinge"),"冰箱开关",-98,default,1.43f);
            var cabinet=Door(3,kitchen.Find("CupboardHinge"),"橱柜开关",-94,default,1.13f);
            void Stock(MovingPart door,string name,Vector3 position,int angle,DayTask job){
                var item=PlaceItem(name,kitchen,position,Quaternion.Euler(0,angle,0));
                if(job==DayTask.Eat){
                    var food=PrepareSnack(item,name);
                    RegisterItem(3,item,SnackLabel(name),()=>{door.open=false;RequestMeal(food);},()=>door.fraction>.78f);
                }else RegisterItem(3,item,"取碗做饭",()=>{door.open=false;RequestJob(job);},()=>door.fraction>.78f);
            }
            Stock(cabinet,"SmallBowl_01",new Vector3(-.88f,.059f,-2.846f),0,DayTask.Cook);
            Stock(fridge,"Pudding_01",new Vector3(2.03f,.841f,-2.25f),0,DayTask.Eat);
            Stock(fridge,"ButterToast_01",new Vector3(2.045f,1.077f,-1.964f),-7,DayTask.Eat);
            Stock(fridge,"Strawberry_01",new Vector3(2.026f,1.077f,-2.22f),0,DayTask.Eat);
            Stock(fridge,"SmallBowl_01",new Vector3(2.04f,.578f,-1.958f),0,DayTask.Cook);
            for(int i=0;i<3;i++){
                var bottle=HomeGroup(kitchen,"Juice",new Vector3(2.06f,1.601f,-2.25f+.136f*i));
                HomePart(bottle,"Bottle",PrimitiveType.Cylinder,Vector3.up*.088f,new Vector3(.087f,.088f,.087f),i==0?"F7AA98":i==1?"F6DE9E":"DCE3AC");
                HomePart(bottle,"Label",PrimitiveType.Cylinder,Vector3.up*.09f,new Vector3(.089f,.033f,.089f),"FFF0D9");
                HomePart(bottle,"Cap",PrimitiveType.Cylinder,Vector3.up*.186f,new Vector3(.064f,.012f,.064f),"DA7988");
            }
            var room=HomeGroup(Studio.bedroom.transform,"Study corner",Vector3.zero);
            room.SetPositionAndRotation(Vector3.zero,DeskLayout.BedRotation);
            room.localScale=Vector3.one;
            BuildStation();
            BuildWardrobe(room);
        }
        void BuildWardrobe(Transform room){
            var frame=HomeGroup(room,"Rose wardrobe",DeskLayout.Wardrobe);
            PanelPiece(frame,"Back",new Vector3(0,.91f,.217f),new Vector3(.86f,1.758f,.028f),"BC816B");
            PanelPiece(frame,"Crown",new Vector3(0,1.783f,0),new Vector3(.899f,.045f,.49f),"E4AA87");
            for(int i=0;i<4;i++){
                float height=i==0?.055f:i==1?.386f:i==2?.86f:1.33f;
                PanelPiece(frame,"Shelf",new Vector3(0,height,.012f),new Vector3(.826f,.031f,.384f),"F3BE95");
            }
            MovingPart leftPanel=null;
            for(int side=-1;side<=1;side+=2){
                PanelPiece(frame,"Side",new Vector3(side*.426f,.896f,0),new Vector3(.03f,1.785f,.466f),"FFDDAD");
                // Two offset tracks keep both panels outside the walking aisle.
                var door=HomeGroup(frame,side<0?"Wardrobe left":"Wardrobe right",new Vector3(.41f*side,0,side<0?-.262f:-.205f));
                PanelPiece(door,"Front",new Vector3(-.204f*side,1.078f,0),new Vector3(.404f,1.345f,.031f),"FFE0CA");
                PanelPiece(door,"Inset",new Vector3(-.204f*side,1.078f,-.017f),new Vector3(.331f,1.268f,.011f),"F5B7BE");
                PanelPiece(door,"Pull",new Vector3(-.346f*side,1.015f,-.025f),new Vector3(.029f,.144f,.008f),"AC6463");
                var panel=Door(1,door,side<0?"左柜门":"右柜门",0,Vector3.left*(side*.399f));
                if(side<0)leftPanel=panel;
                else {leftPanel.other=panel;panel.other=leftPanel;}
                for(int n=0;n<3;n++){
                    var towel=PlaceItem("HandTowel_01_Folded",frame,new Vector3(.19f*side,.403f+n*.024f,.021f),Quaternion.Euler(0,n*4,0));
                    towel.localScale*=.96f;
                }
            }
            // The new textile pieces replace the two boxes on the upper shelf.
            var bag=PlaceItem("ClothBag_01",frame,new Vector3(-.20f,1.346f,.026f),Quaternion.identity);
            RegisterItem(1,bag,"旅行布袋",()=>{
                if(!Observing)OpenTrip();
                else activityText.text="小布袋装好了。回去聊天时点「话题」里的旅行手账吧。";
            },()=>leftPanel.fraction>.85f);
            var blanket=PlaceItem("Blanket_01_Folded",frame,new Vector3(.185f,1.346f,0),Quaternion.identity);
            blanket.localScale*=.78f;
            RegisterItem(1,blanket,"披毯子",()=>CareJob(DayTask.Wrap),()=>leftPanel.other.fraction>.85f);
            var drawer=HomeGroup(frame,"Drawer",new Vector3(0,.072f,0));
            PanelPiece(drawer,"Face",new Vector3(0,.146f,-.228f),new Vector3(.816f,.286f,.031f),"FFD4C1");
            PanelPiece(drawer,"Base",new Vector3(0,.021f,0),new Vector3(.798f,.028f,.425f),"D19D7A");
            PanelPiece(drawer,"Handle",new Vector3(0,.159f,-.258f),new Vector3(.168f,.031f,.046f),"A86361");
            for(int side=-1;side<=1;side+=2)
                PanelPiece(drawer,"Side",new Vector3(side*.39f,.106f,0),new Vector3(.024f,.176f,.422f),"E4B58B");
            var letter=PlaceItem("Envelope_01",drawer,new Vector3(-.15f,.036f,-.097f),Quaternion.Euler(0,-19,0));
            PlaceItem("Postcard_01",drawer,new Vector3(.154f,.036f,-.083f),Quaternion.Euler(0,10,0));
            var pull=Door(1,drawer,"抽屉",0,Vector3.back*.339f,1.18f);
            RegisterItem(1,letter,"读来信",()=>{leaf=0;OpenBook();},()=>pull.fraction>.85f);
            var stack=HomeGroup(frame,"Folded cotton",new Vector3(-.198f,.877f,-.012f));
            for(int i=0;i<4;i++){
                var towel=PlaceItem("HandTowel_01_Folded",stack,new Vector3(0,i*.043f,0),Quaternion.Euler(0,(i%2)*4-2,0));
                towel.localScale*=1.8f;
            }
            RegisterItem(1,stack,"叠好的衣物",()=>{
                if(Observing)activityText.text="这一摞刚晒好，闻起来有阳光的味道。";
                else if(tool==0)Show("一条给你，一条给我。刚晒好的毛巾软软的。",true);
                else Studio.ShowDetail("叠好的衣物",new Bounds(stack.position+Vector3.up*.086f,Vector3.one*.3f));
            },()=>leftPanel.fraction>.85f);
            PlaceItem("Furball_01",frame,new Vector3(.164f,.877f,-.041f),Quaternion.identity);
        }
    }
}
