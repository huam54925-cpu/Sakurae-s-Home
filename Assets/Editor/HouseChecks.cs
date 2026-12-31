#if UNITY_EDITOR
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace PinkCompanion.EditorTools {
    // Batch tests. Optional lake stills are enabled only by PINK_SEASON_PREVIEW=1.
    [InitializeOnLoad]
    public static partial class HouseChecks {
        const string Key="Wardrobe.test";
        static HouseChecks(){
            if(SessionState.GetBool(Key,false))EditorApplication.update+=Play;
        }
        static void Need(bool valid,string why){if(!valid)throw new InvalidOperationException("House check: "+why);}
        public static void Verify(){
            Need(Application.isBatchMode,"batch required");
            PinkCompanionSetup.Create();
            Run();
        }
        public static void ActivitySmoke(){
            SessionState.SetBool(Key+".day",true);
            Run();
        }
        public static void Run(){
            Need(Application.isBatchMode,"batch required");
            EditorSceneManager.OpenScene("Assets/Scenes/PinkCompanionMain.unity");
            SessionState.SetBool(Key,true);
            SessionState.SetString(Key+".start",DateTime.UtcNow.Ticks.ToString());
            EditorApplication.update-=Play;
            EditorApplication.update+=Play;
            EditorApplication.isPlaying=true;
        }
        static void Play(){
            try{
                Need((DateTime.UtcNow.Ticks-long.Parse(SessionState.GetString(Key+".start","0")))<TimeSpan.FromMinutes(6).Ticks,"play timeout");
                if(!EditorApplication.isPlaying || Time.frameCount<5)return;
                var ui=Object.FindAnyObjectByType<CompanionUI>();
                if(!ui||!ui.canvas)return;
                EditorApplication.update-=Play;
                SessionState.SetBool(Key,false);
                bool smoke=SessionState.GetBool(Key+".day",false);
                Test(ui);
                if(checkingTV)return;
                Debug.Log(smoke?"DAYS OBSERVATION PASS":"WARDROBE TEST PASS");
                EditorApplication.Exit(0);
            }catch(Exception ex){
                Debug.LogException(ex);
                EditorApplication.update-=Play;SessionState.SetBool(Key,false);
                EditorApplication.Exit(3);
            }
        }
        static void Test(CompanionUI ui){
            var cam=ui.controller.mainCamera;
            cam.pixelRect=new Rect(0,0,720,1280);cam.aspect=720f/1280;
            int steps=0;
            void Step(int frames){
                for(int i=0;i<frames;i++){
                    ui.controller.Tick(1f/60);ui.Advance(1f/60);
                    steps++;
                    if(steps%29==0)Need(float.IsFinite(ui.controller.Bone("head").position.y)&&float.IsFinite(ui.controller.Bone("leftFoot").position.y),"pose");
                }
            }
            void Button(string name){
                var path=ui.canvas.transform.Find("Safe area/"+name);
                Need(path!=null,"button path "+name);
                var target=path.GetComponent<Button>();
                Need(target&&target.isActiveAndEnabled&&target.interactable,"button "+name);target.onClick.Invoke();
            }
            void NoCapture(string name){
                if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null||ui.Outfit!=0)return;
                if(name=="RestLie"||name=="RestSit"||name=="BathHome"||name=="KitchenHome"||name=="RosePomBody")
                    CheckRoom(cam,name);
            }
            void CheckRig(CharacterCompanionController a,int springs){
                Need(a.BoundBones==54&&a.Baked,"rig "+a.name);
                var rig=a.GetComponent<UniVRM10.Vrm10Instance>();
                Need(rig.Runtime.SpringBone!=null&&rig.SpringBone.Springs.Count==springs,"spring rig "+a.name);
                foreach(var r in a.GetComponentsInChildren<SkinnedMeshRenderer>()){
                    foreach(var m in r.sharedMaterials){
                        Need(m&&m.shader.name.EndsWith("lilToon")&&m.mainTexture&&m.mainTexture.width>=512&&m.mainTexture.width<=2048,"material "+r.name);
                        foreach(var id in m.GetTexturePropertyNames()){
                            var t=m.GetTexture(id);if(t)Need(t.width<=2048,"atlas "+m.name+id);
                        }
                    }
                }
                Debug.Log($"HOUSE actor={a.name} face={a.skin.sharedMesh.blendShapeCount} bones={a.BoundBones} springs={springs}");
            }
            WardrobePipeline.CheckBuild();
            if(Environment.GetEnvironmentVariable("PINK_BRANCH_ONLY")=="1"){
                CheckBranch(ui,Step,Button);return;
            }
            if(Environment.GetEnvironmentVariable("PINK_EVENING_ONLY")=="1"){
                CheckEvening(ui,Step,Button);return;
            }
            if(Environment.GetEnvironmentVariable("PINK_WORDS_ONLY")=="1"){
                CheckWords(ui,Step,Button);return;
            }
            if(Environment.GetEnvironmentVariable("PINK_CARE_ONLY")=="1"){
                CheckCare(ui,Step,Button);return;
            }
            if(SessionState.GetBool(Key+".day",false)){
                SessionState.SetBool(Key+".day",false);
                ui.EnterRoom(0);Step(18);
                CheckLife(ui,Step,Button);
                return;
            }
            Need(Object.FindObjectsByType<CharacterCompanionController>(FindObjectsInactive.Include).Length==CompanionUI.OutfitCount&&ui.Pages==16&&ui.Outfit==0,"initial state");
            SeasonalViews(ui,Step);
            var settings=cam.GetUniversalAdditionalCameraData();
            Need(settings.renderPostProcessing&&settings.antialiasing==AntialiasingMode.SubpixelMorphologicalAntiAliasing,"SMAA");
            var volume=Object.FindAnyObjectByType<Volume>();
            Need(volume&&volume.sharedProfile.TryGet<Bloom>(out var bloom)&&bloom.intensity.value>0,"Bloom");
            if(ui.music.HasLibrary){
                Need(ui.music.tracks.Length==28&&ui.music.tracks.Distinct().Count()==28&&
                ui.music.tracks.All(x=>x&&x.loadType==AudioClipLoadType.Streaming&&x.channels==2),"28 unique stereo streams");
                ui.EnterRoom(0);ui.Tools(4);Button("Topic index/音乐");Button("Music/跟随场景");
                Need(ui.music.Current==6&&ui.SongPage==1,"alternate music");
                Button("Music/Innocent");Need(ui.music.Current==7&&ui.music.Mode==7,"manual tune");
                Button("Music/下一页");Button("Music/下一页");Button("Music/下一页");
                Need(ui.SongPage==4&&ui.music.Current==7,"browsing preserves the stream");
                Button("Music/红猪");Need(ui.music.Current==27,"last song");
                Button("Music/下一页");Need(ui.SongPage==0,"playlist wraps");
                Button("Music/上一页");Need(ui.SongPage==4,"playlist reverse");
                Button("Music/静音");Need(ui.music.Muted,"mute");Button("Music/静音");
                ui.music.SetTravelMusic(4);Need(ui.music.Current==27,"manual song survives travel");
                ui.music.SetTravelMusic(-1);Button("Music/跟随场景");
                Need(ui.music.Current==0&&ui.music.Mode<0,"music restore");
                var heard=new HashSet<int>();
                for(int i=0;i<28;i++){heard.Add(ui.music.Current);Button("Music/下一曲");}
                Need(heard.Count==28&&ui.music.Current==0,"complete automatic playlist");
                foreach(int route in Enumerable.Range(0,6)){
                ui.music.SetTravelMusic(route);
                Need(ui.music.Current==new[]{12,16,19,14,23,25}[route],"trip music "+route);
                }
                ui.music.SetTravelMusic(-1);Button("Music/完成");
                Need(ui.music.Current==0&&ui.music.Mode<0,"room stream restored after trip");
            }
            else {
                ui.EnterRoom(0);ui.Tools(4);Button("Topic index/音乐");
                Need(ui.music.tracks.Length==0,"public edition has no recordings");
                Button("Music/完成");
            }
            Debug.Log("MUSIC PASS 28 streams, five pages, auto rotation, mute, manual, travel and return");
            var outfits=new[]{ui.rose,ui.yoga,ui.petal,ui.soft,ui.lakeSuit,ui.summer,ui.winter};
            for(int suit=0;suit<outfits.Length;suit++){
                // These are normal, healthy gesture baselines for each outfit.
                // Always sample the same part of spring across all seven runs.
                ui.SetSeasonTimeForTest(0);ui.ResetHealthForTest();
                ui.EnterRoom(0);Step(15);
                var a=ui.controller;
                Need(ui.Outfit==suit&&a.gameObject.activeSelf,"outfit "+suit);
                Need(outfits.Count(o=>o.gameObject.activeSelf)==1,"one active outfit");
                CheckRig(a,new[]{20,16,46,26,16,16,22}[suit]);
                Need(a.pom.extra.Length>0&&a.pom.hairHits.Any(b=>b==5),"surface probes");
                Need(a.skin.sharedMesh.GetBlendShapeIndex("Pom_R")>=0,"cheeks");
                if(suit==4){
                    Need(a.dress.sharedMaterials.Length==1&&a.dress.sharedMaterial.mainTexture.name=="Lake03_11"&&a.dress.sharedMaterial.GetFloat("_FabricKind")==3,"swim atlas");
                }else{
                    Need(a.dress.sharedMaterials[1].GetFloat("_FabricKind")==4&&a.dress.sharedMaterials[1].GetFloat("_Garment")==suit,"fabric");
                    Need(a.dress.sharedMaterials[1].mainTexture.name==a.name+(suit==1||suit==3||suit>=5?"_13":"_3"),"atlas "+a.name);
                    if(a==ui.yoga){
                        Need(a.dress.sharedMesh.subMeshCount==8&&a.dress.sharedMaterials.Select(m=>m.mainTexture.name)
                            .SequenceEqual(new[]{"Yoga_11","Yoga_13","Yoga_14","Yoga_15","Yoga_16","Yoga_17","Yoga_18","Yoga_19"}),"Yoga 03 clothing and shoes");
                        Need(a.hair.sharedMaterial.mainTexture.name=="Common02_18"&&
                             a.hair.sharedMaterial.GetTexture("_BumpMap").name=="Common02_20","Yoga 03 hair maps");
                    }
                    if(suit>=5){
                        Need(a.dress.sharedMaterials.Length==6&&a.dress.sharedMaterials[4].mainTexture.name=="Summer_16","seasonal material order");
                        Need(a.dress.sharedMesh.GetBlendShapeIndex("Rest_Hem")>=0,"seated seasonal hem");
                        Need(a.hair.sharedMaterial.mainTexture.name=="Common02_18","seasonal hair atlas");
                    }
                }
                Need(a.hair.sharedMaterial.GetFloat("_FabricKind")==5,"hair");
                var hair=a.hair;
                a.studio.SetHair(2);Step(3);
                var block=new MaterialPropertyBlock();hair.GetPropertyBlock(block);
                Need(block.GetColor("_Color").r>0,"dye");
                a.studio.SetHair(0);
                if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)GraphicsCheck(cam,a);
                PomChecks.Run(ui,Step,NoCapture,a.name);
                float standingAnkle=a.transform.InverseTransformPoint(a.Bone("rightFoot").position).y;
                RestChecks.Run(ui,Step,label=>{
                    NoCapture(label);
                    if(label!="RestSit")return;
                    float lo=0,hi=0,lift=float.PositiveInfinity;
                    Vector3 Local(string joint)=>a.transform.InverseTransformPoint(a.Bone(joint).position);
                    var knee=Local("rightLowerLeg");
                    // Sample a complete interval, including the quiet pause.
                    for(int i=0;i<42;i++){
                        Step(12);
                        Vector3 l=Local("leftFoot"),r=Local("rightFoot");
                        lo=Mathf.Min(lo,l.z-r.z);hi=Mathf.Max(hi,l.z-r.z);
                        lift=Mathf.Min(lift,Mathf.Min(l.y,r.y)-standingAnkle);
                        Need(Vector3.Distance(knee,Local("rightLowerLeg"))<.008f,"sofa knee drift "+a.name);
                    }
                    Need(lo<-.09f&&hi>.09f&&lift>.044f,"alternating sofa swing "+a.name);
                    Debug.Log($"SOFA SWING PASS {a.name} lowest ankle lift {lift:F3} m, separation {lo:F3} ... {hi:F3} m");
                },"");
                CheckDaily(ui,Step,Button,suit);
                NewRoomChecks.Run(ui,Step,NoCapture);
                ui.GoPage(6);
                Debug.Log("WARDROBE switch button "+ui.Answer(0));
                ui.Choose(3);Step(440);
                var was=ui.controller.transform.position;
                Need(ui.controller.AtWindow&&!ui.controller.Moving,"walk before switch");
                ui.Choose(0);Step(12);
                Need(ui.Outfit==(suit+1)%outfits.Length&&ui.controller.AtWindow&&Vector3.Distance(was,ui.controller.transform.position)<.005f,"preserve outfit position");
                Need(ui.controller.studio.guide.actor==ui.controller&&ui.controller.studio.hairMesh==ui.controller.hair,"switched owner");
                ui.Choose(3);Step(440);Need(!ui.controller.AtWindow&&!ui.controller.Moving,"return after switch");
            }
            PhysicalChecks.Run(ui,Step);
            CheckSeasonClothes(ui,Step,Button);
            CheckLife(ui,Step,Button);
            foreach(int room in new[]{0,1,4,5,2,3}){
                ui.EnterRoom(room);Step(20);
                DialogueChecks.Run(ui,n=>{},NoCapture);
            }
            Debug.Log($"WARDROBE music, {outfits.Length} outfits, pom, floor, furniture. Simulated {steps} frames");
        }

        static void CheckDaily(CompanionUI ui,Action<int> step,Action<string> click,int suit){
            var a=ui.controller;
            var studio=a.studio;
            int startRoom=new[]{2,3,0,4,1,3,1}[suit];
            ui.ResetObservationTimeForTest();
            ui.EnterRoom(startRoom);step(15);
            foreach(var pair in new[]{(CompanionAction.Heart,CompanionExpression.Laugh,"Fcl_EYE_Joy"),
                                      (CompanionAction.Clap,CompanionExpression.Wink,"Fcl_EYE_Close_R"),
                                      (CompanionAction.ShadeEyes,CompanionExpression.Curious,"Fcl_BRW_Surprised"),
                                      (CompanionAction.Yawn,CompanionExpression.Concern,"Fcl_BRW_Sorrow"),
                                      (CompanionAction.SideBend,CompanionExpression.Smile,"Fcl_MTH_Fun")}){
                var wrist=a.Bone("rightHand");var pos=wrist.position;
                a.React(pair.Item1,pair.Item2,1.3f);step(58);
                var weight=a.skin.GetBlendShapeWeight(a.skin.sharedMesh.GetBlendShapeIndex(pair.Item3));
                Need(weight>18,$"expression {pair.Item2} {weight}");
                Need((wrist.position-pos).magnitude>.1f,"gesture "+pair.Item1);
                step(163);
            }
            ui.Tools(2);click("Free camera/观察模式");
            Need(ui.Observing&&studio.Free&&studio.Observing,"camera observation");
            var phases=new HashSet<DayTask>();
            var seen=new HashSet<int>();
            bool stop=false;
            for(int i=0;i<410;i++){
                a=ui.controller;
                step(5);
                var p=a.transform.position;
                if(!ui.ChangingRoom)seen.Add(studio.RoomId);
                Need(float.IsFinite(p.x)&&(a.OnShowerTray||ui.Swimming||a.floor.CanWalk(p,p,out _)),"autonomous walk outside room "+studio.RoomId+" "+p);
                var task=ui.Activity;
                if(task==DayTask.None||task==DayTask.Roam||a.activityTime<1.32f)continue;
                if(phases.Add(task)){
                    var head=a.mainCamera.WorldToViewportPoint(a.Bone("head").position);
                    Debug.Log($"DAYS {a.name} observation {task} room={studio.RoomId} at={p:F3} head={head:F3}");
                    Need(head.x>.04f&&head.x<.96f&&head.y>.20f&&head.y<.972f&&head.z>0,"observation camera "+task+" "+head);
                    if(task==DayTask.Television){
                        var tv=a.mainCamera.WorldToViewportPoint(new Vector3(2.325f,1.355f,-2.06f));
                        Need(tv.x>.08f&&tv.x<.92f&&tv.y>.16f&&tv.y<.96f&&tv.z>0,"TV placement "+tv);
                    }
                    if(task==DayTask.Television)Need(ui.TVOn&&a.Sitting>.98f,"seated TV");
                    if(task==DayTask.Tea)Need(ui.MakingTea&&studio.Kitchen,"tea prop");
                    if(task==DayTask.Wash)Need(ui.WaterOn&&studio.Bath,"faucet");
                    if(task==DayTask.Mirror)Need(!ui.WaterOn&&studio.Bath,"mirror");
                    if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null)CheckRoom(a.mainCamera,"Observation "+task);
                }
                stop=true;break;
            }
            Need(stop,"activity timeout "+suit+" "+string.Join(",",phases));

            click("Observe/结束观察");step(112);
            Need(!ui.Observing&&!a.Moving&&!a.Resting&&!studio.Observing&&!studio.Free&&!ui.WaterOn&&!ui.MakingTea&&!ui.TVOn,"observation exit");
            ui.EnterRoom(0);step(18);
            a=ui.controller;
            ui.Tools(2);click("Free camera/观察模式");step(136);Need(a.Moving,"walk interruption setup");
            click("Observe/结束观察");step(20);
            Need(!a.Moving&&!ui.Observing&&a.floor.CanWalk(a.transform.position,a.transform.position,out _),"walk interruption");
            ui.EnterRoom(0);step(15);
            Debug.Log("DAYS motion, expression, observation and exit PASS "+a.name);
        }
        static void CheckRoom(Camera cam,string label){
            var rt=RenderTexture.GetTemporary(360,640,24,RenderTextureFormat.ARGB32);
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);
            var old=RenderTexture.active;
            var rect=cam.pixelRect;
            try{
                cam.pixelRect=new Rect(0,0,360,640);
                RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});
                RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
                int magenta=0,exposed=0;
                foreach(var p in tex.GetPixels32()){
                    if(p.r>236&&p.g<36&&p.b>236)magenta++;
                    int lum=(p.r+2*p.g+p.b)/4;
                    if(lum>15&&lum<248)exposed++;
                }
                Debug.Log($"WARDROBE GPU {label} valid brightness={exposed} magenta={magenta}");
                Need(magenta<5&&exposed>90000,"room graphics "+label);
            }
            finally{
                cam.pixelRect=rect;RenderTexture.active=old;
                RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);
            }
        }
        // Numeric render assertions only. Pixel buffers are immediately discarded.
        static void GraphicsCheck(Camera cam,CharacterCompanionController actor){
            ShaderUtil.allowAsyncCompilation=false;
            var target=RenderTexture.GetTemporary(360,640,24,RenderTextureFormat.ARGB32);
            var temp=new Texture2D(360,640,TextureFormat.RGBA32,false);
            var old=RenderTexture.active;
            var rect=cam.pixelRect;
            Color32[] Read(){
                if(RenderPipelineManager.currentPipeline==null){
                    var saved=cam.targetTexture;
                    cam.targetTexture=target;
                    cam.Render();
                    cam.targetTexture=saved;
                }
                RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
                Need(RenderPipelineManager.currentPipeline is UniversalRenderPipeline,"pipeline running after render");
                RenderTexture.active=target;
                temp.ReadPixels(new Rect(0,0,360,640),0,0,false);
                return temp.GetPixels32();
            }
            try{
                cam.pixelRect=new Rect(0,0,360,640);
                var layers=actor.GetComponentsInChildren<SkinnedMeshRenderer>();
                foreach(var r in layers)r.enabled=false;
                var bg=Read();
                foreach(var r in layers)r.enabled=true;
                var fg=Read();
                var props=new MaterialPropertyBlock();
                if(actor.name=="Soft"||actor.name=="Winter"){
                    int slot=actor.dress.sharedMaterials.Length-1;
                    var hose=actor.dress.sharedMaterials[slot];
                    Need(hose.mainTexture==actor.dress.sharedMaterials[0].mainTexture,"hosiery uses matching atlas");
                    Need(hose.GetFloat("_FabricKind")==6&&hose.GetFloat("_HosierySheen")>.2f,"stocking assignment");
                    Need(actor.dress.sharedMaterials.Take(slot).All(m=>m.GetFloat("_HosierySheen")==0),"isolated sheen");
                    props.SetFloat("_HosierySheen",0);
                    actor.dress.SetPropertyBlock(props,slot);
                    var matte=Read();actor.dress.SetPropertyBlock(null,slot);
                    int glints=0;
                    for(int j=0;j<fg.Length;j++)if(fg[j].b-matte[j].b+fg[j].g-matte[j].g>8)glints++;
                    Debug.Log($"DAYS {actor.name} stocking reflection changed pixels={glints}");
                    Need(glints>20,"dynamic stocking sheen");
                    if(actor.name=="Winter"){
                        float direction=actor.studio.Direction;
                        try{
                            actor.studio.SetLight(2,direction+81);
                            var turned=Read();
                            actor.dress.SetPropertyBlock(props,slot);
                            var turnedMatte=Read();
                            int moved=0;
                            for(int j=0;j<fg.Length;j++){
                                int a=fg[j].g-matte[j].g+fg[j].b-matte[j].b;
                                int b=turned[j].g-turnedMatte[j].g+turned[j].b-turnedMatte[j].b;
                                if(Mathf.Abs(a-b)>8)moved++;
                            }
                            Debug.Log($"DAYS Winter light rotation 81 degrees, changed sheen pixels={moved}");
                            Need(moved>20,"winter sheen follows the light");
                        }finally{actor.dress.SetPropertyBlock(null,slot);actor.studio.SetLight(2,direction);}
                    }
                }
                actor.dress.GetPropertyBlock(props);
                var at=actor.Bone("chest").position+actor.transform.forward*.11f;
                props.SetVector("_TouchPosRadius",new Vector4(at.x,at.y,at.z,6.2f));
                props.SetVector("_TouchNormal",actor.transform.forward);
                // 03 has one combined body material. Send the same kind as the contact sampler.
                var kind=actor.dress.sharedMaterials.Length==1?3:4;
                props.SetVector("_TouchState",new Vector4(1,0,kind,0));
                actor.dress.SetPropertyBlock(props);
                var pressed=Read();
                props.SetVector("_TouchState",Vector4.zero);
                actor.dress.SetPropertyBlock(props);
                int feedback=0;
                for(int i=0;i<fg.Length;i++)
                    if(Mathf.Abs(fg[i].r-pressed[i].r)+Mathf.Abs(fg[i].g-pressed[i].g)+Mathf.Abs(fg[i].b-pressed[i].b)>12)feedback++;
                Debug.Log($"WARDROBE GPU {actor.name} contact material={kind} pixels={feedback}");
                int changed=0,pink=0,dark=0,white=0;
                long lum=0;
                for(int i=0;i<fg.Length;i++){
                    var x=fg[i];var y=bg[i];
                    if(x.r>236&&x.g<36&&x.b>236)pink++;
                    if(Mathf.Abs(x.r-y.r)+Mathf.Abs(x.g-y.g)+Mathf.Abs(x.b-y.b)<26)continue;
                    changed++;
                    int level=(x.r+2*x.g+x.b)/4;
                    if(level<20)dark++;
                    if(level>248)white++;
                    lum+=level;
                }
                Debug.Log($"WARDROBE GPU {actor.name} changed={changed} magenta={pink} dark={dark} white={white} mean={lum/Math.Max(1,changed)}");
                foreach(var n in new[]{"Household Item","HomeScreen","Lake Sky","Lake Shore","Lake Ripples","Lake Drift","BathWater","DayScreen","Wardrobe lilToon","Glints lilToon","Sunroom360","Bedroom","Apartment","Pom","WalkGuide","Contact"}){
                    var shader=Shader.Find("Pink/"+n);
                    Need(shader,"missing shader "+n);
                    var msgs=ShaderUtil.GetShaderMessages(shader);
                    foreach(var msg in msgs)if(msg.severity.ToString()=="Error")throw new Exception(n+" "+msg.file+":"+msg.line+" "+msg.message);
                    Need(shader.isSupported,n+" unsupported");
                }
                Need(feedback>20,"outfit contact render");
                Need(changed>2400&&pink<5&&dark<changed*.35&&white<changed*.8,"URP output");
            }
            finally{
                cam.pixelRect=rect;
                RenderTexture.active=old;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(temp);
            }
        }
    }
}
#endif
