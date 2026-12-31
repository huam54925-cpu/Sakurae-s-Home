#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace PinkCompanion.EditorTools {
    public static class MusicImport {
        static readonly string[] stems={"Sunroom","Bedroom","Story","Lounge","Kitchen","Rest",
            "Sunroom2","Bedroom2","Story2","Lounge2","Kitchen2","Rest2",
            "Spring","SilentLove","AshitakaSan","MerryGoRound","Ponyo","Nostalgia",
            "EastWind","AngelsSpring","Mononoke","OldMovie","KidsReturn","Departures",
            "WindOfLife","WaterTraveller","Asia","Madness"};
        static readonly float[] seconds={244.32f,151.33f,294.71f,114.25f,270.48f,242.33f,
            247.17f,205.25f,416.19f,256.60f,167.29f,259.84f,
            171.56f,389.69f,236.56f,311.13f,168.96f,213.96f,
            329.20f,194.19f,511.31f,367.69f,262.29f,499.68f,
            283.25f,500.72f,328.96f,253.52f};
        public static AudioClip[] Load(){
            if(stems.Length!=CompanionMusic.Titles.Length||stems.Length!=seconds.Length||stems.Length!=28)
                throw new InvalidOperationException("Music title, file and duration counts must agree");
            // Public distributions ship without recordings.
            if (!System.IO.Directory.Exists("Assets/Audio") ||
                System.IO.Directory.GetFiles("Assets/Audio", "*.flac").Length == 0)
                return Array.Empty<AudioClip>();
            var clips=new AudioClip[stems.Length];
            for(int i=0;i<stems.Length;i++){
                string path="Assets/Audio/"+stems[i]+".flac";
                var source=AssetImporter.GetAtPath(path) as AudioImporter;
                if(source==null)throw new InvalidOperationException("No audio importer at "+path);
                var sample=source.defaultSampleSettings;
                float quality = i < CompanionMusic.GroupSize ? .5f : .36f;
                if(sample.loadType!=AudioClipLoadType.Streaming || sample.compressionFormat!=AudioCompressionFormat.Vorbis ||
                   Mathf.Abs(sample.quality-quality)>.001f || sample.preloadAudioData || source.forceToMono || !source.loadInBackground){
                    sample.loadType=AudioClipLoadType.Streaming;
                    sample.compressionFormat=AudioCompressionFormat.Vorbis;
                    sample.quality=quality;
                    sample.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
                    sample.preloadAudioData=false;
                    source.forceToMono=false;
                    source.loadInBackground=true;
                    source.defaultSampleSettings=sample;
                    source.SaveAndReimport();
                }
                var clip=clips[i]=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if(!clip||clip.channels!=2||Mathf.Abs(clip.length-seconds[i])>1f||clip.loadType!=AudioClipLoadType.Streaming)
                    throw new InvalidOperationException("Music import failed "+path);
                Debug.Log($"CHECK music {stems[i]} {clip.length:F2}s {clip.frequency}Hz {clip.channels}ch {clip.loadType}");
            }
            return clips;
        }
        public static void Verify(){Load();AssetDatabase.SaveAssets();}
    }
}
#endif
