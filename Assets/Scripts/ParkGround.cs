using UnityEngine;
using System.Collections.Generic;
using PinkPark.Seasons;

namespace PinkCompanion {
    public partial class CompanionStudio {
        public ParkLife ParkSite {get;private set;}
        public bool Park=>ParkSite&&ParkSite.gameObject.activeSelf;
        readonly List<Bounds> parkObstacles=new List<Bounds>();
        readonly List<Vector3> parkNodes=new List<Vector3>();
        void SwitchPark(bool enter){
            if(!enter){if(ParkSite)ParkSite.gameObject.SetActive(false);return;}
            if(ParkSite){ParkSite.gameObject.SetActive(true);return;}
            var prefab=Resources.Load<GameObject>("PinkParkSeasons/Park_Spring");
            ParkSite=Instantiate(prefab).GetComponent<ParkLife>();
            PaintPark();
            foreach(var t in ParkSite.GetComponentsInChildren<Transform>(true))
                if(t.name.StartsWith("Tree_")&&t.childCount>0)trees.Add((t.position,t.GetComponentsInChildren<Renderer>()));
            Physics.SyncTransforms();
            foreach(var box in ParkSite.GetComponentsInChildren<BoxCollider>(true)){
                if(box.name=="COL_Ground"||box.bounds.min.y>2)continue;
                var b=box.bounds;
                b.Expand(new Vector3(.54f,0,.54f));
                parkObstacles.Add(b);
            }
            // Keep walks outside the moving seat and the picnic basket.
            parkObstacles.Add(new Bounds(new Vector3(3.65f,1,-.6f),new Vector3(1.72f,2,3.13f)));
            ArrangePicnic();
            for(int i=0;i<32;i++)parkNodes.Add(ParkSite.Anchor("Run_"+i.ToString("D2")).position);
            foreach(var n in new[]{"Entry_Spawn","Warmup","Dash_Start","Dash_End","Cool_Down","Vend_Queue","Shelter_Entry",
                "Puddle_Start","Puddle_Stop","Jump_Free","Swing_Approach","Picnic_Approach","Cat_View","Bench_Approach",
                "Hop_Start","Hop_Home","Notice_Approach","TrashBin_Approach","Fountain_Approach","Mail_Approach"})
                parkNodes.Add(ParkSite.Anchor(n).position);
            BuildParkSky();
        }
        readonly Dictionary<Material,Material> parkPaint=new Dictionary<Material,Material>();
        void PaintPark(){
            var shader=Resources.Load<Shader>("ParkDay");
            Material Copy(Material m){
                if(m.renderQueue>=3000)return m;
                if(parkPaint.TryGetValue(m,out var copy))return copy;
                var mat=new Material(shader){name=m.name,hideFlags=HideFlags.DontSave};
                mat.SetColor("_BaseColor",m.GetColor("_BaseColor"));
                if(m.GetTexture("_BaseMap"))mat.SetTexture("_BaseMap",m.GetTexture("_BaseMap"));
                parkPaint.Add(m,mat);return mat;
            }
            foreach(var r in ParkSite.GetComponentsInChildren<MeshRenderer>(true)){
                var maps=r.sharedMaterials;
                for(int i=0;i<maps.Length;i++)maps[i]=Copy(maps[i]);
                r.sharedMaterials=maps;
            }
            foreach(var set in ParkSite.surfaces)
                for(int i=0;i<4;i++)set.variants[i]=Copy(set.variants[i]);
        }
        void OnDestroy(){
            DisposeParkSky();
            foreach(var pair in parkPaint)if(pair.Value)Destroy(pair.Value);
            if(ParkSite)Destroy(ParkSite.gameObject);
        }
        public bool ParkClear(Vector3 a,Vector3 b){
            a.y=b.y=0;
            var edge=new Vector2(b.x,Mathf.Max(0,Mathf.Abs(b.z)-4));
            if(edge.sqrMagnitude>6.73f*6.73f)return false;
            float len=Vector3.Distance(a,b);
            foreach(var bounds in parkObstacles){
                a.y=b.y=bounds.center.y;
                if(bounds.Contains(b)||bounds.Contains(a))return false;
                if(len>.001f&&bounds.IntersectRay(new Ray(a,b-a),out var d)&&d<=len)return false;
            }
            return true;
        }
        // Plan only on a new request. The normal home walk controller handles each straight segment.
        internal bool RoutePark(Vector3 a,Vector3 b,Queue<Vector3> result){
            result.Clear();
            if(ParkClear(a,b)){result.Enqueue(b);return true;}
            var points=new List<Vector3>(parkNodes){a,b};
            int n=points.Count;
            var cost=new float[n];var via=new int[n];var done=new bool[n];
            for(int i=0;i<n;i++){cost[i]=float.PositiveInfinity;via[i]=-1;}
            cost[n-2]=0;
            for(int step=0;step<n;step++){
                int j=-1;
                for(int i=0;i<n;i++)if(!done[i]&&(j<0||cost[i]<cost[j]))j=i;
                if(j<0||float.IsInfinity(cost[j])||j==n-1)break;
                done[j]=true;
                for(int k=0;k<n;k++){
                    if(done[k])continue;
                    float c=cost[j]+Vector3.Distance(points[j],points[k])+.25f;
                    if(c>=cost[k]||!ParkClear(points[j],points[k]))continue;
                    cost[k]=c;via[k]=j;
                }
            }
            if(via[n-1]<0)return false;
            var back=new Stack<Vector3>();
            for(int j=n-1;j!=n-2;j=via[j])back.Push(points[j]);
            foreach(var dest in back)result.Enqueue(dest);
            return true;
        }
        readonly List<(Vector3 center,Renderer[] parts)> trees=new List<(Vector3,Renderer[])>();
        // A branch can overhang the track even when the trunk collider is off camera.
        void FrameTrees(Vector3 target,Vector3 toEye,float range){
            toEye.y=0;
            range*=toEye.magnitude;
            toEye.Normalize();
            foreach(var tree in trees){
                var d=tree.center-target;
                float depth=Vector3.Dot(d,toEye);
                float distance=Mathf.Abs(d.x*toEye.z-d.z*toEye.x);
                bool hide=depth>.45f&&depth<range+1.65f&&distance<1.85f;
                foreach(var r in tree.parts)if(r.forceRenderingOff!=hide)r.forceRenderingOff=hide;
            }
        }
        void ParkView(Vector3 target,Quaternion rotation,float height,float aspect){
            var dir=rotation*Vector3.back;
            float range=height*1.15f;
            foreach(var obstacle in parkObstacles){
                var b=obstacle;
                if(b.size.y<.7f)continue;
                b.Expand(new Vector3(-.36f,.03f,-.36f));
                if(b.size.x<=0||b.size.z<=0||b.Contains(target))continue;
                if(b.IntersectRay(new Ray(target,dir),out float d)&&d>.25f&&d<range)
                    range=Mathf.Min(range,Mathf.Max(d-.06f,height*.46f));
            }
            if(dir.y<0)range=Mathf.Min(range,Mathf.Max(.4f,(target.y-.2f)/-dir.y));
            FrameTrees(target,dir,range);
            lens.transform.SetPositionAndRotation(target+dir*range,rotation);
            lens.backgroundColor=Color.Lerp(new Color(.85f,.91f,1),new Color(1,.83f,.91f),.45f);
            Shader.SetGlobalFloat(Clear,0);
            float n=lens.nearClipPlane,h=height*n/range,w=h*aspect;
            lens.projectionMatrix=Matrix4x4.Frustum(-w*.5f,w*.5f,-h*.58f,h*.42f,n,lens.farClipPlane);
        }
    }
}