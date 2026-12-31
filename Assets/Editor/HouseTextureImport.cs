#if UNITY_EDITOR
using System.IO;
using UnityEngine;
using UnityEditor;

namespace PinkCompanion.EditorTools {
    // The source VRM holds uncompressed 4K texture subassets. Use the identical
    // embedded PNGs through Unity's Android importer in the player.
    public sealed class HouseTextureImport : AssetPostprocessor {
        public override uint GetVersion()=>7;
        void OnPreprocessTexture(){
            if(!assetPath.StartsWith("Assets/Models/House/") || !assetPath.EndsWith(".png"))return;
            var t=(TextureImporter)assetImporter;
            var slot=int.Parse(Path.GetFileNameWithoutExtension(assetPath).Split('_')[1]);
            bool split=assetPath.Contains("/Lake03_")||assetPath.Contains("/Common02_")||assetPath.Contains("/Soft_")||
                assetPath.Contains("/Yoga_")||assetPath.Contains("/Summer_")||assetPath.Contains("/Winter_");
            bool normal=split?(slot==6||slot==12||slot==20):(slot==2||slot==5);
            if(normal)t.textureType=TextureImporterType.NormalMap;
            t.sRGBTexture=!normal;
            t.mipmapEnabled=true;t.isReadable=false;
            t.maxTextureSize=!split&&(slot==1||slot==4)?1024:2048;
            t.filterMode=FilterMode.Trilinear;t.anisoLevel=4;
            t.alphaIsTransparency=split?!normal:slot==0||slot==3;
            t.mipMapsPreserveCoverage=t.alphaIsTransparency&&(!split||slot>=11||slot==5);
            t.alphaTestReferenceValue=.5f;
            var settings=t.GetPlatformTextureSettings("Android");
            settings.overridden=true;settings.maxTextureSize=t.maxTextureSize;
            settings.format=TextureImporterFormat.ASTC_4x4;
            settings.compressionQuality=60;
            t.SetPlatformTextureSettings(settings);
        }
        public static void Check(){
            foreach(var guid in AssetDatabase.FindAssets("t:GameObject",new[]{"Assets/Models/House"})){
                string path=AssetDatabase.GUIDToAssetPath(guid);
                if(!path.EndsWith(".vrm"))continue;
                var vrm=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var rig=vrm.GetComponent<UniVRM10.Vrm10Instance>();
                foreach(var r in vrm.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                    var mat=r.sharedMaterials[0];
                    Debug.Log($"HOUSE mesh {path} {r.name} {r.sharedMesh.vertexCount} {mat.name} {mat.mainTexture.name} {rig.SpringBone.Springs.Count}");
                }
            }
        }
    }
}
#endif
