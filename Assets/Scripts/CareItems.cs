using UnityEngine;
using UnityEngine.Rendering;

namespace PinkCompanion {
    public partial class CompanionUI {
        Transform airUnit,vent,lampGlow,prop,careGrip,careTools;
        Renderer airLed;
        Light readingLight;
        float airOpen,airTime,lampLevel;
        readonly Transform[] dropsOfSweat=new Transform[3];
        MaterialPropertyBlock careTint;
        public float AirOpening=>airOpen;
        public bool LampOn=>care.lamp;
        public bool CarePropVisible=>PuttingOn?ShawlVisible:SofaHugging?SofaPillowVisible:prop&&prop.gameObject.activeInHierarchy;
        void TintPart(Renderer surface,string color){
            careTint??=new MaterialPropertyBlock();careTint.Clear();careTint.SetColor("_Color",C(color));surface.SetPropertyBlock(careTint);
        }
        void SetAir(int mode){
            care.air=mode;
            if(airLed)TintPart(airLed,mode==1?"75EAFB":mode==2?"FFAC53":"C1AFA4");
        }
        void SetLamp(bool on){care.lamp=on;}
        void ToggleLamp(){
            SetLamp(!LampOn);
            string msg=SeatAtDesk?(LampOn?"键盘看清了。这个暖光刚刚好。":"关了台灯，就剩屏幕的光啦。"):
                LampOn?"书页都亮了，再读两页吧。":"把灯按灭，留一点月光给枕头。";
            if(Observing)activityText.text=msg;else Show(msg,true);
        }
        void FurnishCare(){
            var study=Studio.bedroom.transform.Find("Study corner");
            // Use the existing angled task lamp next to the desktop clock.
            var source=HomeGroup(study,"Warm reading light",new Vector3(3.087f,.996f,1.405f));
            readingLight=source.gameObject.AddComponent<Light>();
            readingLight.type=LightType.Point;readingLight.range=.87f;readingLight.color=C("FFD995");
            readingLight.shadows=LightShadows.None;readingLight.enabled=false;
            lampGlow=HomePart(source,"Pearl",PrimitiveType.Sphere,Vector3.zero,Vector3.one*.066f,"FFE6A8");
            lampGlow.gameObject.SetActive(false);
            RegisterSpot(1,source.position,new Vector3(.19f,.225f,.187f),"开关台灯",ToggleLamp);
            var brush=PlaceItem("Toothbrush_01",bathGoods,new Vector3(.435f,1.158f,-1.704f),Quaternion.Euler(0,15,8));
            RegisterItem(4,brush,"刷牙",()=>CareJob(DayTask.Brush));
            var dryer=PlaceItem("HairDryer_01",bathGoods,new Vector3(-.455f,1.19f,-1.68f),Quaternion.Euler(0,-10,90));
            RegisterItem(4,dryer,"吹头发",()=>CareJob(DayTask.Dry));
            var towel=PlaceItem("BathTowel_01_Hanging",bathGoods,new Vector3(-2.021f,.88f,-.25f),Quaternion.Euler(0,90,0));
            RegisterItem(4,towel,"擦头发",()=>CareJob(DayTask.Wipe));
            airUnit=HomeGroup(study,"Petal climate",new Vector3(1.92f,2.19f,2.624f));
            PanelPiece(airUnit,"Back",Vector3.zero,new Vector3(.954f,.291f,.191f),"DFC0B0");
            PanelPiece(airUnit,"Porcelain",new Vector3(0,.038f,-.065f),new Vector3(.949f,.211f,.159f),"FFF4E3");
            for(int i=-1;i<=1;i+=2)
                HomePart(airUnit,"End cap",PrimitiveType.Sphere,new Vector3(i*.467f,.014f,-.036f),new Vector3(.071f,.263f,.214f),"F7E0D1");
            PanelPiece(airUnit,"Rail",new Vector3(0,-.052f,-.146f),new Vector3(.936f,.009f,.005f),"F2B9B1");
            PanelPiece(airUnit,"Outlet",new Vector3(0,-.105f,-.10f),new Vector3(.88f,.065f,.02f),"674A4F");
            for(int i=-6;i<=6;i++)
                PanelPiece(airUnit,"Fin",new Vector3(i*.066f,-.105f,-.115f),new Vector3(.006f,.061f,.028f),"AD9389");
            vent=HomeGroup(airUnit,"Vent hinge",new Vector3(0,-.07f,-.143f));
            PanelPiece(vent,"Air guide",new Vector3(0,-.036f,0),new Vector3(.904f,.074f,.017f),"FBE8DA");
            airLed=HomePart(airUnit,"Power",PrimitiveType.Sphere,new Vector3(-.391f,.004f,-.148f),new Vector3(.03f,.018f,.009f),"D2BCC0").GetComponent<Renderer>();
            for(int j=0;j<5;j++){
                float a=j*72*Mathf.Deg2Rad;
                HomePart(airUnit,"Petal",PrimitiveType.Sphere,new Vector3(.013f*Mathf.Cos(a),.046f+.013f*Mathf.Sin(a),-.147f),new Vector3(.017f,.017f,.005f),"E9999C");
            }
            SetAir(care.air);
            RegisterItem(1,airUnit,"空调开关",()=>CareJob(DayTask.Air));
            careTools=HomeGroup(transform,"Care props",Vector3.zero);
            for(int i=0;i<dropsOfSweat.Length;i++){
                var drop=HomePart(careTools,"Sweat",PrimitiveType.Sphere,Vector3.zero,Vector3.one,"A8E2FA");
                dropsOfSweat[i]=drop;drop.gameObject.SetActive(false);
            }
        }
        void TickCareProps(float dt){
            if(!airUnit)return;
            if(Application.isBatchMode)FollowShawl(dt);
            airOpen=Mathf.MoveTowards(airOpen,care.air>0?1:0,dt*1.18f);
            airTime+=dt;
            vent.localRotation=Quaternion.Euler(Mathf.SmoothStep(0,1,airOpen)*((care.air==2?49:78)+9*Mathf.Sin(airTime*1.6f)),0,0);
            float was=lampLevel;
            lampLevel=Mathf.MoveTowards(lampLevel,care.lamp?1:0,dt*4);
            if(was!=lampLevel){
                var p=readingLight.transform.position;
                Shader.SetGlobalVector("_PinkReadingLamp",new Vector4(p.x,p.y,p.z,lampLevel));
                readingLight.enabled=lampLevel>0;readingLight.intensity=lampLevel*1.9f;
                lampGlow.gameObject.SetActive(lampLevel>0);
                lampGlow.localScale=Vector3.one*(lampLevel*.071f);
            }
            for(int i=0;i<dropsOfSweat.Length;i++){
                var drop=dropsOfSweat[i];
                bool active=Heat>=105&&!Comforted&&!Swimming&&!controller.Resting&&!ActivityOverlay;
                if(active!=drop.gameObject.activeSelf)drop.gameObject.SetActive(active);
                if(!active)continue;
                float f=Mathf.Repeat(airTime*.58f+i*.36f,1);
                drop.position=controller.FaceOffset(new Vector3((i==1?-1:1)*(.079f+i*.006f),.091f-f*.098f,.092f-.015f*i));
                drop.localScale=new Vector3(.011f,.023f,.012f)*(Mathf.Sin(f*Mathf.PI)*Mathf.Clamp01((Heat-105)/15));
            }
        }
        void ClearCareProps(){
            Shader.SetGlobalVector("_PinkReadingLamp",Vector4.zero);
            if(careTools)Destroy(careTools.gameObject);
            if(shawl)Destroy(shawl);
        }
        void StartCareAction(){
            SetStage(Stage.Activity,JobName(task),task switch{
                DayTask.Drink=>Period?"今天正想喝温的……让我捧一会儿。":"先吹一吹，试一下温度。",
                DayTask.Air=>!airTarget?"风够啦，轻轻按一下。":Cold||SeasonIndex==3?"把卧室暖起来。":"遥控器找到了！我来开空调。",
                DayTask.Brush=>"先刷左边，右边也别落下。",DayTask.Dry=>"风小一点，慢慢吹到发尾。",
                DayTask.Sweat=>"回家啦。让我把额头上的汗擦一擦。",DayTask.Wipe=>"把发梢包进浴巾，轻轻按一按。",DayTask.Hug=>"等一下，让我把抱枕抱紧一点。",
                DayTask.Wrap=>"披着小毯子，连手指都暖和了。",DayTask.Tissue=>"阿嚏……谢谢你的手帕。",
                _=>"暖气开好啦。让我在这儿好好睡一天。"});
            if(task==DayTask.Recover){BeginRecovery();return;}
            if(SofaCareTask){BeginObservedSofaCare();return;}
            if(task==DayTask.Wrap){if(!shawlSkin)MakeShawl();FollowShawl(0);return;}
            if(task==DayTask.Drink){
                prop=HomeGroup(careTools,"Warm water",Vector3.zero);
                HomePart(prop,"Cup",PrimitiveType.Cylinder,Vector3.up*.055f,new Vector3(.093f,.055f,.093f),"E8AFB6");
                HomePart(prop,"Lip",PrimitiveType.Cylinder,Vector3.up*.110f,new Vector3(.095f,.004f,.095f),"FFF2DD");
                HomePart(prop,"Water",PrimitiveType.Cylinder,Vector3.up*.115f,new Vector3(.085f,.001f,.085f),"AED9DC");
                HomePart(prop,"Band",PrimitiveType.Cylinder,Vector3.up*.029f,new Vector3(.094f,.005f,.094f),"FFE0BD");
            }else{
                string key=task switch{
                    DayTask.Air=>"TVRemote_01",DayTask.Brush=>"Toothbrush_01",DayTask.Dry=>"HairDryer_01",
                    DayTask.Wipe=>"BathTowel_01_Folded",DayTask.Hug=>"Pillow_01",
                    _=>"HandTowel_01_Held"};
                prop=PlaceItem(key,careTools,Vector3.zero,Quaternion.identity);
                careGrip=prop.Find("Model/Grip");
                
            }
            PositionCareProp(0);
        }
        void PositionCareProp(float t){
            if(!prop)return;
            var actor=controller.transform;
            var hand=controller.Bone("rightHand");
            var local=actor.InverseTransformPoint(hand.position);
            var point=local;
            float lift=HomeMotion.Ramp(t,.15f,.45f)*HomeMotion.Ramp(6.5f-t,0,.6f);
            float sip=HomeMotion.Ramp(t,1.1f,1.07f)*HomeMotion.Ramp(4.1f-t,0,.81f);
            var rot=Quaternion.identity;
            float scale=1;
            bool grip=false;
            switch(task){
                case DayTask.Air:rot=Quaternion.Euler(-24,0,0);point+=new Vector3(-.025f,.01f,.057f);break;
                case DayTask.Drink:
                    point=(local+actor.InverseTransformPoint(controller.Bone("leftHand").position))*.5f+new Vector3(0,-.031f,-.016f);
                    rot=Quaternion.Euler(-23*sip,0,0);break;
                case DayTask.Dry:rot=Quaternion.Euler(12,-109,5+7*Mathf.Sin(3*t));grip=true;break;
                case DayTask.Brush:rot=Quaternion.Euler(-13,9,71);grip=true;break;
                case DayTask.Wipe:point+=new Vector3(-.07f,0,-.018f);scale=.64f;rot=Quaternion.Euler(-21,0,-60);break;
                case DayTask.Hug:point=new Vector3(0,1.006f,.229f);rot=Quaternion.Euler(-9,0,-7);break;
                default:point+=new Vector3(-.036f,.035f,-.012f);grip=true;break;
            }
            prop.localScale=Vector3.one*(Mathf.Max(.0001f,lift)*scale);
            prop.SetPositionAndRotation(actor.TransformPoint(point),actor.rotation*rot);
            if(grip&&careGrip)prop.position+=actor.TransformPoint(point)-careGrip.position;
        }
        bool TickCareAction(float prev,float t){
            if(SofaCareTask){
                controller.SofaCareTime=sofaWrapTime=t;
                FollowSofaPillow();
            }else PositionCareProp(t);
            if(task==DayTask.Air&&prev<1.42f&&t>=1.42f){
                SetAir(!airTarget?0:Cold||SeasonIndex==3?2:1);
                care.manualOff=airTarget?0:60;
                if(AirMode==1&&care.episode==CareEvent.Heat)FeelBetter();
                RecordActivity(task);SaveCare();
                Studio.ShowDetail("空调",new Bounds(airUnit.position,Vector3.one));
                activityText.text=AirMode==1?"听，风来了！刘海终于肯离开额头了。":AirMode==2?"是暖风呀。被窝也会暖起来的。":"合上了。这下能听见窗外的声音了。";
                controller.SetMood(1);
            }
            if(prev<3.6f&&t>=3.6f&&task!=DayTask.Air){
                if(task==DayTask.Wrap)wrapped=true;
                if(task==DayTask.Drink){care.water=care.season;care.cared|=2;if(Period)FeelBetter();}
                if(task==DayTask.Tissue){care.cared|=1;if(Allergic)FeelBetter();}
                RecordActivity(task);SaveCare();
                controller.SetMood(1);
                activityText.text=task switch{
                    DayTask.Drink=>Period?"喝到温水了！你还记得呀，我好开心。":Cold?"暖乎乎的，谢谢你慢慢等我喝完。":"温度刚刚好。杯子给你，也喝一口吧！",
                    DayTask.Tissue=>"呼，鼻尖舒服些了。手帕我洗好再还你。",DayTask.Brush=>"薄荷味的！笑起来是不是亮了一点？",
                    DayTask.Hug=>"软软的。好啦，肩膀也松下来了。",DayTask.Dry=>"头发干啦，摸起来蓬蓬的。",
                    DayTask.Sweat=>"好多啦，等汗消一消再冲个澡。",DayTask.Wrap=>"还留着晒过太阳的味道呢。",_=>"发梢不滴水啦，把浴巾晾起来吧。"};
            }
            if(SofaCareTask&&prev<7.2f&&t>=7.2f){
                controller.SetMood(0);
                activityText.text=task==DayTask.Hug?"靠着沙发，抱枕刚好搁在膝盖上。":"把毯子往肩头拢一拢，再坐一会儿吧。";
            }
            return t>=(SofaCareTask?sofaCareDuration:6.55f);
        }
        void EndCareAction(){
            if(sofaCareDuration>0)ClearSofaCare();
            if(prop){prop.gameObject.SetActive(false);Destroy(prop.gameObject);prop=careGrip=null;}
            if(Recovering&&Cold)InterruptRecovery();
        }
    }
}
