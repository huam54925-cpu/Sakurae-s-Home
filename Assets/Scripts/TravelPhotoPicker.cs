using System;
using System.IO;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using System.Threading;
using UnityEngine.Android;
using UnityEngine.Scripting;
#endif

namespace PinkCompanion {
    public static class TravelPhotoPicker {
        // Call from a Unity UI event. The caller owns the returned readable texture.
        public static void Pick(Action<Texture2D,string> done){
            if(done==null)throw new ArgumentNullException(nameof(done));
#if UNITY_EDITOR
            string path=UnityEditor.EditorUtility.OpenFilePanelWithFilters("选择旅行照片","",
                new[]{"照片","png,jpg,jpeg"});
            if(string.IsNullOrEmpty(path)){done(null,null);return;}
            ReadPhoto(path,false,done);
#elif UNITY_ANDROID
            if(pending!=null){done(null,"请先选完上一张照片。");return;}
            var callback=new Response(done);
            pending=callback;
            try{
                using var bridge=new AndroidJavaClass("com.pinkcompanion.travel.PhotoPicker");
                bridge.CallStatic("pick",AndroidApplication.currentActivity,callback);
            }catch(Exception e){
                Debug.LogWarning("Travel picker: "+e.GetType().Name);
                pending=null;
                done(null,"无法打开照片选择器，请稍后再试。");
            }
#else
            done(null,"请在安卓设备或 Unity 编辑器中选择照片。");
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static Response pending;
        [Preserve] sealed class Response:AndroidJavaProxy {
            readonly SynchronizationContext main=SynchronizationContext.Current;
            readonly Action<Texture2D,string> done;
            public Response(Action<Texture2D,string> done)
                :base("com.pinkcompanion.travel.PhotoPicker$Callback"){this.done=done;}

            [Preserve] public void onPhoto(string path){
                main.Post(_=>{
                    if(pending!=this)return;
                    pending=null;
                    if(path=="cancel"){done(null,null);return;}
                    if(path=="error"||string.IsNullOrEmpty(path)){done(null,"照片读取失败，请重新选择。");return;}
                    ReadPhoto(path,true,done);
                },null);
            }
        }
#endif
        static void ReadPhoto(string path,bool temporary,Action<Texture2D,string> done){
            Texture2D photo=null;
            try{
                photo=new Texture2D(2,2,TextureFormat.RGB24,false);
                if(!photo.LoadImage(File.ReadAllBytes(path),false))throw new InvalidDataException();
#if UNITY_EDITOR
                int edge=Mathf.Max(photo.width,photo.height);
                if(edge>2048){
                    var scaled=Scale(photo,2048f/edge);
                    UnityEngine.Object.DestroyImmediate(photo);
                    photo=scaled;
                }
#endif
                photo.name="Travel photo";
                photo.wrapMode=TextureWrapMode.Clamp;
                photo.filterMode=FilterMode.Bilinear;
            }catch(Exception e){
                Debug.LogWarning("Travel image: "+e.GetType().Name);
                if(photo)UnityEngine.Object.Destroy(photo);
                photo=null;
            }finally{
                if(temporary){
                    try{File.Delete(path);}
                    catch(IOException){}
                    catch(UnauthorizedAccessException){}
                }
            }
            done(photo,photo?null:"照片无法读取，请试试 JPG 或 PNG 图片。");
        }
#if UNITY_EDITOR
        internal static void TestRead(string path,Action<Texture2D,string> done)=>ReadPhoto(path,false,done);
        static Texture2D Scale(Texture2D source,float factor){
            int w=Mathf.Max(1,Mathf.RoundToInt(source.width*factor));
            int h=Mathf.Max(1,Mathf.RoundToInt(source.height*factor));
            var previous=RenderTexture.active;
            var target=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
            Texture2D scaled=null;
            try{
                Graphics.Blit(source,target);
                RenderTexture.active=target;
                scaled=new Texture2D(w,h,TextureFormat.RGB24,false);
                scaled.ReadPixels(new Rect(0,0,w,h),0,0);
                scaled.Apply(false,false);
                return scaled;
            }catch{
                if(scaled)UnityEngine.Object.DestroyImmediate(scaled);
                throw;
            }finally{
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }
#endif
    }
}
