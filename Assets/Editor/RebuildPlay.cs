#if UNITY_EDITOR
using System;
using System.IO;
using Unity.Collections;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace PinkCompanion.EditorTools {
    // Integration test in actual Play Mode, with the VRM's native spring runtime.
    [InitializeOnLoad] public static class RebuildPlay {
        const string Key="PinkCompanion.Rebuild2.check";
        static CharacterCompanionController c;
        static CompanionUI ui;
        static Camera cam,hud;
        static Texture2D tex;
        static RenderTexture rt;
        static int n,last=-1;
        static FileStream mixed;
        static bool recording;
        static int audioChannels;
        static float[] samples;
        static byte[] bytes;
        static float maxPeak;
        static void WriteAudio(){
            if(!recording)return;
            int size=AudioRenderer.GetSampleCountForCaptureFrame()*audioChannels;
            if(size<=0)return;
            if(samples==null||samples.Length!=size){
                samples=new float[size];bytes=new byte[size*sizeof(float)];
            }
            using(var frame=new NativeArray<float>(size,Allocator.Temp)){
                Require(AudioRenderer.Render(frame),"capture audio");
                frame.CopyTo(samples);
            }
            foreach(float f in samples)maxPeak=Mathf.Max(maxPeak,Mathf.Abs(f));
            Buffer.BlockCopy(samples,0,bytes,0,bytes.Length);mixed.Write(bytes,0,bytes.Length);
        }
        static void Press(string path){
            var btn=ui.canvas.transform.Find("Safe area/"+path).GetComponent<Button>();
            Require(btn&&btn.isActiveAndEnabled&&btn.interactable,"button "+path);
            btn.onClick.Invoke();
        }
        static Quaternion rest;
        static float springDelta;
        static bool restoreBedroom;
        static RebuildPlay(){
            if(SessionState.GetBool(Key,false))EditorApplication.update+=CheckFrame;
        }
        public static void Verify(){
            if(!Application.isBatchMode)throw new InvalidOperationException("Batch test only");
            PinkCompanionSetup.WarmPreview();
            Run();
        }
        public static void Run(){
            if(!Application.isBatchMode)throw new InvalidOperationException("Batch test only");
            EditorSceneManager.OpenScene("Assets/Scenes/PinkCompanionMain.unity");
            EditorApplication.delayCall+=StartWhenReady;
        }
        static void StartWhenReady(){
            if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=StartWhenReady;return;}
            Directory.CreateDirectory("Library/RebuildFrames");
            SessionState.SetBool(Key,true);
            SessionState.SetString(Key+".start",DateTime.UtcNow.Ticks.ToString());
            EditorApplication.update-=CheckFrame;EditorApplication.update+=CheckFrame;
            EditorApplication.isPlaying=true;
        }
        static void Require(bool ok,string label){
            if(!ok)throw new InvalidOperationException("PLAYCHECK "+label);
        }
        static void StartCapture(){
            c=ui.controller;
            restoreBedroom=c.studio.Bedroom;
            if(restoreBedroom)ui.SwitchRoom();
            Require(c.BoundBones==54&&ui.Pages==16,"rig/pages");
            var instance=c.GetComponent<UniVRM10.Vrm10Instance>();
            Require(instance.Runtime.SpringBone!=null&&instance.SpringBone.Springs.Count==20,"springs");
            Debug.Log($"PLAYCHECK started room={c.studio.Bedroom}, {instance.SpringBone.Springs.Count} springs, {ui.Pages} pages");
            Time.captureDeltaTime=1f/30f;
            var cfg=AudioSettings.GetConfiguration();
            audioChannels=cfg.speakerMode==AudioSpeakerMode.Mono?1:2;
            recording=AudioRenderer.Start();
            if(recording)mixed=File.Create("Library/RebuildFrames/Mix.f32");
            Debug.Log($"PLAYCHECK audio recorder={recording} rate={cfg.sampleRate} mode={cfg.speakerMode}");
            cam=c.mainCamera;
            rt=new RenderTexture(720,1280,24,RenderTextureFormat.ARGB32){antiAliasing=4};
            tex=new Texture2D(720,1280,TextureFormat.RGB24,false);
            cam.targetTexture=rt;cam.aspect=720f/1280;
            hud=new GameObject("Capture HUD").AddComponent<Camera>();
            hud.enabled=false;hud.targetTexture=rt;hud.orthographic=true;
            hud.transform.position=new Vector3(0,0,-100);hud.cullingMask=1<<5;
            hud.clearFlags=CameraClearFlags.Depth;hud.allowHDR=false;
            ui.canvas.GetComponent<CanvasScaler>().enabled=false;ui.canvas.scaleFactor=1;
            ui.canvas.renderMode=RenderMode.ScreenSpaceCamera;ui.canvas.worldCamera=hud;ui.canvas.planeDistance=10;
            rest=c.Bone("J_Sec_Hair1_01").localRotation;

        }
        static void Render(){
            c.Frame(cam.aspect);Canvas.ForceUpdateCanvases();
            cam.Render();hud.Render();
            var prev=RenderTexture.active;RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
            RenderTexture.active=prev;
            File.WriteAllBytes($"Library/RebuildFrames/{n:0000}.jpg",tex.EncodeToJPG(95));
        }
        static void Finish(int code){
            SessionState.SetBool(Key,false);
            EditorApplication.update-=CheckFrame;
            if(restoreBedroom)PlayerPrefs.SetInt("bedroom",1);
            if(rt){cam.targetTexture=null;hud.targetTexture=null;rt.Release();}
            if(recording){
                AudioRenderer.Stop();mixed.Dispose();recording=false;
                Debug.Log($"PLAYCHECK audio max={maxPeak:F5}");
            }
            Time.captureDeltaTime=0;
            EditorApplication.Exit(code);
        }
        static void CheckFrame(){
            try{
                long start=long.Parse(SessionState.GetString(Key+".start","0"));
                Require((DateTime.UtcNow.Ticks-start)<TimeSpan.FromMinutes(3).Ticks,"timeout");
                if(!EditorApplication.isPlaying || Time.frameCount==last)return;
                last=Time.frameCount;
                if(!c){
                    ui=Object.FindAnyObjectByType<CompanionUI>();
                    if(!ui||!ui.canvas)return;
                    StartCapture();
                }
                springDelta=Mathf.Max(springDelta,Quaternion.Angle(rest,c.Bone("J_Sec_Hair1_01").localRotation));
                Require(float.IsFinite(springDelta)&&float.IsFinite(c.Bone("rightHand").position.y),"valid pose");
                Vector2 Point(Vector3 at)=>cam.WorldToScreenPoint(at);
                if(n==0)ui.EnterRoom(2);
                if(n==40)Press("Conversation/毛球");
                if(n==70)c.pom.Begin(1,Point(Vector3.Lerp(c.Bone("rightHand").position,c.Bone("rightLowerArm").position,.4f)));
                if(n==108)Require(c.pom.Zone==3,"arm contact");
                if(n==115)c.pom.Move(1,Point(Vector3.Lerp(c.Bone("rightLowerLeg").position,c.Bone("rightFoot").position,.47f)));
                if(n==151)Require(c.pom.Zone==4,"leg contact");
                if(n==158)c.pom.End(1);
                if(n==180)ui.Toggle();
                if(n==230)c.pom.Begin(1,Point(c.Bone("head").position+c.transform.TransformVector(new Vector3(.062f,.009f,.052f))));
                if(n==265)Require(c.pom.Cheek>.25f,"cheek");
                if(n==280)c.pom.End(1);
                if(n==300){ui.Toggle();Press("Play with pom/完成");}
                if(n==335)Press("Conversation/休息");
                if(n==360)Press("Rest/坐沙发");
                if(n==580){
                    Require(c.Furniture==1 && c.Sitting>.99f,"sofa");Press("Rest/开心");
                }
                if(n==640)Press("Rest/站起");
                if(n==700)Press("Rest/上床侧躺");
                if(n==960)Require(c.Furniture==2 && c.studio.Bedroom && c.Lying>.99f && c.skin.GetBlendShapeWeight(c.skin.sharedMesh.GetBlendShapeIndex("Fcl_EYE_Close"))>90,"bed");
                if(n==1040)Press("Rest/完成");
                if(n==1155){
                    Require(!c.Resting && !ui.RestMode && c.Furniture==0,"awake");ui.EnterRoom(3);
                }
                if(n==1200)ui.Tools(4);
                if(n==1230)Press("Topic index/音乐");
                if(n==1300){Require(ui.music.Current==4,"kitchen music");Press("Music/完成");}
                if(n==1350){
                    Require(springDelta>.01f && maxPeak>.0001f,"hair or music");
                    Debug.Log($"PLAYCHECK passed {n} rendered frames, max hair rotation {springDelta:F3} degrees");
                    Finish(0);return;
                }
                Render();WriteAudio();n++;
            }catch(Exception ex){Debug.LogException(ex);Finish(3);}
        }
    }
}
#endif
