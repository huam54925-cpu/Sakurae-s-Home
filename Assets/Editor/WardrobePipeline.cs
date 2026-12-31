using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PinkCompanion.EditorTools {
    public static class WardrobePipeline {
        const string Root="Assets/Settings/";
        public static void Activate(){
            if(!AssetDatabase.IsValidFolder("Assets/Settings"))AssetDatabase.CreateFolder("Assets","Settings");
            var rd=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Root+"WardrobeForward.asset");
            if(!rd){
                rd=ScriptableObject.CreateInstance<UniversalRendererData>();
                rd.postProcessData=AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                rd.renderingMode=RenderingMode.Forward;
                AssetDatabase.CreateAsset(rd,Root+"WardrobeForward.asset");
                var ink=ScriptableObject.CreateInstance<RenderObjects>();
                ink.name="Hair and fabric outlines";
                ink.settings.passTag="PinkOutline";
                ink.settings.filterSettings.PassNames=new[]{"PinkOutline"};
                ink.settings.filterSettings.LayerMask=-1;
                ink.settings.Event=RenderPassEvent.AfterRenderingOpaques;
                AssetDatabase.AddObjectToAsset(ink,rd);
                rd.rendererFeatures.Add(ink);
                EditorUtility.SetDirty(rd);
            }
            if(!rd.postProcessData)throw new System.Exception("Missing URP post processing data");
            var rp=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Root+"WardrobeURP.asset");
            if(!rp){
                rp=UniversalRenderPipelineAsset.Create(rd);
                AssetDatabase.CreateAsset(rp,Root+"WardrobeURP.asset");
            }
            rp.msaaSampleCount=4;rp.supportsHDR=true;rp.renderScale=1;
            rp.shadowDistance=12;
            var settings=new SerializedObject(rp);
            settings.FindProperty("m_SoftShadowsSupported").boolValue=true;
            settings.FindProperty("m_MainLightShadowsSupported").boolValue=true;
            settings.FindProperty("m_MainLightShadowmapResolution").intValue=2048;
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rp);
            GraphicsSettings.defaultRenderPipeline=rp;
            int current=QualitySettings.GetQualityLevel();
            for(int i=0;i<QualitySettings.names.Length;i++){
                QualitySettings.SetQualityLevel(i,false);
                QualitySettings.renderPipeline=rp;QualitySettings.skinWeights=SkinWeights.FourBones;
                QualitySettings.antiAliasing=4;
            }
            QualitySettings.SetQualityLevel(current,false);
            AssetDatabase.SaveAssets();
            Debug.Log("WARDROBE URP configured "+rp.name);
        }
        public static void SetCamera(Camera cam){
            cam.allowHDR=true;cam.allowMSAA=true;
            var data=cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing=true;
            data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality=AntialiasingQuality.High;
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root+"WindowLight.asset");
            if(!profile){
                profile=ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile,Root+"WindowLight.asset");
                var bloom=profile.Add<Bloom>();
                bloom.threshold.Override(.95f);bloom.intensity.Override(.105f);bloom.scatter.Override(.48f);
                AssetDatabase.AddObjectToAsset(bloom,profile);
                var color=profile.Add<ColorAdjustments>();
                color.contrast.Override(3);color.saturation.Override(2);
                AssetDatabase.AddObjectToAsset(color,profile);
                EditorUtility.SetDirty(profile);
            }
            var v=new GameObject("Window light grading").AddComponent<Volume>();
            v.isGlobal=true;v.sharedProfile=profile;
        }
        public static void CheckBuild(){
            if(!(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset rp)||rp.msaaSampleCount!=4 ||
               QualitySettings.renderPipeline!=rp ||QualitySettings.skinWeights!=SkinWeights.FourBones)
                throw new System.Exception("Recreate the wardrobe scene with the URP settings first");
        }
    }
}
