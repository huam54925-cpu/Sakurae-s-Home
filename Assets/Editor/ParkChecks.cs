#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using System;
using PinkPark.Seasons;
using Object=UnityEngine.Object;

namespace PinkCompanion.EditorTools {
    public static partial class HouseChecks {
        const string ParkRunKey="Pink.Park.Observation";
        [InitializeOnLoadMethod] static void ResumePark(){
            if(SessionState.GetBool(ParkRunKey,false))EditorApplication.update+=ParkProof;
        }
        public static void VerifyPark(){
            Need(Application.isBatchMode,"batch required");
            EditorSceneManager.OpenScene("Assets/Scenes/PinkCompanionMain.unity");
            SessionState.SetBool(ParkRunKey,true);
            SessionState.SetString(ParkRunKey+"start",DateTime.UtcNow.Ticks.ToString());
            EditorApplication.update+=ParkProof;
            EditorApplication.isPlaying=true;
        }
        static void ParkProof(){
            try{
                Need(DateTime.UtcNow.Ticks-long.Parse(SessionState.GetString(ParkRunKey+"start","0"))<TimeSpan.FromMinutes(4).Ticks,"time");
                if(!EditorApplication.isPlaying||Time.frameCount<6)return;
                var ui=Object.FindAnyObjectByType<CompanionUI>();
                if(!ui||!ui.canvas)return;
                SessionState.SetBool(ParkRunKey,false);
                EditorApplication.update-=ParkProof;
                RunOuting(ui);
                Debug.Log("PARK PLAY PASS");
                EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(3);}
        }
        static void RunOuting(CompanionUI ui){
            var studio=ui.controller.studio;
            var cam=ui.controller.mainCamera;
            cam.pixelRect=new Rect(0,0,720,1280);cam.aspect=720f/1280;
            int count=0;
            string movie=Environment.GetEnvironmentVariable("PINK_PARK_MOVIE");
            bool record=movie=="1"||movie=="picnic";
            string segment=null;
            int frameNo=0;
            if(record)System.IO.Directory.CreateDirectory("Audit/SeasonViews/CareParkMotion");
            void Clip(string name){segment=movie=="picnic"&&name!="Picnic"?null:name;frameNo=0;}
            string probe=Environment.GetEnvironmentVariable("PINK_PARK_PROBE");
            string folder="Audit/Park_20261230/PicnicProbe";
            Mesh sampled=probe=="1"?new Mesh():null;
            int serial=0;
            if(sampled)System.IO.Directory.CreateDirectory(folder);
            void Step(int n){
                for(int j=0;j<n;j++){
                    ui.controller.Tick(1f/60);ui.Advance(1f/60);
                    count++;
                    var actor=ui.controller;
                    if((ui.Activity==DayTask.ParkRun||ui.Activity==DayTask.ParkDash)&&
                        actor.activityTime>1.9f&&actor.activityTime<4.8f){
                        // Check the final pose after the arm solver and joint speed limits.
                        Vector3 Local(string key)=>actor.transform.InverseTransformPoint(actor.Bone(key).position);
                        void CheckArm(string side,string other){
                            var shoulder=Local(side+"UpperArm");
                            var elbow=Local(side+"LowerArm");
                            var wrist=Local(side+"Hand");
                            float angle=Vector3.Angle(shoulder-elbow,wrist-elbow);
                            Need(angle>=80&&angle<=100,"running elbow "+side);
                            Need(Local(side+"MiddleProximal").y<shoulder.y-.09f,"running hand "+side);
                            float lead=Local(other+"Foot").z-Local(side+"Foot").z;
                            if(Mathf.Abs(lead)>.24f)
                                Need((elbow.z-shoulder.z+.04f)*lead>0,"opposite arm "+side);
                        }
                        CheckArm("right","left");CheckArm("left","right");
                    }
                    if(ui.Activity==DayTask.ParkPicnic){
                        var park=studio.ParkSite;
                        var cloth=park.Anchor("Picnic_Group");
                        Need(cloth.gameObject.activeSelf,"mat under sitter");
                        if(sampled&&segment=="Picnic"){
                            var body=ui.controller.dress;
                            body.BakeMesh(sampled);
                            var mx=cloth.worldToLocalMatrix*body.localToWorldMatrix;
                            using var f=new System.IO.BinaryWriter(System.IO.File.Create(folder+"/"+(serial++).ToString("D4")+".bin"));
                            void Emit(Vector3 p){f.Write(p.x);f.Write(p.y);f.Write(p.z);}
                            foreach(var v in sampled.vertices)Emit(mx.MultiplyPoint3x4(v));
                            foreach(var side in new[]{"left","right"})
                                foreach(var bone in new[]{"UpperArm","LowerArm","Hand","UpperLeg","LowerLeg","Foot"})Emit(cloth.InverseTransformPoint(ui.controller.Bone(side+bone).position));
                            Emit(cloth.InverseTransformPoint(park.Anchor("Picnic_SnackBox").Find("Picnic_Serving").position));
                        }
                        foreach(var key in new[]{"Picnic_BasketBody","Picnic_BasketLid","Picnic_SnackBox_Mesh","Picnic_Serving"}){
                            var item=key=="Picnic_Serving"?park.Anchor("Picnic_SnackBox").Find(key):park.Anchor(key);
                            if(!item.gameObject.activeInHierarchy)continue;
                            var bounds=item.GetComponent<MeshFilter>().sharedMesh.bounds;
                            for(int k=0;k<8;k++){
                                var dir=new Vector3((k&1)==0?-1:1,(k&2)==0?-1:1,(k&4)==0?-1:1);
                                var corner=item.TransformPoint(bounds.center+Vector3.Scale(dir,bounds.extents));
                                var p=cloth.InverseTransformPoint(corner);
                                Need(Mathf.Abs(p.x)<.75f&&Mathf.Abs(p.y)<.65f&&p.z>=.003f,"mat boundary "+key+" "+p.ToString("F3"));
                            }
                        }
                    }
                    if(record&&segment!=null&&frameNo++%3==0)
                        SaveGameView(ui,"ParkMotion/"+segment+((frameNo-1)/3).ToString("D3"));
                    Need(float.IsFinite(ui.controller.Bone("head").position.y),"actor");
                }
            }
            void Click(string name){
                var t=ui.canvas.transform.Find("Safe area/"+name);
                Need(t!=null,"missing "+name);
                var button=t.GetComponent<Button>();
                Need(button&&button.isActiveAndEnabled&&button.interactable,"button "+name);
                button.onClick.Invoke();
            }
            void View(string name,bool overlay=false){
                Debug.Log($"PARK VIEW {name} activity={ui.Activity} spot={ui.controller.transform.position:F3} season={ui.SeasonIndex} seconds={ui.PlaySeconds:F2}");
                if(overlay){
                    foreach(var text in ui.canvas.GetComponentsInChildren<Text>())text.SetAllDirty();
                }
                SaveGameView(ui,"Park"+name,overlay);
            }
            void Choose(int i,bool items=false){
                Click("Observe/选活动");
                if(items)Click("Activities/物品");
                Click("Activities/活动"+i);
            }
            void WaitJob(DayTask job,float at,int limit=2000){
                int i=0;
                while((ui.Activity!=job||ui.controller.activityTime<at)&&i++<limit)Step(1);
                Need(i<limit,$"waiting for {job} got {ui.Activity} room {studio.RoomId} pos {ui.controller.transform.position:F2} time {ui.PlaySeconds} day {ui.DaySeconds}");
            }
            void Enter(){
                ui.SetSeasonTimeForTest(0);ui.ResetHealthForTest();ui.ResetObservationTimeForTest();
                ui.EnterRoom(2);Step(4);ui.Tools(2);ui.Observe();Step(8);
                Click("Observe/选活动");Click("Activities/地点");View("Places",true);
                Click("Activities/樱风公园");Step(100);
                Need(studio.Park&&ui.Observing&&ui.controller==ui.yoga,"park entry");
                Click("Observe/选活动");
            }
            void Leave(){
                ui.StopObservation();Step(12);
                Need(!ui.Observing&&studio.Level&&!studio.Park&&ui.controller!=ui.yoga&&!ui.UsingUmbrella,"restore");
            }
            Enter();View("Warm",true);Step(20);View("Menu",true);
            var life=studio.ParkSite;
            var sky=life.transform.Find("Park sky");
            var gardens=life.transform.Find("Hills and flower borders");
            Need(sky&&gardens&&sky.GetComponent<Renderer>().sharedMaterial.shader.isSupported&&
                gardens.GetComponent<Renderer>().sharedMaterial.shader.isSupported,"seasonal sky");
            bool inspectSky=Environment.GetEnvironmentVariable("PINK_PARK_SKY")=="1";
            for(int i=0;i<=4;i++){
                if(i>0){
                    ui.SetSeasonTimeForTest(i*1200-.025);
                    Step(1);
                    Need(ui.SeasonIndex==i-1&&life.season==(ParkLife.Season)(i-1),"early change "+i);
                    Step(1);
                    Need(ui.SeasonIndex==i%4&&(int)life.season==i%4,"rollover "+i);
                }
                ui.SetSeasonTimeForTest(i*1200);
                Need(ui.SeasonIndex==i%4&&(int)life.season==i%4,"clock "+i);
                if(i<4){
                    View("Season"+i);
                    if(inspectSky){
                        void Look(string shot,float yaw,float pitch,float height){
                            studio.DayView(yaw,pitch,height,.16f);studio.EaseView(1.3f);
                            View(shot+i);
                        }
                        Look("Vista",-58,-3,4.3f);
                        Look("Garden",-26,-1,3.95f);
                        Look("Border",68,1,4.5f);
                        Look("South",174,2,4.2f);
                        Look("Wide",43,32,9f);
                        ui.SetSeasonTimeForTest(i*1200+63);
                        Step(32);
                        Look("Weather",-58,-3,4.3f);
                        ui.SetSeasonTimeForTest(i*1200+1175);
                        Step(32);
                        Look("Tween",-58,-3,4.3f);
                        ui.SetSeasonTimeForTest(i*1200+1175);
                        studio.DayView(-19,5.5f,4.2f,.16f);studio.EaseView(1.3f);
                    }
                }
                ui.SetSeasonTimeForTest(i*1200+1175);
                Need(Math.Abs(ui.SeasonBlend[i%4]-.5f)<.001f&&life.Anchor("Track_Ring_Peach").GetComponent<Renderer>().HasPropertyBlock(),"season transition");
            }
            void RunViews(string job,int frames){
                for(int k=0;k<frames;k++){
                    Step(2);
                    float yaw=ui.controller.transform.eulerAngles.y;
                    for(int i=0;i<2;i++){
                        studio.DayView(yaw+(i==0?5:88),10,3.17f,.07f);studio.EaseView(1.3f);
                        SaveGameView(ui,"Running/"+job+(i==0?"Front":"Side")+k.ToString("D2"));
                    }
                }
            }
            if(Environment.GetEnvironmentVariable("PINK_RUN_MOVIE")=="1"){
                System.IO.Directory.CreateDirectory("Audit/SeasonViews/CareRunning");
                ui.SetSeasonTimeForTest(0);Click("Activities/活动0");
                WaitJob(DayTask.ParkRun,2.11f);RunViews("Jog",60);
                ui.SetSeasonTimeForTest(0);Choose(1);
                WaitJob(DayTask.ParkDash,1.51f);RunViews("Dash",60);
                Leave();return;
            }
            if(inspectSky){
                Leave();
                Need(!sky.gameObject.activeInHierarchy&&!gardens.gameObject.activeInHierarchy,"park scenery cleanup");
                return;
            }
            ui.SetSeasonTimeForTest(0);
            Click("Activities/活动2");WaitJob(DayTask.ParkHop,.01f);Clip("Hop");Step(47);
            View("Hop");Step(38);View("HopLand",true);Step(64);View("HopPair");Step(230);Clip(null);
            ui.SetSeasonTimeForTest(0);Choose(0);
            WaitJob(DayTask.ParkRun,1.28f);Clip("Run");Step(69);View("Run",true);Step(197);Clip(null);
            ui.SetSeasonTimeForTest(0);Choose(1);
            WaitJob(DayTask.ParkDash,2.22f);View("Dash");
            ui.SetSeasonTimeForTest(0);Choose(3);
            WaitJob(DayTask.ParkJump,.53f);View("Jump");
            int wet=0;
            for(int t=1;t<149;t++){
                ui.SetSeasonTimeForTest(t);
                if(ui.RainAmount>.35f){wet=t;break;}
            }
            Need(wet>0,"wet weather candidate");
            Step(42);Clip("Rain");Step(51);Need(ui.UsingUmbrella,"open umbrella");
            View("Rain",true);
            WaitJob(DayTask.ParkShelter,.94f);
            Clip(null);Need(!ui.UsingUmbrella,"shelter");View("Shelter");
            for(int s=(int)ui.PlaySeconds+1;s<150&&life.weather==ParkLife.Weather.Rain;s++)ui.SetSeasonTimeForTest(s);
            Step(2);
            Need(life.weather==ParkLife.Weather.AfterRain,"puddle duration");
            Choose(4);WaitJob(DayTask.ParkPuddle,1.1f);
            View("Puddle");Leave();
            Enter();
            Click("Activities/物品");View("Props",true);Click("Activities/活动0");
            WaitJob(DayTask.ParkWater,.01f);Clip("Water");Step(50);View("Select");
            Step(102);View("Get");Need(life.Bottle==ParkLife.BottleState.Carried,"take");
            Step(111);Clip(null);ui.SetSeasonTimeForTest(0);WaitJob(DayTask.ParkWater,.01f);Clip("Sit");Step(224);View("Drink",true);Step(132);Clip(null);
            Step(135);WaitJob(DayTask.ParkWater,1.54f);Need(life.Bottle==ParkLife.BottleState.Recycled,"return");
            View("Return");
            ui.SetSeasonTimeForTest(0);Choose(2,true);WaitJob(DayTask.ParkSwing,3.32f);View("Swing");Clip("Swing");Step(201);Clip(null);
            ui.SetSeasonTimeForTest(0);Choose(1,true);WaitJob(DayTask.ParkBench,2.9f);View("Bench");
            ui.SetSeasonTimeForTest(0);Choose(4,true);WaitJob(DayTask.ParkPicnic,.01f);Clip("Picnic");
            var mat=life.Anchor("Picnic_Group");
            void MatFrame(string name,float at){
                WaitJob(DayTask.ParkPicnic,at);
                View(name);
                Vector3 Point(string bone)=>mat.InverseTransformPoint(ui.controller.Bone(bone).position);
                if(name=="Seated"||name=="Down"||name=="Taste"||name=="Picnic"){
                    var sample=new Mesh();
                    float heel=1,toe=1,seat=1,knee=1,over=0,low=1;
                    foreach(var sk in ui.controller.GetComponentsInChildren<SkinnedMeshRenderer>()){
                        sk.BakeMesh(sample);
                        var mx=mat.worldToLocalMatrix*sk.localToWorldMatrix;
                        var points=sample.vertices;
                        foreach(var index in sample.triangles){
                            var p=mx.MultiplyPoint3x4(points[index]);
                            over=Mathf.Max(over,Mathf.Max(Mathf.Abs(p.x)-.75f,Mathf.Abs(p.y)-.65f));
                            low=Mathf.Min(low,p.z);
                            if(p.y<.026f&&p.x>.26f)heel=Mathf.Min(heel,p.z);
                            if(p.y>=.026f&&p.x>.26f)toe=Mathf.Min(toe,p.z);
                            if(p.x>.115f&&p.x<.235f&&Mathf.Abs(p.y-.026f)<.045f)seat=Mathf.Min(seat,p.z);
                            if(p.x<-.04f)knee=Mathf.Min(knee,p.z);
                        }
                    }
                    Object.DestroyImmediate(sample);
                    Debug.Log($"MAT CHECK {name} base={low:F3} seat={seat:F3} knee={knee:F3} shoes={heel:F3} {toe:F3} outside={over:F3}");
                }
                if(name=="Picnic"||name=="Seated"||name=="Taste"||name=="Down"||name=="Rise"||name=="Lift"||name=="Lid"){
                    void Lens(string label,float yaw,float tilt){
                        studio.DayView(yaw,tilt,2.92f,-.235f);studio.EaseView(1.3f);
                        SaveGameView(ui,"Park"+name+label);
                    }
                    Lens("Front",100,14);Lens("Side",17,9);Lens("High",164,36);
                    studio.DayView(137,21,2.82f,-.225f,-.05f);studio.EaseView(1.3f);
                }
                Debug.Log($"PICNIC {name} hip={Point("hips"):F3} kneeR={Point("rightLowerLeg"):F3} kneeL={Point("leftLowerLeg"):F3} shoeR={Point("rightFoot"):F3} shoeL={Point("leftFoot"):F3} wrist={Point("rightHand"):F3} box={mat.InverseTransformPoint(life.Anchor("Picnic_SnackBox").position):F3}");
            }
            MatFrame("Down",.94f);MatFrame("Seated",2.20f);
            MatFrame("Lid",3.69f);MatFrame("Lift",5.15f);MatFrame("Picnic",6.38f);
            MatFrame("Taste",7.85f);MatFrame("Packed",13.26f);
            MatFrame("Rise",14.34f);Step(64);Clip(null);
            if(sampled)Object.DestroyImmediate(sampled);
            Need(!life.Anchor("Picnic_SnackBox").gameObject.activeSelf&&life.basket==0,"pack up");
            // A weather change while the box is out must not remove the mat
            // under the sitter or start the umbrella pose before she stands.
            ui.SetSeasonTimeForTest(0);Choose(4,true);WaitJob(DayTask.ParkPicnic,5.45f);
            Need(life.Anchor("Picnic_SnackBox").gameObject.activeInHierarchy,"tray out");
            ui.SetSeasonTimeForTest(wet);Step(12);
            Need(!ui.UsingUmbrella&&mat.gameObject.activeInHierarchy&&ui.Activity==DayTask.ParkPicnic,"pack before shelter");
            WaitJob(DayTask.ParkShelter,.18f);
            Need(!mat.gameObject.activeSelf&&!life.Anchor("Picnic_SnackBox").gameObject.activeSelf&&!ui.UsingUmbrella,"rain cleanup");
            Debug.Log("PARK PICNIC shelter pass");
            // Start a new visit: the combined activities span more than one daylight period.
            Leave();Enter();Click("Observe/选活动");
            ui.SetSeasonTimeForTest(0);Choose(3,true);WaitJob(DayTask.ParkLetter,2.8f);Step(156);
            WaitJob(DayTask.ParkLetter,2.44f);View("Post");
            ui.SetSeasonTimeForTest(0);Choose(5,true);WaitJob(DayTask.ParkTap,2.03f);View("Tap");
            Leave();
            Enter();Click("Activities/地点");Click("Activities/活动5");Step(75);
            Need(studio.Lake&&!studio.Park&&!ui.UsingUmbrella,"park to lake");
            Need(!sky.gameObject.activeInHierarchy&&!gardens.gameObject.activeInHierarchy,"hide park scenery");
            ui.SetSeasonTimeForTest(wet);Step(15);Need(ui.UsingUmbrella,"rain at lake");
            View("LakeRain");
            ui.StopObservation();ui.EnterRoom(0);Step(4);
            Need(!ui.UsingUmbrella,"indoor cleanup");
            ui.SetSeasonTimeForTest(0);ui.ResetObservationTimeForTest(115);ui.ResetHealthForTest();
            ui.EnterRoom(2);ui.Tools(2);ui.Observe();Step(4);
            Click("Observe/选活动");Click("Activities/地点");Click("Activities/樱风公园");Step(420);
            Need(ui.AwakeEvening&&!ui.Night&&studio.Park,"player-selected park retained after dusk");
            ui.StopObservation();Step(72);
            Debug.Log("PARK OBSERVATION frames="+count);
        }
    }
}
#endif