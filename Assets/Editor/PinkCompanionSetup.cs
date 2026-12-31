#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace PinkCompanion.EditorTools {
    public static partial class PinkCompanionSetup {
        const string Scene="Assets/Scenes/PinkCompanionMain.unity";
        const string Person="Assets/Models/VRoidRebuild2/YingHui_VRoid_refined_20261226.vrm";
        const string Home="Assets/Room/Sunroom360.fbx";
        const string Preset="Assets/Data/DefaultDialoguePreset.asset";
        static T Asset<T>(string path) where T:Object {
            var obj=AssetDatabase.LoadAssetAtPath<T>(path);
            if(!obj)throw new Exception("Missing asset "+path);
            return obj;
        }
        static Color ColorOf(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
        static Material MaterialFor(string id,string shader,string color,string tex=null,float gloss=.03f,string rough=null){
            var path="Assets/Materials/"+id+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            var source=Shader.Find("Pink/"+shader);
            if(!source)throw new Exception("Shader "+shader+" missing");
            if(!m){m=new Material(source);AssetDatabase.CreateAsset(m,path);}
            m.shader=source;
            if(m.HasProperty("_Color"))m.color=ColorOf(color);
            if(m.HasProperty("_Face"))m.SetFloat("_Face",id=="Portrait"?1:0);
            if(m.HasProperty("_Skin"))m.SetFloat("_Skin",id=="Skin"||id=="Portrait"?1f:id=="Head"? .27f:0f);
            if(m.HasProperty("_Outfit"))m.SetFloat("_Outfit",id=="Pink"?1:0);
            if(m.HasProperty("_Gloss"))m.SetFloat("_Gloss",gloss);
            if(tex!=null)m.mainTexture=Asset<Texture2D>(tex+".png");
            if(rough!=null)m.SetTexture("_Rough",Asset<Texture2D>("Assets/Textures/"+rough+".png"));
            EditorUtility.SetDirty(m);return m;
        }
        static void ConfigureModels(){
            foreach(string path in new[]{Person,Yoga,Petal,Soft,LakeSuit,Summer,Winter}){
                var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if(!source||!source.GetComponent<UniVRM10.Vrm10Instance>())
                    AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
            }
        }
        static GameObject CreateCharacter(string path,string key){
            // Keep all VRoid material slots, masked cutouts, eye highlights and
            // the exported spring/collider graph. No third-party animation clip is needed.
            var obj=Object.Instantiate(Asset<GameObject>(path));
            obj.name=key;MobileMaterials(obj,key);
            obj.transform.position=CharacterCompanionController.StartSpot;
            var avatar=obj.GetComponent<Animator>();
            Assert(avatar&&avatar.avatar&&avatar.avatar.isHuman&&avatar.avatar.isValid,"VRoid Humanoid required");
            var rig=obj.GetComponent<UniVRM10.Vrm10Instance>();
            Assert(rig&&rig.Vrm,"VRM 1.0 instance missing");
            rig.UpdateType=UniVRM10.Vrm10Instance.UpdateTypes.None;
            avatar.applyRootMotion=false;
            foreach(var r in obj.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                r.enabled=true;r.quality=SkinQuality.Bone4;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows=false;r.skinnedMotionVectors=false;
                Debug.Log($"CHECK {r.name}, {r.sharedMesh.vertexCount} vertices, {r.sharedMesh.blendShapeCount} expressions, {r.sharedMaterials.Length} materials");
            }
            return obj;
        }
        static Transform Shade(string name,string color,Vector3 scale){
            var q=GameObject.CreatePrimitive(PrimitiveType.Quad);q.name=name;
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.GetComponent<MeshRenderer>().sharedMaterial=MaterialFor(name,"Contact",color);
            q.transform.rotation=Quaternion.Euler(90,0,0);q.transform.localScale=scale;
            return q.transform;
        }
        static void Settings(){
            PlayerSettings.productName="小粉的家";PlayerSettings.companyName="PinkCompanion";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.pinkcompanion.sunroom");
            PlayerSettings.bundleVersion="1.5.0";PlayerSettings.Android.bundleVersionCode=18;
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.Android.splitApplicationBinary=false;
            PlayerSettings.runInBackground=false;
            PlayerSettings.colorSpace=ColorSpace.Gamma;
            QualitySettings.antiAliasing=4;QualitySettings.vSyncCount=0;
        }
        [MenuItem("Tools/PinkCompanion/Create Home Scene")]
        public static void Create(){
            Settings();WardrobePipeline.Activate();ConfigureModels();TravelImport.Prepare();
            var tracks=MusicImport.Load();
            var s=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var room=(GameObject)PrefabUtility.InstantiatePrefab(Asset<GameObject>(Home));
            room.name="Sunroom";
            var proj=MaterialFor("AllAround","Sunroom360","FFFFFF","Assets/Room/Daylight");
            foreach(var r in room.GetComponentsInChildren<MeshRenderer>()){r.sharedMaterial=proj;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
            var obj=CreateCharacter(Person,"Rose");
            var layers=obj.GetComponentsInChildren<SkinnedMeshRenderer>();
            var skin=layers.Single(r=>r.sharedMesh.GetBlendShapeIndex("Fcl_EYE_Close")>=0);
            var dress=layers.Single(r=>r.sharedMesh.name.StartsWith("Body",StringComparison.OrdinalIgnoreCase));
            var cam=new GameObject("Main Camera",typeof(Camera)).GetComponent<Camera>();
            cam.tag="MainCamera";cam.transform.position=new Vector3(0,1.36f,4.4f);
            cam.transform.LookAt(new Vector3(0,.57f,0));
            cam.fieldOfView=2*Mathf.Atan(.36f)*Mathf.Rad2Deg;cam.nearClipPlane=.05f;cam.farClipPlane=22;
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=ColorOf("FBE2C4");
            WardrobePipeline.SetCamera(cam);cam.cullingMask=~(1<<5);
            var ctrl=obj.AddComponent<CharacterCompanionController>();ctrl.mainCamera=cam;ctrl.skin=skin;
            var studio=cam.gameObject.AddComponent<CompanionStudio>();studio.lens=cam;
            studio.sunroom=room;studio.bedroom=BedroomImport.Create();
            LevelImport.Import(studio);
            studio.lake=LakeImport.Build();
            studio.hairMesh=layers.Single(r=>r.sharedMesh.name.StartsWith("Hair",StringComparison.OrdinalIgnoreCase));
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.292f,.283f,.295f);
            RenderSettings.skybox=null;
            studio.key=new GameObject("Window light",typeof(Light)).GetComponent<Light>();
            studio.key.type=LightType.Directional;studio.key.shadows=LightShadows.Soft;studio.key.shadowStrength=.42f;studio.key.shadowBias=.24f;studio.key.shadowNormalBias=.24f;
            studio.Load();ctrl.studio=studio;ctrl.dress=dress;
            ctrl.floor=studio.gameObject.AddComponent<RoomFloor>();
            RoomFloorBake.Build(ctrl.floor,studio);
            studio.guide=WalkGuide.Create(studio,ctrl,MaterialFor("WalkGuide","WalkGuide","FFFFFF"));
            ctrl.hair=studio.hairMesh;
            FinishMember(ctrl,"Rose");
            var preset=AssetDatabase.LoadAssetAtPath<DialogueData>(Preset);
            if(!preset){preset=ScriptableObject.CreateInstance<DialogueData>();AssetDatabase.CreateAsset(preset,Preset);}
            DialogueLibrary.Sync(preset);
            var ui=new GameObject("Conversation",typeof(CompanionUI)).GetComponent<CompanionUI>();
            cam.gameObject.AddComponent<AudioListener>();
            ui.music=cam.gameObject.AddComponent<CompanionMusic>();ui.music.tracks=tracks;
            ui.font=Asset<Font>("Assets/Fonts/NotoSansSC.ttf");ui.controller=ctrl;ui.data=preset;
            ui.rose=ctrl;
            ui.programme=MaterialFor("TVProgramme","DayScreen","FFFFFF");
            ui.programme.SetFloat("_Programme",1);
            EditorUtility.SetDirty(ui.programme);
            ui.bathWater=MaterialFor("BathWater","BathWater","FFFFFF");
            ui.quiltMaterial=MaterialFor("Quilt","Quilt","FFFFFF");
            ui.ceramic=MaterialFor("TeaCup","DayScreen","FFFFFF");
            ui.homeDisplay=MaterialFor("HomeScreen","HomeScreen","FFFFFF");
            DailyAssets.Build(ui);
            ui.lakeSuit=AddMember(studio,ctrl.floor,LakeSuit,"Lake03",false);
            ui.yoga=AddMember(studio,ctrl.floor,Yoga,"Yoga",false);
            ui.soft=AddMember(studio,ctrl.floor,Soft,"Soft",false);
            ui.petal=AddMember(studio,ctrl.floor,Petal,"Petal",false);
            ui.summer=AddMember(studio,ctrl.floor,Summer,"Summer",false);
            ui.winter=AddMember(studio,ctrl.floor,Winter,"Winter",false);

            new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
            EditorSceneManager.SaveScene(s,Scene);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
            AssetDatabase.SaveAssets();
            Debug.Log("COMPANION Scene ready; Android available="+BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android));
        }
        static void Assert(bool ok,string why){if(!ok)throw new Exception("QA "+why);}
        public static void Preview(){
            EditorSceneManager.OpenScene(Scene);
            var ctrl=Object.FindAnyObjectByType<CharacterCompanionController>();
            var ui=Object.FindAnyObjectByType<CompanionUI>();
            ui.Init();
            var cam=ctrl.mainCamera;
            var rt=RenderTexture.GetTemporary(720,1280,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            cam.targetTexture=rt;cam.aspect=720f/1280;
            var hud=new GameObject("QA camera").AddComponent<Camera>();hud.targetTexture=rt;hud.orthographic=true;
            hud.transform.position=new Vector3(0,0,-100);hud.cullingMask=1<<5;
            hud.clearFlags=CameraClearFlags.Depth;hud.allowHDR=false;
            ui.canvas.GetComponent<CanvasScaler>().enabled=false;ui.canvas.scaleFactor=1;
            ui.canvas.renderMode=RenderMode.ScreenSpaceCamera;ui.canvas.worldCamera=hud;ui.canvas.planeDistance=10;
            void Step(int frames){
                for(int i=0;i<frames;i++){ctrl.Tick(1/60f);ui.Advance(1/60f);}
            }
            // The Editor renders multiple poses on the same frame. Snapshot the current deformation.
            var layers=ctrl.GetComponentsInChildren<SkinnedMeshRenderer>();
            var samples=layers.Select(r=>{
                var shot=new GameObject("Pose sample",typeof(MeshFilter),typeof(MeshRenderer));
                shot.transform.SetParent(r.transform,false);
                var mesh=new Mesh();shot.GetComponent<MeshFilter>().sharedMesh=mesh;
                shot.GetComponent<MeshRenderer>().sharedMaterials=r.sharedMaterials;
                r.enabled=false;
                return (r,shot,mesh);
            }).ToArray();
            ctrl.pom.RenderOn(samples.Single(a=>a.r==ctrl.skin).shot.GetComponent<MeshRenderer>(),
                samples.Single(a=>a.r==ctrl.dress).shot.GetComponent<MeshRenderer>());
            void Save(string name){
                ui.RevealLine();
                foreach(var a in samples){
                    a.r.BakeMesh(a.mesh);a.mesh.RecalculateBounds();
                    if(a.r==ctrl.studio.hairMesh)ctrl.studio.ApplyHair(a.shot.GetComponent<MeshRenderer>());
                }
                foreach(var item in ui.canvas.GetComponentsInChildren<PetalGraphic>()){
                    item.SetAllDirty();
                    item.Rebuild(CanvasUpdate.PreRender);
                }
                
                ctrl.Frame(cam.aspect);Canvas.ForceUpdateCanvases();cam.Render();hud.Render();
                RenderTexture.active=rt;
                var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
                tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
                File.WriteAllBytes("Audit/"+name+".png",tex.EncodeToPNG());
                Object.DestroyImmediate(tex);RenderTexture.active=null;
                Debug.Log("CHECK "+name+" pos="+ctrl.transform.position+" wrist="+ctrl.Bone("手首.R").position+" eyes="+cam.WorldToViewportPoint(ctrl.Bone("目.R").position)+" mouth="+ctrl.IsSpeaking);
            }
            // Guard against accidentally retaining a generated body mesh or an override.
            var source=Asset<GameObject>(Person).GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach(var r in layers){
                var original=source.Single(z=>z.name==r.name);
                bool faceMatch=r==ctrl.skin && r.sharedMesh.vertices.SequenceEqual(original.sharedMesh.vertices)
                    && Enumerable.Range(0,57).All(i=>r.sharedMesh.GetBlendShapeName(i)==original.sharedMesh.GetBlendShapeName(i));
                bool hemMatch=r==ctrl.dress&&r.sharedMesh.vertices.SequenceEqual(original.sharedMesh.vertices)&&r.sharedMesh.GetBlendShapeIndex("Rest_Hem")>=0;
                Assert((faceMatch||hemMatch||r.sharedMesh==original.sharedMesh) && r.sharedMaterials.SequenceEqual(original.sharedMaterials),
                       "VRoid asset and material slots "+r.name);
            }
            Debug.Log("CHECK Refined rest geometry and 6 original material slots");
            Debug.Log($"CHECK VRoid bones={ctrl.BoundBones} face={ctrl.skin.sharedMesh.blendShapeCount}");
            Assert(ctrl.Baked&&ctrl.skin.sharedMesh.blendShapeCount==59&&ctrl.BoundBones==54,"rig or gait");
            Assert(layers.Length==3 && layers.Sum(r=>r.sharedMaterials.Length)==6,"missing mesh or weave");
            Assert(layers.SelectMany(r=>r.sharedMaterials).All(m=>m&&m.shader.name.Contains("MToon")&&m.mainTexture),"missing paint");
            Assert(ctrl.dress.sharedMesh.uv.Length==ctrl.dress.sharedMesh.vertexCount,"seam UV");
            var studio=ctrl.studio;
            void CheckWalk(string id){
                int good=0, bad=0;
                for(int f=0;f<288;f++){
                    Step(1);
                    Vector3 axis=ctrl.transform.forward;
                    float foot=Vector3.Dot(ctrl.Bone("足首.R").position-ctrl.Bone("足首.L").position,axis);
                    float hand=Vector3.Dot(ctrl.Bone("手首.R").position-ctrl.Bone("手首.L").position,axis);
                    if(Mathf.Abs(foot)>.045f){
                        if(foot*hand<0)good++;else bad++;
                    }
                    if(f==72||f==102){
                        studio.SetFree(true);
                        float heading=ctrl.transform.eulerAngles.y;
                        studio.Move(new Vector2((90-heading)/240f,.05f),false);
                        Save(id+(f==72?"Right":"Left"));studio.SetFree(false);
                        Debug.Log($"CHECK {id} frame {f} right-left along forward foot {foot:F3} hand {hand:F3}");
                    }
                    if(f==130){Assert(ctrl.Moving,"movement");Save(id);}
                }
                Debug.Log($"CHECK {id}: {good} opposite / {bad} same");
                Assert(good>100 && bad==0,"arm and leg phase");
            }
            foreach(var root in ui.data.options.Where(x=>!string.IsNullOrEmpty(x.opens))){
                Assert(ui.data.options.Count(x=>x.group==root.opens && x.room==root.room)==3,"branch "+root.opens);
            }
            Debug.Log($"CHECK dialogue {ui.data.options.Count} entries, {ui.data.options.Count(x=>!string.IsNullOrEmpty(x.opens))} branches");
            Assert(cam.GetComponent<AudioListener>()&&(ui.music.tracks.Length==0 || ui.music.HasLibrary)&&ui.music.Current==0,"music binding");
            Step(20);Save("Home");Debug.Log("CHECK initial brightness "+studio.Brightness);
            Assert(Mathf.Abs(ctrl.Bone("手首.L").position.y-ctrl.Bone("手首.R").position.y)<.032f,"arm asymmetry");
            RestChecks.Run(ui,Step,Save,"");
            PomChecks.Run(ui,Step,Save,"");
            ui.Choose(0);Step(68);Save("Tulip");ui.Choose(1);Step(180);ui.NextPage();ui.Choose(0);Step(63);Save("Greeting");
            Assert(ctrl.IsSpeaking&&ctrl.Bone("手首.R").position.y>1.31f,"arm lift");
            Step(110);ui.Toggle();Step(61);Save("Portrait");
            ui.Choose(3);CheckWalk("Walking");Step(45);Save("Window");Assert(ctrl.AtWindow&&!ctrl.Moving,"window");
            ui.NextPage();ui.Choose(0);Step(47);Save("Flowers");
            ui.Choose(3);CheckWalk("Return");Step(32);Assert(!ctrl.AtWindow&&!ctrl.Moving,"return");
            ui.NextPage();ui.Choose(0);Step(50);Save("Expression");
            Assert(ctrl.skin.GetBlendShapeWeight(ctrl.skin.sharedMesh.GetBlendShapeIndex("Fcl_ALL_Angry"))>50,"expression");
            ui.Tools(5);Step(8);Save("Music");
            ui.music.Select(1);ui.music.SetVolume(.28f);ui.music.ToggleMute();ui.Refresh();
            Assert(ui.music.Muted&&ui.music.Current==1,"music controls");Save("MusicMuted");
            ui.music.ToggleMute();ui.music.Select(-1);ui.music.SetVolume(.36f);ui.Tools(5);
            ui.Tools(1);Step(100);Save("Light");
            studio.SetHair(1);studio.SetLight(1,-.82f);studio.SetLight(2,46);Step(5);Save("Rose");
            studio.SetHair(0);studio.ResetLight();
            ui.Tools(2);Step(5);Save("Orbit");
            studio.Move(new Vector2(-.23f,-.04f),false);Step(2);Save("Side");
            studio.Move(new Vector2(-.52f,.04f),false);Step(2);Save("Back");
            studio.ResetCamera();studio.Dolly(.38f);studio.Move(new Vector2(0,-.82f),true);Step(2);Save("Focus");
            ui.Tools(2);Step(5);
            ui.SwitchRoom();Step(12);Save("Bedroom");
            Assert(Mathf.Abs(studio.Brightness-1)<.01f,"initial light");
            Assert(studio.Bedroom && ui.Pages==16,"bedroom pages");
            ui.GoPage(14);
            ui.Choose(0);Step(60);Save("Peace");
            Assert(ctrl.Bone("rightHand").position.y>1.32f&&ctrl.skin.GetBlendShapeWeight(ctrl.skin.sharedMesh.GetBlendShapeIndex("Fcl_EYE_Close_R"))>90,"peace and wink");
            ui.Choose(1);Step(93);Save("Stretch");
            Assert(ctrl.Bone("rightHand").position.y>1.57f&&ctrl.Bone("leftHand").position.y>1.57f,"stretch arms");
            ui.Choose(2);Step(48);Save("Cheer");
            Assert(ctrl.Bone("rightHand").position.y>1.22f&&ctrl.Bone("leftHand").position.y>1.22f,"cheer");
            Step(159);Save("Rest");ui.GoPage(0);
            Debug.Log($"CHECK VRoid {ctrl.BoundBones} humanoid bindings, expressions and three gestures passed");
            ui.Choose(0);Step(72);Save("Bear");
            ui.Choose(0);Step(65);Save("Clasp");
            ui.Toggle();Step(135);Save("BedroomClose");
            ui.Choose(2);Step(64);Save("Hair");
            ui.Choose(2);Step(65);Save("Lavender");
            Assert(studio.Hair==3,"hair branch");studio.SetHair(0);
            ui.Choose(1);Step(55);ui.Choose(0);Step(65);Save("Night");
            Assert(studio.Brightness<.8f,"light branch");studio.ResetLight();ui.Toggle();
            ui.Choose(3);CheckWalk("BedroomWalk");Step(55);Save("BedroomRug");
            ui.Choose(3);CheckWalk("BedroomReturn");Step(42);ui.Tools(2);studio.Move(new Vector2(.37f,.02f),false);Step(4);Save("BedroomSide");
            ui.Tools(2);
            for(int i=0;i<ui.Pages;i++){ui.NextPage();ui.Choose(1);Step(100);}
            Assert(!studio.Free,"camera reset");
            ui.Tools(1);
            var bars=ui.canvas.GetComponentsInChildren<Slider>();
            Assert(bars.Length==4,"sliders");
            bars[0].value=1.25f;bars[1].value=.30f;bars[2].value=60;bars[3].value=55;
            Assert(Mathf.Abs(studio.Brightness-1.25f)<.01f && Mathf.Abs(studio.Warmth-.30f)<.01f && studio.Direction==60 && studio.Elevation==55,"slider callbacks");
            ui.Tools(1);studio.ResetLight();
            var surface=ui.canvas.GetComponentInChildren<CompanionTouch>();
            var system=Object.FindAnyObjectByType<EventSystem>();
            ui.Tools(2);Step(1);
            var before=cam.transform.position;
            var finger=new PointerEventData(system){pointerId=0,position=new Vector2(140,500)};
            surface.OnPointerDown(finger);finger.delta=new Vector2(90,10);finger.position+=finger.delta;surface.OnDrag(finger);
            Step(1);Assert(Vector3.Distance(before,cam.transform.position)>.05f,"one finger orbit");
            var other=new PointerEventData(system){pointerId=1,position=new Vector2(390,500)};
            surface.OnPointerDown(other);other.delta=new Vector2(110,35);other.position+=other.delta;
            float beforeZoom=cam.projectionMatrix.m11;
            surface.OnDrag(other);Step(1);surface.OnPointerUp(other);surface.OnPointerUp(finger);
            Assert(Mathf.Abs(beforeZoom-cam.projectionMatrix.m11)>.01f,"two finger gesture");
            ui.Tools(2);Debug.Log("CHECK lighting and camera controls passed");
            void VerifyWalkTools(){
                var id=studio.Bedroom?"Bedroom":"Sun";
                Assert(ui.Pages==16,"topic pages "+id);
                ui.Tools(4);Step(5);Save(id+"Topics");
                ui.GoPage(8);ui.Choose(0);Step(55);
                Assert(ui.PendingChoices==3,id+" new topic");
                ui.Choose(studio.Bedroom?0:1);Step(58);Save(id+"Choice");
                Assert(ui.PendingChoices==3,id+" follow-up");
                ui.PreviousPage();Assert(ui.PendingChoices==3,id+" first branch");
                ui.PreviousPage();Assert(ui.PendingChoices==0 && ui.Page==8,id+" topic history");ui.GoPage(0);
                var home=ctrl.transform.position;
                var point=new Vector3(.90f,0,.1f);
                point.y=ctrl.floor.Height(point);
                var obstacle=studio.Bedroom?new Vector3(1.3f,0,-1.8f):new Vector3(1.12f,0,-1.55f);
                var outside=new Vector3(-7,0,1);
                Assert(!ctrl.TryWalk(outside)&&!ctrl.TryWalk(obstacle)&&!ctrl.TryWalk(point+Vector3.up),id+" rejected targets");
                if(!studio.Bedroom){
                    var blocked=new Vector3(-2.1f,0,-1.1f);
                    Assert(ctrl.floor.CanWalk(blocked,blocked,out _)&&!ctrl.TryWalk(blocked),"potted plant blocks route to clear floor");
                }
                ui.ToggleWalkMode();ui.SetFast(studio.Bedroom);Step(8);Save(id+"Pick");
                Assert(ui.WalkMode&&cam.orthographic&&ui.Fast==studio.Bedroom,"walk controls");
                Assert(!ui.TapGround(cam.WorldToScreenPoint(obstacle))&&!ctrl.Moving,"reject furniture tap");
                if(studio.Bedroom){
                    var hidden=new Vector3(-.83f,.002f,.17f);
                    Assert(ctrl.floor.CanWalk(home,hidden,out _)&&!ctrl.floor.Pick(cam,cam.WorldToScreenPoint(hidden),home,out _),"reject hidden floor");
                }
                Vector2 pixel=cam.WorldToScreenPoint(point);
                var touch=new PointerEventData(system){pointerId=4,position=pixel};
                surface.OnPointerDown(touch);surface.OnPointerUp(touch);surface.OnPointerClick(touch);
                Assert(ctrl.Moving&&ctrl.FastWalking==studio.Bedroom,id+" tap free floor "+pixel);
                Assert(!ui.TapGround(pixel),"locked target during travel");
                int frames=0;
                while(ctrl.Moving&&frames<360){
                    Step(1);frames++;
                    var p=ctrl.transform.position;
                    Assert(ctrl.floor.CanWalk(home,p,out _),id+" safe route");
                    if(frames==39)Save(id+"Route");
                }
                Assert(!ctrl.Moving&&ctrl.AtCustom&&(ctrl.transform.position-point).magnitude<.025f,id+" reached destination");
                ui.ToggleWalkMode();Step(30);Save(id+"Arrived");
                Assert(!cam.orthographic&&!ui.WalkMode,id+" exit map");
                ui.Choose(3);Step(340);
                Assert(!ctrl.AtCustom&&!ctrl.Moving&&(ctrl.transform.position-home).magnitude<.025f,id+" return from custom");
                Debug.Log($"CHECK move {id}: invalid taps, route, {frames} frames ({frames/60f:F2}s), return, dialogue depth passed");
            }
            VerifyWalkTools();
            DialogueChecks.Run(ui,Step,Save);
            studio.SetHair(0);studio.ResetLight();ui.EnterRoom(0);Step(10);VerifyWalkTools();
            DialogueChecks.Run(ui,Step,Save);
            studio.SetHair(0);studio.ResetLight();NewRoomChecks.Run(ui,Step,Save);ui.EnterRoom(1);Step(24);
            cam.targetTexture=null;hud.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
            rt=RenderTexture.GetTemporary(720,1600,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            cam.targetTexture=rt;hud.targetTexture=rt;cam.aspect=720f/1600;
            Step(24);Save("Phone");
            RestChecks.Run(ui,Step,Save,"Room");
            PomChecks.Run(ui,Step,Save,"Room");
            ui.GoPage(13);ui.Choose(1);Step(67);Save("PhoneStory");
            ui.GoPage(0);ui.Tools(1);Step(10);Save("PhoneLight");
            foreach(var a in samples){a.r.enabled=true;Object.DestroyImmediate(a.shot);Object.DestroyImmediate(a.mesh);}
            cam.targetTexture=null;hud.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
            Debug.Log("COMPANION Smoke tests passed");
        }
        public static void CreateAndPreview(){Create();Preview();}
        static void Icon(){
            var c=Object.FindAnyObjectByType<CharacterCompanionController>();
            c.Initialize();c.React(CompanionAction.TiltHead,CompanionExpression.Smile,0);
            for(int j=0;j<44;j++)c.Tick(1f/60);
            var cm=c.mainCamera;
            var rt=RenderTexture.GetTemporary(512,512,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            cm.targetTexture=rt;cm.ResetProjectionMatrix();cm.aspect=1;
            cm.orthographic=true;cm.orthographicSize=.235f;
            cm.transform.position=new Vector3(0,1.475f,2.1f);
            cm.transform.rotation=Quaternion.Euler(0,180,0);
            cm.backgroundColor=ColorOf("DB8395");
            c.studio.sunroom.SetActive(false);c.studio.bedroom.SetActive(false);
            cm.Render();RenderTexture.active=rt;
            var map=new Texture2D(512,512,TextureFormat.RGB24,false);
            map.ReadPixels(new Rect(0,0,512,512),0,0);map.Apply();
            File.WriteAllBytes("Assets/HomeIcon.png",map.EncodeToPNG());
            cm.targetTexture=null;RenderTexture.active=null;RenderTexture.ReleaseTemporary(rt);
            AssetDatabase.ImportAsset("Assets/HomeIcon.png");
            var icon=Asset<Texture2D>("Assets/HomeIcon.png");
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new Texture2D[]{icon},IconKind.Any);
            AssetDatabase.SaveAssets();
        }
        public static void AndroidRelease(){
            Create();
            Android();
        }
        public static void WarmPreview(){Create();Icon();Preview();}
        static void CheckCharacterImports(){
            // On a cold import the VRM importer can run before URP's shaders exist.
            // Retry only missing prefabs and fail before building an incomplete player.
            var files = Directory.GetFiles("Assets", "*.vrm", SearchOption.AllDirectories);
            if(files.Length==0)
                throw new InvalidOperationException("The Android player requires the private character assets. See docs/BUILD.md.");
            foreach(var file in files){
                var asset=file.Replace('\\','/');
                if(!AssetDatabase.LoadAssetAtPath<GameObject>(asset)){
                    Debug.Log("Retrying VRM after shader import: "+asset);
                    AssetDatabase.ImportAsset(asset,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
                }
                if(!AssetDatabase.LoadAssetAtPath<GameObject>(asset))
                    throw new InvalidOperationException("VRM import failed: "+asset);
            }
        }
        static void Build(BuildTarget target,string path){
            CheckCharacterImports();
            var g=BuildPipeline.GetBuildTargetGroup(target);
            Assert(BuildPipeline.IsBuildTargetSupported(g,target),"target not installed "+target);
            if(EditorUserBuildSettings.activeBuildTarget!=target)throw new Exception("Use -buildTarget "+target);
            Settings();
            // lilToon restores the active scene after scanning the build list.
            // A fresh batch-mode editor otherwise has an untitled empty scene.
            EditorSceneManager.OpenScene(Scene);
            WardrobePipeline.CheckBuild();
            var main=Object.FindAnyObjectByType<CompanionUI>();
            Assert(main && main.controller==main.rose && main.petal && main.yoga && main.soft && !main.petal.gameObject.activeSelf && !main.yoga.gameObject.activeSelf && !main.soft.gameObject.activeSelf,"wardrobe scene");
            Assert(main.quiltMaterial && main.quiltMaterial.shader.name=="Pink/Quilt" && main.programme && main.ceramic && main.bathWater && main.lakeSuit && !main.lakeSuit.gameObject.activeSelf && main.controller.studio.lake && main.trainClip && main.items.Length>=45 && main.controller.studio.bath && main.data.options.Count>=710,"day scene materials and dialogue");
            Assert(main.music && main.music.tracks != null && (main.music.tracks.Length == 0 ||
                (main.music.tracks.Length == CompanionMusic.Titles.Length &&
                 main.music.tracks.All(c=>c&&c.loadType==AudioClipLoadType.Streaming))),"Recreate the scene to refresh the music library.");
            Assert(main.soft.dress.sharedMaterials.Length==7 && main.soft.dress.sharedMaterials[6].GetFloat("_HosierySheen")>0,"hosiery material");
            Assert(main.winter.dress.sharedMaterials.Length==6&&main.winter.dress.sharedMaterials[5].GetFloat("_HosierySheen")>.4f,"winter stockings");
            Assert(main.summer&&main.winter&&!main.summer.gameObject.activeSelf&&!main.winter.gameObject.activeSelf,"seasonal wardrobe");
            foreach(var c in new[]{main.rose,main.yoga,main.petal,main.soft,main.lakeSuit,main.summer,main.winter})
            {
                Assert(c.pom&&c.pom.extra.Length>0&&c.dress.sharedMaterials[0].shader.name=="Pink/Wardrobe lilToon","outfit "+c.name);
                var parts=c.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                Assert(parts.Length>0 && parts.All(part=>part.sharedMesh && part.sharedMesh.vertexCount>0),"missing mesh "+c.name);
                Debug.Log("Verified wardrobe geometry "+c.name+" ("+parts.Length+" renderers)");
            }
            foreach(string name in CompanionUI.EveningFilms){
                var source="Source/"+name+".mp4";
                if(!System.IO.File.Exists(source))continue;
                var targetFilm="Assets/Resources/TV/"+name+".mp4";
                System.IO.Directory.CreateDirectory("Assets/Resources/TV");
                System.IO.File.Copy(source,targetFilm,true);
                AssetDatabase.ImportAsset(targetFilm,ImportAssetOptions.ForceSynchronousImport);
                Debug.Log("Optional TV programme "+name);
            }
            EditorUserBuildSettings.buildAppBundle=false;
            var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Scene},locationPathName=path,target=target,options=BuildOptions.None});
            Debug.Log("COMPANION "+target+" "+r.summary.result+" "+r.summary.totalSize+" bytes");
            if(r.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed");
        }
        [MenuItem("Tools/PinkCompanion/Build APK")]
        public static void Android(){Build(BuildTarget.Android,"Builds/PinkCompanion-1.5.0.apk");}
    }
}
#endif
