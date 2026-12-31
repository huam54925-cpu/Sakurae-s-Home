#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
namespace PinkCompanion.EditorTools {
    public sealed class DailyImporter : AssetPostprocessor {
        void OnPreprocessModel(){
            if(!assetPath.StartsWith("Assets/Daily/"))return;
            var f=(ModelImporter)assetImporter;
            f.importAnimation=false;f.importCameras=false;f.importLights=false;
            f.materialImportMode=ModelImporterMaterialImportMode.None;
            f.isReadable=false;
        }
        void OnPreprocessTexture(){
            if(!assetPath.StartsWith("Assets/Daily/"))return;
            var t=(TextureImporter)assetImporter;
            t.sRGBTexture=true;t.wrapMode=TextureWrapMode.Clamp;
            t.mipmapEnabled=true;t.filterMode=FilterMode.Trilinear;t.maxTextureSize=1024;t.anisoLevel=4;
            var android=t.GetPlatformTextureSettings("Android");
            android.overridden=true;android.maxTextureSize=1024;android.format=TextureImporterFormat.ASTC_6x6;
            t.SetPlatformTextureSettings(android);
        }
    }
}
#endif
