using UnityEngine;
using UnityEngine.Rendering;

namespace PinkCompanion {
    public partial class CompanionUI {
        static readonly int SeasonVector = Shader.PropertyToID("_PinkSeason");
        static readonly int WeatherVector = Shader.PropertyToID("_PinkWeather");
        static readonly int SeasonSeconds = Shader.PropertyToID("_PinkSeasonTime");
        static readonly int ShoreZone = Shader.PropertyToID("_ShoreZone");

        Mesh driftSeeds;
        Material driftPaint;
        GameObject driftObject;
        void InitLakeSeasons(){
            if(!Studio.lake || driftObject)return;
            // Blossom is shared between the cabin, terrain, birds and foliage.
            // Keep these masks local to the renderer, including outside play mode.
            var block=new MaterialPropertyBlock();
            var shore=Studio.lake.transform;
            void Mark(string part,int zone){
                var child=shore.Find(part);
                if(!child)return;
                var renderer=child.GetComponent<MeshRenderer>();
                renderer.GetPropertyBlock(block);
                block.SetFloat(ShoreZone,zone);
                renderer.SetPropertyBlock(block);
            }
            Mark("Orchard",1); Mark("Slope",1); Mark("Pier",2); Mark("Hills",3); Mark("Porch",4);
            PlantFarBank(shore);
            // The shader is referenced as a Resource so Android will retain it
            // even though the billboards are created after the scene is loaded.
            var shader=Resources.Load<Shader>("LakeDrift");
            if(!shader){Debug.LogError("Missing LakeDrift resource");return;}
            driftPaint=new Material(shader){name="Air over Sakura Lake",hideFlags=HideFlags.DontSave};
            driftSeeds=BuildDriftSeeds();
            driftObject=ShoreDecoration("Petals, showers and fireflies",shore,driftSeeds,driftPaint);
        }

        static GameObject ShoreDecoration(string title,Transform root,Mesh mesh,Material material){
            var obj=new GameObject(title,typeof(MeshFilter),typeof(MeshRenderer)){hideFlags=HideFlags.DontSave};
            obj.transform.SetParent(root,false);
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            return obj;
        }

        // All weather shares a single draw. Seeded quads wrap in world space on
        // the GPU, independent of character movement, camera cuts and frame rate.
        static Mesh BuildDriftSeeds(){
            // Snow and rain reuse the same field. During a melt the two
            // intensities split the seeds to keep the vertex budget fixed.
            const int showers=3072,leaf=540,firefly=172,total=showers+leaf+firefly;
            var rng=new System.Random(55280);
            float Noise()=>(float)rng.NextDouble();
            var points=new Vector3[4*total];
            var corners=new Vector2[points.Length];
            var seeds=new Color[points.Length];
            var triangles=new int[6*total];
            for(int k=0;k<total;k++){
                int start=4*k,tri=6*k;
                var pos=new Vector3(Noise(),Noise(),Noise());
                int kind=k<showers?0:k<showers+leaf?2:3;
                var seed=new Color(kind/3f,Noise(),Noise(),Noise());
                for(int j=0;j<4;j++){
                    points[start+j]=pos;
                    seeds[start+j]=seed;
                    corners[start+j]=new Vector2((j&1)==0?-1:1,j<2?-1:1);
                }
                triangles[tri]=start;triangles[tri+1]=start+2;triangles[tri+2]=start+1;
                triangles[tri+3]=start+1;triangles[tri+4]=start+2;triangles[tri+5]=start+3;
            }
            var mesh=new Mesh{name="Lake drift field",hideFlags=HideFlags.DontSave};
            mesh.vertices=points;mesh.colors=seeds;mesh.uv=corners;mesh.triangles=triangles;
            mesh.bounds=new Bounds(new Vector3(0,3,-4),new Vector3(68,28,68));
            mesh.UploadMeshData(true);
            return mesh;
        }
        void DrawSeasons(float seconds,Vector4 weights,float rain,float snow,float dark,float dt){
            Shader.SetGlobalVector(SeasonVector,weights);
            Shader.SetGlobalVector(WeatherVector,new Vector4(rain,snow,dark,Mathf.Clamp01(rain*.9f+snow*.72f)));
            Shader.SetGlobalFloat(SeasonSeconds,seconds);
        }
        void DisposeLakeSeasons(){
            if(driftObject)Destroy(driftObject);
            if(driftSeeds)Destroy(driftSeeds);
            if(driftPaint)Destroy(driftPaint);
            if(farBank)Destroy(farBank);
            if(farShapes)Destroy(farShapes);
        }
    }
}
