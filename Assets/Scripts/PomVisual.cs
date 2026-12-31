using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PinkCompanion {
    // One static mesh for the whole toy. Local -Z faces the camera. The contact
    // solver controls the root transform, including squash and rebound.
    [DisallowMultipleComponent]
    public sealed class PomVisual : MonoBehaviour {
        static readonly int Surface=Shader.PropertyToID("_PomSurface");
        static readonly int Flow=Shader.PropertyToID("_PomFlow");
        static readonly int Mood = Shader.PropertyToID("_PomMood");
        Mesh plush;
        MeshRenderer display;
        MaterialPropertyBlock block;

        public void Init(Material material){
            if(!TryGetComponent(out MeshFilter holder))holder=gameObject.AddComponent<MeshFilter>();
            if(!TryGetComponent(out display))display=gameObject.AddComponent<MeshRenderer>();
            if(!plush)plush=BuildPlush();
            holder.sharedMesh=plush;
            display.sharedMaterial=material;
            display.receiveShadows=false;
            display.shadowCastingMode=ShadowCastingMode.Off;
            display.lightProbeUsage=LightProbeUsage.Off;
            display.reflectionProbeUsage=ReflectionProbeUsage.Off;
            display.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            if(block==null)block=new MaterialPropertyBlock();
            Pose(0,0,0);
        }

        public void Pose(float compression,float tiltDegrees,float clock,Vector3 axis=default,float squash=0,Vector3 slip=default){
            if(!display)return;
            float push=Mathf.Clamp01(compression);
            float phase=Mathf.Repeat(clock+1.91f,4.15f);
            float blink=1-Mathf.SmoothStep(0,1,Mathf.Abs(phase-.12f)/.098f);
            float squint=Mathf.Max(blink,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.20f,.61f,push)));
            float drift=.012f*Mathf.Sin(4.8f*clock)-.035f*Mathf.Clamp(tiltDegrees/24,-1,1);
            block.SetVector(Mood,new Vector4(push,squint,drift,.012f*Mathf.Cos(5.4f*clock)));
            block.SetVector(Surface,new Vector4(axis.x,axis.y,axis.z,squash));
            block.SetVector(Flow,slip);
            display.SetPropertyBlock(block);
        }

        void OnDestroy(){
            if(!plush)return;
            if(Application.isPlaying)Destroy(plush);else DestroyImmediate(plush);
        }

        static Mesh BuildPlush(){
            const float core=.887f;
            const int around=32,bands=18,strands=1960;
            var pos=new List<Vector3>(10500);
            var shade=new List<Color32>(10500);
            var motion=new List<Vector2>(10500);
            var tris=new List<int>(22000);
            var rng=new System.Random(30317);
            float Rand()=>(float)rng.NextDouble();
            int Put(Vector3 v,Color color,float tip=0,float lean=0){
                pos.Add(v);shade.Add(color);motion.Add(new Vector2(tip,lean));
                return pos.Count-1;
            }
            void Tri(int a,int b,int c){tris.Add(a);tris.Add(b);tris.Add(c);}
            // A cool lower hemisphere, creamy crown and a warm patch behind the eyes.
            var light=new Vector3(-.42f,.75f,-.51f).normalized;
            var deep=new Color(.712f,.185f,.392f);
            var rose=new Color(1f,.571f,.745f);
            var cream=new Color(1f,.92f,.91f);
            Color Base(Vector3 n){
                float lit=.5f+.5f*Vector3.Dot(n,light);
                Color color=Color.Lerp(deep,rose,lit*1.38f);
                color=Color.Lerp(color,cream,Mathf.Pow(lit,3.5f)*.72f);
                float patch=Mathf.Clamp01((-n.z-.58f)*2.38f);
                return Color.Lerp(color,cream,patch*patch*.66f);
            }
            for(int i=0;i<=bands;i++){
                float a=i*Mathf.PI/bands;
                for(int j=0;j<around;j++){
                    float b=j*2*Mathf.PI/around;
                    var n=new Vector3(Mathf.Sin(a)*Mathf.Cos(b),Mathf.Cos(a),Mathf.Sin(a)*Mathf.Sin(b));
                    int k=Put(n*core,Base(n));
                    if(i==0)continue;
                    int next=i*around+(j+1)%around;
                    if(i>1)Tri(k-around,next-around,k);
                    if(i<bands)Tri(next-around,next,k);
                }
            }
            // Fibonacci directions avoid visible rows of fur. Wider locks form
            // the nap beneath the finer fibres. Each tip can move independently.
            for(int i=0;i<strands;i++){
                float z=1-2*(i+.5f)/strands;
                float r=Mathf.Sqrt(1-z*z),a=i*2.39996323f+.043f*(Rand()-.5f);
                var radial=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                var normal=radial*r+z*Vector3.forward;
                var axis=new Vector3(-radial.y,radial.x,0);
                var across=Vector3.Cross(normal,axis);
                float twist=(Rand()-.5f)*1.75f;
                var widthAxis=Mathf.Cos(twist)*axis+Mathf.Sin(twist)*across;
                float clump=Mathf.Sin(normal.x*14+normal.y*5)*Mathf.Sin(normal.z*9-normal.y*11);
                bool fine=i%3!=0;
                float width=fine?.010f+.016f*Rand():.029f+.024f*Rand();
                float trim=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.93f,-.68f,z));
                float length=(fine?.071f+.071f*Rand():.065f+.046f*Rand())*(.29f+.71f*trim);
                var sweep=(axis*(.029f*clump+.055f*(Rand()-.38f))+across*(.047f*(Rand()-.5f))
                    +Vector3.ProjectOnPlane(Vector3.down,normal)*.035f)*(.21f+.79f*trim);
                var basePoint=normal*(core-.012f);
                var midPoint=normal*(core+length*.47f)+sweep*.28f;
                var endPoint=normal*(core+length)+sweep;
                float sway=.28f+.72f*trim;
                Color baseTint=Base(normal);
                var root=baseTint*(.80f+.1f*Rand());
                var middle=baseTint*(.913f+.133f*Rand());
                var tip=Color.Lerp(baseTint,cream,(.08f+.26f*Rand())*(.36f+.64f*trim));
                Vector3 w=width*widthAxis;
                int v=Put(basePoint-w,root);
                Put(basePoint+w,root);
                Put(midPoint-w*.59f,middle,.29f*sway,clump);
                Put(midPoint+w*.59f,middle,.29f*sway,clump);
                Put(endPoint,tip,sway,clump);
                Tri(v,v+1,v+2);Tri(v+1,v+3,v+2);Tri(v+2,v+3,v+4);
            }
            var mesh=new Mesh{name="Rose pom · fleece",hideFlags=HideFlags.DontSave};
            mesh.SetVertices(pos);mesh.SetColors(shade);mesh.SetUVs(0,motion);
            mesh.SetTriangles(tris,0,false);
            mesh.bounds=new Bounds(Vector3.zero,Vector3.one*2.9f);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
