#if UNITY_EDITOR
using System.IO;
using UnityEngine;
using UnityEditor;

namespace PinkCompanion.EditorTools {
    public static class TravelImport {
        const string Root="Assets/Resources/Travel/";
        [MenuItem("Tools/PinkCompanion/Import travel photographs")]
        public static void Prepare(){
            Directory.CreateDirectory(Root);
            foreach(string src in Directory.GetFiles("Source/Travel","*.jpg")){
                var name=Path.GetFileNameWithoutExtension(src);
                var photo=Root+name+".jpg";var thumb=Root+name+"_thumb.png";
                if(File.Exists(photo)&&File.Exists(thumb)&&File.GetLastWriteTimeUtc(src)<=File.GetLastWriteTimeUtc(photo)&&
                    new FileInfo(src).Length==new FileInfo(photo).Length)continue;
                File.Copy(src,photo,true);
                Import(photo,2048);
                // Small contact prints for the destination screen. Only the selected
                // destination ever loads its large texture on the phone.
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(photo);
                int w=288,h=172;
                var tmp=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
                var small=new Texture2D(w,h,TextureFormat.RGB24,false);
                var old=RenderTexture.active;
                try{
                    float sy=(float)texture.width*h/(texture.height*w);
                    Graphics.Blit(texture,tmp,new Vector2(1,sy),new Vector2(0,.52f-sy*.5f));
                    RenderTexture.active=tmp;
                    small.ReadPixels(new Rect(0,0,w,h),0,0);small.Apply();
                    File.WriteAllBytes(thumb,small.EncodeToPNG());
                }finally{
                    RenderTexture.active=old;RenderTexture.ReleaseTemporary(tmp);
                    Object.DestroyImmediate(small);
                }
                Import(thumb,512);
                Debug.Log("TRIP staged "+name+" "+texture.width+"x"+texture.height);
            }
            AssetDatabase.SaveAssets();
        }
        static void Import(string path,int max){
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var t=(TextureImporter)AssetImporter.GetAtPath(path);
            t.textureType=TextureImporterType.Default;t.npotScale=TextureImporterNPOTScale.None;
            t.isReadable=false;t.mipmapEnabled=false;t.sRGBTexture=true;t.maxTextureSize=max;
            t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Bilinear;
            var a=t.GetPlatformTextureSettings("Android");
            a.overridden=true;a.maxTextureSize=max;a.format=TextureImporterFormat.ASTC_6x6;
            t.SetPlatformTextureSettings(a);t.SaveAndReimport();
        }
    }
}
#endif
