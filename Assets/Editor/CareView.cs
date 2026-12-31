#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace PinkCompanion.EditorTools {
    public static partial class HouseChecks {
        // Many poses are tested in a single Unity render frame. Snapshot the
        // actual joints now instead of reusing the first GPU skinning buffer.
        sealed class CameraPose:IDisposable {
            readonly List<(SkinnedMeshRenderer original,MeshFilter baked)> meshes=new();
            public CameraPose(CharacterCompanionController actor){
                foreach(var src in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude)){
                    if(!src.transform.IsChildOf(actor.transform)&&src.name!="Shoulder shawl")continue;
                    if(!src.enabled||src.forceRenderingOff)continue;
                    var mesh=new Mesh();
                    src.BakeMesh(mesh);
                    var go=new GameObject("Pose proof",typeof(MeshFilter),typeof(MeshRenderer)){layer=src.gameObject.layer};
                    go.transform.SetParent(src.transform,false);
                    var mf=go.GetComponent<MeshFilter>();mf.sharedMesh=mesh;
                    var r=go.GetComponent<MeshRenderer>();r.sharedMaterials=src.sharedMaterials;
                    r.shadowCastingMode=src.shadowCastingMode;
                    var props=new MaterialPropertyBlock();src.GetPropertyBlock(props);r.SetPropertyBlock(props);
                    for(int i=0;i<src.sharedMaterials.Length;i++){
                        src.GetPropertyBlock(props,i);
                        if(!props.isEmpty)r.SetPropertyBlock(props,i);
                    }
                    src.forceRenderingOff=true;
                    meshes.Add((src,mf));
                }
            }
            public void Dispose(){
                foreach(var part in meshes){
                    part.original.forceRenderingOff=false;
                    Object.DestroyImmediate(part.baked.sharedMesh);
                    Object.DestroyImmediate(part.baked.gameObject);
                }
            }
        }
        static void SaveGameView(CompanionUI ui,string key,bool overlay=false,bool table=false){
            int width=table?1240:720,height=table?768:key.EndsWith("Tall")?1584:1280;
            var cam=ui.controller.mainCamera;
            var dst=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
            var tex=new Texture2D(width,height,TextureFormat.RGB24,false);
            var saved=RenderTexture.active;var rect=cam.rect;float aspect=cam.aspect;
            var oldTarget=cam.targetTexture;float fov=cam.fieldOfView;
            var canvas=ui.canvas;var oldMode=canvas.renderMode;var oldCam=canvas.worldCamera;
            int layers=cam.cullingMask;
            float oldScale=canvas.scaleFactor;
            var safe=(RectTransform)canvas.transform.Find("Safe area");
            var amin=safe.anchorMin;var amax=safe.anchorMax;var oldPos=safe.anchoredPosition;
            using var pose=new CameraPose(ui.controller);
            try{
                cam.targetTexture=dst;cam.rect=new Rect(0,0,1,1);cam.aspect=(float)width/height;
                ui.controller.Frame(cam.aspect);
                if(table){
                    var x=new Vector3(.475f,0,-.8799858f);var z=new Vector3(-.8799858f,0,-.475f);
                    cam.transform.position=.14f*x+1.41f*Vector3.up+.935f*z;
                    cam.transform.LookAt(-1.28f*x+.67f*Vector3.up+.21f*z);
                    cam.ResetProjectionMatrix();cam.fieldOfView=61;
                    Shader.SetGlobalFloat("_PinkClear",.08f);
                }
                if(overlay){
                    cam.cullingMask|=1<<5;
                    canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;
                    canvas.planeDistance=.25f;canvas.scaleFactor=1;
                    safe.anchorMin=Vector2.zero;safe.anchorMax=Vector2.one;
                    // Match the overlay canvas when the room uses an off-axis frustum.
                    var lens=cam.projectionMatrix;
                    safe.anchoredPosition=new Vector2(lens.m02*width,lens.m12*height)*.5f;
                    if(ui.WordOpen||ui.QuietTime)ui.Advance(0);
                    ui.UpdateHints();Canvas.ForceUpdateCanvases();
                }
                RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=dst});
                RenderTexture.active=dst;
                tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();
                System.IO.Directory.CreateDirectory("Audit/SeasonViews");
                System.IO.File.WriteAllBytes("Audit/SeasonViews/Care"+key+".png",tex.EncodeToPNG());
            }finally{
                canvas.renderMode=oldMode;canvas.worldCamera=oldCam;canvas.scaleFactor=oldScale;
                safe.anchorMin=amin;safe.anchorMax=amax;safe.anchoredPosition=oldPos;
                cam.targetTexture=oldTarget;cam.rect=rect;cam.aspect=aspect;cam.cullingMask=layers;
                if(table){cam.fieldOfView=fov;ui.controller.Frame(aspect);}
                RenderTexture.active=saved;RenderTexture.ReleaseTemporary(dst);Object.DestroyImmediate(tex);
            }
        }
    }
}
#endif
