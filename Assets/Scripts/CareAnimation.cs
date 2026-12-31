using UnityEngine;

namespace PinkCompanion {
    public partial class CharacterCompanionController {
        internal float HealthBlush,Hot;
        internal bool Sick,Sneeze,PeriodRest,WearingShawl,Comforted;
        internal bool SofaHug,SofaWrap;
        internal float SofaCareTime;

        // Offsets use the upright VRM axes, independent of how this outfit binds the head.
        internal Vector3 FaceOffset(Vector3 local){
            var head=Bone("head");
            return head.position+(head.rotation*Quaternion.Inverse(bindWorld[head]))*local;
        }
        Vector3 CareFacePoint(float x,float y,float z)=>
            transform.InverseTransformPoint(FaceOffset(new Vector3(x,y,z)));

        enum IdleCare { None, Chills, Pollen, Cramps, Heat, Shawl, Settled, SeatHug, SeatWrap, SeatCramps }
        IdleCare idleCare;
        float careSince,nextCareBeat,careMix,relief,shawlMix;
        float careBlink,carePout,careBreath,careTired,careFrown,careBrush;
        int careVariant;
        bool deliberateGesture;
        public bool CarePoseActive=>careMix>0;
        public float CarePoseWeight=>Ease(careMix);

        bool CareExcluded=>TravelFrame!=null||AtPastime;
        IdleCare RequestedCare {
            get{
                if(CareExcluded||Moving||Picking)return IdleCare.None;
                if(Resting||Furniture!=0){
                    if(Furniture!=1||RestTarget!=1||Sitting<.72f)return IdleCare.None;
                    if(activity!=DayTask.None&&activity!=DayTask.Hug&&activity!=DayTask.Wrap)return IdleCare.None;
                    if(SofaHug)return IdleCare.SeatHug;
                    if(SofaWrap||WearingShawl||Sick)return IdleCare.SeatWrap;
                    return PeriodRest?IdleCare.SeatCramps:IdleCare.None;
                }
                // Pausing after a walk still has the Roam tag. Only programmed
                // activities that need the hands should displace the care layer.
                if(activity!=DayTask.None&&activity!=DayTask.Roam&&
                   activity!=DayTask.Window&&activity!=DayTask.LakeWatch&&activity!=DayTask.PlayPom)return IdleCare.None;
                if(Sick)return WearingShawl?IdleCare.Shawl:IdleCare.Chills;
                return PeriodRest?IdleCare.Cramps:Sneeze?IdleCare.Pollen:
                    Hot>=60?IdleCare.Heat:WearingShawl?IdleCare.Shawl:Comforted?IdleCare.Settled:IdleCare.None;
            }
        }
        void CopyCare(CharacterCompanionController other){
            Sick=other.Sick;Sneeze=other.Sneeze;PeriodRest=other.PeriodRest;Hot=other.Hot;
            HealthBlush=other.HealthBlush;WearingShawl=other.WearingShawl;Comforted=other.Comforted;
            SofaHug=SofaWrap=deliberateGesture=false;
            idleCare=other.idleCare;careMix=other.careMix;relief=other.relief;shawlMix=other.shawlMix;
            careVariant=other.careVariant;careSince=other.careSince;nextCareBeat=other.nextCareBeat;
        }
        void StepCare(float dt){
            if(action==CompanionAction.None||action==CompanionAction.Walk||gestureTime>=3.3f)
                deliberateGesture=false;
            if(CareExcluded){
                idleCare=IdleCare.None;careMix=0;
                return;
            }
            var next=deliberateGesture?IdleCare.None:RequestedCare;
            if(next!=IdleCare.None&&action!=CompanionAction.None){
                // An event can arrive halfway through a wave. Retire the gesture
                // once, including camera headroom and any associated wink.
                if(gestureTime<3.3f){SaveGesture();gestureTime=0;}
                action=CompanionAction.None;
            }
            if(careMix==0&&next!=idleCare){
                idleCare=next;
                if(next!=IdleCare.None){
                    careSince=clock;nextCareBeat=clock+Random.Range(8f,13f);careVariant=0;
                }
            }
            bool hold=idleCare!=IdleCare.None&&next==idleCare;
            careMix=Mathf.MoveTowards(careMix,hold?1:0,dt/(hold?.5f:.29f));
            relief=Mathf.MoveTowards(relief,Comforted?1:0,dt/1.1f);
            shawlMix=Mathf.MoveTowards(shawlMix,WearingShawl?1:0,dt/.38f);
            if(hold&&clock>=nextCareBeat){
                careSince=clock;nextCareBeat=clock+Random.Range(8f,14f);
                careVariant=(careVariant+Random.Range(1,3))%3;
            }
        }

        // Pillow_01 measures 38 x 35 x 16.4 cm and has a bottom-centre pivot.
        // Solve the prop and the wrists in the same moving chest frame.
        Quaternion LocalChest=>Quaternion.Inverse(transform.rotation)*ClothFrame(Bone("upperChest"));
        Vector3 ChestPoint(Vector3 point)=>transform.InverseTransformPoint(Bone("upperChest").position)+LocalChest*point;
        float SofaSqueeze=>.5f+.5f*Mathf.Sin(SofaCareTime*1.48f);
        internal Vector3 SofaPillowCenter=>ChestPoint(new Vector3(-.01f,-.220f+.006f*SofaSqueeze,.220f-.009f*SofaSqueeze));
        internal Quaternion SofaPillowRotation=>LocalChest*Quaternion.Euler(-7,0,-4);
        void HugOnSofa(float w,float lean){
            float squeeze=SofaSqueeze;
            CareTilt(w,8+3*squeeze,-2,3+lean);
            var pivot=SofaPillowCenter;
            var rotation=SofaPillowRotation;
            for(int i=0;i<2;i++){
                int s=i==0?1:-1;
                var point=pivot+rotation*new Vector3(s*(.139f-.011f*squeeze),.15f+.045f*s,.083f);
                CareHand(i,point,rotation*new Vector3(-s,.22f,.11f),rotation*Vector3.up,w,.85f);
            }
        }
        void GatherShawl(float w,float pull){
            var rotation=LocalChest;
            for(int i=0;i<2;i++){
                int s=i==0?1:-1;
                var point=ChestPoint(new Vector3(s*(.082f-.014f*pull),-.095f+.02f*s+.02f*pull,.215f));
                CareHand(i,point,rotation*new Vector3(-s*.62f,.83f,-.43f),rotation*Vector3.up,w,2.25f);
            }
        }

        // The torso moves first. Solve the wrists afterwards in actor space, so
        // that a nod does not move the rim of the cup away from the mouth.
        void CareHand(int side,Vector3 point,Vector3 fingers,Vector3 thumb,float w,
                      float grip=1,float elbowForward=-.22f){
            if(w<=0)return;
            int sign=side==0?1:-1;
            var shoulder=Bone(side==0?"rightUpperArm":"leftUpperArm");
            point.y+=1.335f-transform.InverseTransformPoint(shoulder.position).y;
            Reach(side==0,point,new Vector3(sign,-.84f,elbowForward),fingers,thumb,w);
            if(grip<=0)PoseDigits(side,w,false,true);
            else Curl(side,grip,0,w);
        }
        void CareTilt(float w,float pitch,float yaw=0,float roll=0){
            Bone("head").localRotation*=Quaternion.Euler(pitch*w,yaw*w,roll*w);
        }
        void HoldClose(float w,float shake,float relaxed=0){
            Bone("spine").localRotation*=Quaternion.Euler((5-3*relaxed)*w,0,shake*1.2f);
            CareTilt(w,8+shake-5*relaxed,-3,4);
            for(int i=0;i<2;i++){
                int s=i==0?1:-1;
                Bone(i==0?"rightShoulder":"leftShoulder").localRotation*=Quaternion.Euler(0,0,s*(5*w+shake*2));
                if(activity==DayTask.Wrap)
                    CareHand(i,new Vector3(-s*.059f,1.102f+.033f*s,.175f+.014f*s),
                        new Vector3(-s,.12f,-.33f),Vector3.up,w,2.55f,-.15f);
                else CareHand(i,new Vector3(-s*(.108f-.042f*relaxed),1.19f+.044f*s+shake*.004f-.06f*relaxed,.211f+.016f*s),
                        new Vector3(-s,.29f,-.48f),Vector3.up,w,1.6f);
            }
        }
        void CarePose(){
            careBlink=carePout=careBreath=careTired=careFrown=careBrush=0;
            if(CarePoseActive)IdleCarePose();
            if(CareExcluded||Moving||Resting||Furniture!=0||Picking)return;
            if(!studio.Observing||activity<DayTask.Drink||activity>=DayTask.Recover)return;
            float t=activityTime;
            float w=Gate(t,.65f,6.53f,.69f);
            if(w<=0)return;
            float active=Gate(t-.69f,.75f,4.73f,.86f);
            switch(activity){
                case DayTask.Drink:
                    DrinkPose(t,w);
                    break;
                case DayTask.Air:{
                    float aim=Gate(t-.4f,.78f,3.13f,.94f);
                    float press=Gate(t-1.28f,.14f,.35f,.18f);
                    CareTilt(w,-15*aim+6*(1-aim),6*aim,2);
                    var wrist=Vector3.Lerp(new Vector3(.105f,1.085f,.238f),
                        new Vector3(.137f,1.391f-.011f*press,.417f),aim);
                    CareHand(0,wrist,new Vector3(-.34f,.14f,1),Vector3.up,w,2.8f);
                    var thumb=gestureThumbs[0,0];
                    if(thumb)thumb.localRotation*=Quaternion.Euler(0,-29*w,24*press);
                    break;
                }
                case DayTask.Brush:{
                    float stroke=Mathf.Sin(22*t);
                    CareTilt(w,7,-5*Mathf.Sin(t*1.96f),2);
                    var lip=CareFacePoint(.014f*Mathf.Sin(2.2f*t)+.009f*stroke,-.031f+.003f*stroke,.101f);
                    // Toothbrush_Bristles and Grip in the supplied model are 87 mm apart.
                    var brush=Quaternion.Euler(-13,9,71)*new Vector3(0,.087f,-.008f);
                    var restPoint=new Vector3(.143f,1.143f,.265f);
                    CareHand(0,Vector3.Lerp(restPoint,lip-brush,active),
                        new Vector3(-.35f,.45f,.78f),Vector3.up,w,3.2f,.16f);
                    careBrush=active;
                    break;
                }
                case DayTask.Dry:{
                    float sweep=Mathf.Sin(t*3.05f);
                    CareTilt(active,3+4*sweep,-8,9);
                    var up=CareFacePoint(.333f,.014f+.078f*sweep,.079f+.055f*Mathf.Cos(t*3.05f));
                    CareHand(0,Vector3.Lerp(new Vector3(.264f,1.067f,.264f),up,active),
                        new Vector3(-.67f,.05f,.82f),Vector3.up,w,3.6f,.37f);
                    CareHand(1,CareFacePoint(-.144f,-.08f+.052f*Mathf.Sin(3*t),.037f),
                        new Vector3(.36f,1,-.06f),Vector3.back,active,0,.44f);
                    break;
                }
                case DayTask.Sweat:{
                    float sweep=.5f+.5f*Mathf.Cos(t*3.3f);
                    CareTilt(active,7,-4,3);
                    var brow=CareFacePoint(.095f-.118f*sweep,.059f,.146f);
                    CareHand(0,Vector3.Lerp(new Vector3(.218f,1.17f,.26f),brow,active),
                        new Vector3(-.76f,.45f,-.18f),Vector3.back,w,1.82f,.25f);
                    careBlink=.6f*active;
                    break;
                }
                case DayTask.Wipe:{
                    float pat=.5f+.5f*Mathf.Sin(t*5.6f);
                    CareTilt(active,10,-6,-8);
                    var towel=CareFacePoint(.202f+.022f*pat,.007f+.038f*Mathf.Cos(t*3),.055f);
                    CareHand(0,Vector3.Lerp(new Vector3(.202f,1.111f,.263f),towel,active),
                        new Vector3(-.55f,1,-.08f),Vector3.back,w,1.55f,.55f);
                    careBlink=active*.63f*pat;
                    break;
                }
                case DayTask.Hug:{
                    float squeeze=Gate(t-1.23f,.95f,3.17f,1);
                    CareTilt(w,10+4*squeeze,3,8*squeeze);
                    for(int i=0;i<2;i++){
                        int s=i==0?1:-1;
                        var wrist=new Vector3(s*(.167f-.046f*squeeze),1.129f+.044f*s,.276f+.015f*squeeze);
                        CareHand(i,wrist,new Vector3(-s,.24f,-.16f),Vector3.up,w,.85f);
                    }
                    careBlink=squeeze*.59f;
                    break;
                }
                case DayTask.Wrap:
                    HoldClose(w,0);
                    careBlink=active;
                    break;
                case DayTask.Tissue:{
                    float dab=Gate(t-.71f,.65f,3.19f,.86f);
                    CareTilt(w,6+4*dab,-2,3);
                    var nose=CareFacePoint(.036f+.008f*Mathf.Sin(t*6),-.035f,.136f);
                    CareHand(0,Vector3.Lerp(new Vector3(.112f,1.193f,.237f),nose,dab),
                        new Vector3(-.51f,.86f,.05f),Vector3.right,w,1.78f,.22f);
                    careBlink=dab*(.55f+.37f*Mathf.Sin(t*6));
                    break;
                }
            }
        }
        void DrinkPose(float t,float w){
            float sip=Gate(t-1.1f,1.07f,3,.81f);
            CareTilt(w,11-18*sip);
            float swallow=Gate(t-2.5f,.26f,.64f,.32f);
            Bone("neck").localRotation*=Quaternion.Euler(-2*swallow,0,0);
            var lip=CareFacePoint(0,-.03f,.096f);
            var rim=Quaternion.Euler(-23,0,0)*new Vector3(0,.112f,-.047f);
            var mid=Vector3.Lerp(new Vector3(0,1.146f,.251f),
                lip-rim+new Vector3(0,.031f,.016f),sip);
            mid.z+=.043f*Mathf.Sin(sip*Mathf.PI);
            for(int i=0;i<2;i++){
                int s=i==0?1:-1;
                var wrist=mid+Vector3.right*(.076f*s);
                CareHand(i,wrist,new Vector3(-.32f*s,-.12f,1),Vector3.up,w,1.87f);
            }
            carePout=sip;
            careBlink=sip*.68f;
        }
        void IdleCarePose(){
            float t=clock-careSince;
            float w=CarePoseWeight;
            float uneasy=1-Ease(relief);
            // Only this short accent changes at random. Keep the supporting
            // hand and breathing phase continuous through pauses and dialogue.
            float accent=Gate(t,.92f,5.74f,1.49f);
            float lean=(careVariant==1?-1:1)*accent*3.5f;
            float breath=Mathf.Sin(clock*1.53f);
            if(IsSpeaking){
                float answer=Gate(talkAge,.23f,.93f,.46f)*Ease(speak/.13f);
                CareTilt(w,2.8f*answer,-1.4f*answer);
            }
            switch(idleCare){
                case IdleCare.SeatHug:
                    HugOnSofa(w,lean);
                    if(Mood==0)careBlink=.27f*accent*w;
                    break;
                case IdleCare.SeatWrap:
                case IdleCare.Shawl:
                    CareTilt(w,4+accent*3+breath,lean,2);
                    GatherShawl(w,accent);
                    if(Mood==0&&Sick)careTired=.32f*w*uneasy;
                    break;
                case IdleCare.Chills:{
                    float tremor=careVariant==2?0:Gate(t-.82f,.29f,1.19f,.44f);
                    if(careVariant==0)tremor+=Gate(t-2.6f,.23f,1.09f,.31f);
                    float shiver=Mathf.Sin(28*t)*tremor*w*uneasy;
                    HoldClose(w,shiver,1-uneasy);
                    CareTilt(w,breath,lean);
                    careTired=(.38f+.23f*accent)*uneasy*w;
                    careBlink=.21f*accent*uneasy*w;
                    break;
                }
                case IdleCare.Pollen:{
                    float dab=Gate(t,.61f,3.16f,.81f);
                    float inhale=Gate(t,.72f,1.02f,.27f)*uneasy*w;
                    float sneeze=careVariant==0?Gate(t-.90f,.15f,.64f,.39f)*uneasy*w:0;
                    Bone("spine").localRotation*=Quaternion.Euler(13*sneeze-3*inhale,0,0);
                    CareTilt(w,3+16*sneeze-9*inhale,lean,2);
                    var cheek=CareFacePoint(.054f+.013f*lean,-.078f,.157f);
                    var restPoint=ChestPoint(new Vector3(.107f,-.095f,.205f));
                    CareHand(0,Vector3.Lerp(restPoint,cheek,dab*uneasy),new Vector3(-.64f,.8f,-.18f),
                        Vector3.right,w,.77f,.32f);
                    careBlink=Gate(t-.72f,.25f,.93f,.4f)*w*uneasy*(careVariant==0?1:.43f);
                    careBreath=.52f*inhale+sneeze;
                    careTired=(.21f+.2f*dab)*w*uneasy;
                    break;
                }
                case IdleCare.SeatCramps:
                case IdleCare.Cramps:{
                    float press=accent*(careVariant==2?.4f:1);
                    bool seated=idleCare==IdleCare.SeatCramps;
                    Bone("spine").localRotation*=Quaternion.Euler((2+(3+2*press)*uneasy)*w,0,0);
                    CareTilt(w,3+(3+2*press)*uneasy+breath,lean,3);
                    for(int i=0;i<2;i++){
                        int s=i==0?1:-1;
                        float rub=careVariant==1?Mathf.Sin(t*2.2f)*press*.009f:0;
                        float depth=.181f+.034f*Ease(shawlMix)+.022f*Fullness;
                        var wrist=new Vector3(s*(.076f-.006f*press)+rub,1.036f+.034f*s+.004f*breath,depth+.009f*s);
                        if(seated)wrist=ChestPoint(new Vector3(wrist.x,-.12f+.028f*s,.178f+.01f*s));
                        CareHand(i,wrist,new Vector3(-s,-.28f,-.02f),Vector3.up,w,.8f);
                    }
                    if(Mood==0)careTired=(.38f+.22f*press)*w*uneasy;
                    break;
                }
                case IdleCare.Heat:{
                    bool wipe=Hot>=120&&careVariant!=1;
                    float dab=wipe?Gate(t,.8f,3.08f,.83f):0;
                    float fan=Gate(t-(wipe?3.1f:0),.68f,3.66f,.69f)*uneasy;
                    float flutter=Mathf.Sin((careVariant==2?7:10)*t)*fan;
                    CareTilt(w,(9*dab-6*fan)*uneasy,-7*fan+lean,3*accent);
                    var restPoint=ChestPoint(new Vector3(.142f,-.076f,.216f));
                    var wrist=Vector3.Lerp(restPoint,new Vector3(.217f,1.323f+.018f*flutter,.199f+.042f*flutter),fan);
                    var fingers=new Vector3(-.38f,1,.58f*flutter);
                    var thumb=Vector3.right;
                    if(dab>0){
                        var forehead=CareFacePoint(.128f-.128f*Ease((t-.78f)/1.41f),.082f,.149f);
                        wrist=Vector3.Lerp(wrist,forehead,dab*uneasy);
                        fingers=Vector3.Lerp(fingers,new Vector3(-1,.06f,-.2f),dab*uneasy);
                        thumb=Vector3.Lerp(thumb,Vector3.up,dab*uneasy);
                    }
                    CareHand(0,wrist,fingers,thumb,w,0,.24f+.37f*dab);
                    careBlink=.56f*dab*w*uneasy;
                    careBreath=.37f*fan*w;
                    careFrown=Mathf.Clamp01((Hot-177)/3)*w*uneasy;
                    break;
                }
                case IdleCare.Settled:
                    CareTilt(w,3+breath,lean,2);
                    CareHand(0,ChestPoint(new Vector3(.094f,-.085f,.194f)),
                        new Vector3(-1,.47f,-.22f),Vector3.up,w,.68f);
                    break;
            }
        }
        // All touched channels are reset by Face and DailyExpression each frame.
        void CareExpression(){
            void Raise(int id,float value){
                if(id>=0&&value>0)skin.SetBlendShapeWeight(id,Mathf.Max(skin.GetBlendShapeWeight(id),value));
            }
            Raise(indices[5],100*careBlink);
            Raise(indices[8],26*carePout);
            if(!IsSpeaking)Raise(indices[10],52*careBreath);
            Raise(indices[7],33*careBrush);
            Raise(sadBrow,75*careTired);
            Raise(sadEyes,37*careTired*(1-careBlink));
            Raise(indices[2],25*careTired+17*careFrown);
            Raise(indices[4],82*careFrown);
            float soften=1-Mathf.Max(careFrown,Mathf.Max(careTired,carePout));
            if(soften<1){
                skin.SetBlendShapeWeight(indices[0],skin.GetBlendShapeWeight(indices[0])*soften);
                skin.SetBlendShapeWeight(browSmile,skin.GetBlendShapeWeight(browSmile)*soften);
            }
        }
    }
}
