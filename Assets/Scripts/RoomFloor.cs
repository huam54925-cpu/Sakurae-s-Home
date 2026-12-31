using System;
using UnityEngine;

namespace PinkCompanion {
    // Flat-room navigation. Occupancy, support and visibility are baked from the
    // displayed room geometry, never from the actor, the HUD or contact decals.
    [DisallowMultipleComponent]
    public sealed class RoomFloor : MonoBehaviour {
        [Serializable]
        public sealed class Grid {
            public float x0,z0;
            public int width,rows;
            // Ground height in mm, including sole offset. Zero means unsupported.
            public byte[] ground;
            public byte[] allowed;
            // Bottom/top of geometry in each column in cm, for screen picking.
            public byte[] bottom,top;

            public int Cell(float x,float z) {
                int ix=Mathf.FloorToInt((x-x0)*CellsPerMetre);
                int iz=Mathf.FloorToInt((z-z0)*CellsPerMetre);
                return (uint)ix<(uint)width && (uint)iz<(uint)rows ? iz*width+ix : -1;
            }
            public bool Clear(Vector3 a,Vector3 b) {
                int first=Cell(a.x,a.z), last=Cell(b.x,b.z);
                if(first<0 || last<0 || allowed[first]==0 || allowed[last]==0)return false;
                if(first==last)return true;
                // Supercover traversal: even a short diagonal crossing counts.
                int x=first%width,z=first/width, endX=last%width,endZ=last/width;
                float dx=b.x-a.x,dz=b.z-a.z;
                int sx=endX>x?1:-1, sz=endZ>z?1:-1;
                float stepX=dx==0?0:1/(CellsPerMetre*Mathf.Abs(dx));
                float stepZ=dz==0?0:1/(CellsPerMetre*Mathf.Abs(dz));
                float nextX=(x+(sx>0?1:0)-(a.x-x0)*CellsPerMetre)*stepX*sx;
                float nextZ=(z+(sz>0?1:0)-(a.z-z0)*CellsPerMetre)*stepZ*sz;
                while(x!=endX || z!=endZ) {
                    if(x==endX){z+=sz;nextZ+=stepZ;}
                    else if(z==endZ){x+=sx;nextX+=stepX;}
                    else if(Mathf.Abs(nextX-nextZ)<.000001f){
                        if(allowed[z*width+x+sx]==0 || allowed[(z+sz)*width+x]==0)return false;
                        x+=sx;z+=sz;nextX+=stepX;nextZ+=stepZ;
                    } else if(nextX<nextZ){x+=sx;nextX+=stepX;}
                    else{z+=sz;nextZ+=stepZ;}
                    if(allowed[z*width+x]==0)return false;
                }
                return true;
            }
            public bool Obstructed(Camera cam,Ray ray,float toFloor) {
                float fall=-ray.direction.y;
                float visibleTop=cam.orthographic?1.95f:2.53f;
                float start=Mathf.Max(0,(ray.origin.y-visibleTop)/fall);
                float end=toFloor-.001f;
                if(start>=end)return false;
                int steps=Mathf.Max(1,Mathf.CeilToInt((end-start)*120));
                float cutoff=cam.orthographic?0:Shader.GetGlobalFloat(ClearId);
                float front=Vector3.Dot(cam.transform.forward,ray.direction);
                for(int j=0;j<=steps;j++){
                    float t=Mathf.Lerp(start,end,(float)j/steps);
                    Vector3 p=ray.GetPoint(t);
                    int i=Cell(p.x,p.z);
                    if(i<0 || top[i]==0)continue;
                    if(cutoff>0 && t*front+cam.nearClipPlane<cutoff)continue;
                    float cm=p.y*100;
                    if(cm>=bottom[i]-.25f && cm<=top[i]+.25f)return true;
                }
                return false;
            }
        }

        public const int CellsPerMetre=50;
        public const float Clearance=.24f;
        public const float Headroom=1.76f;
        static readonly int ClearId=Shader.PropertyToID("_PinkClear");
        [SerializeField,HideInInspector] Grid sun,bed,level,kitchen,bath,lake;
        CompanionStudio studio;
        Grid Current {
            get {
                if(!studio)return sun;
                if(studio.Lake)return lake;
                if(studio.Bath)return bath;
                if(studio.Kitchen)return kitchen;
                if(studio.Level)return level;
                return studio.Bedroom?bed:sun;
            }
        }
#if UNITY_EDITOR
        public void SetBedroomGrid(Grid grid)=>bed=grid;
        public void SetBaked(Grid sunroom,Grid bedroom,Grid levelRoom=null,Grid kitchenRoom=null,Grid bathroom=null,Grid waterfront=null){
            sun=sunroom;bed=bedroom;level=levelRoom;kitchen=kitchenRoom;bath=bathroom;lake=waterfront;
        }
#endif
        public void Initialize(CompanionStudio roomStudio){
            studio=roomStudio;
            if(!roomStudio || sun==null || bed==null || sun.width<=0 || bed.width<=0 ||
               (roomStudio.lake && (lake==null || lake.width<=0)) ||
               (roomStudio.level && (level==null || level.width<=0)) ||
               (roomStudio.bath && (bath==null || bath.width<=0)) ||
               (roomStudio.kitchen && (kitchen==null || kitchen.width<=0)))
                throw new InvalidOperationException("Missing room floor, regenerate the home scene.");
        }

        public float Height(Vector3 at){
            if(studio&&studio.Park)return .003f;
            Grid grid=Current;
            int cell=grid.Cell(at.x,at.z);
            return cell>=0 && grid.ground[cell]>0 ? grid.ground[cell]*.001f : at.y;
        }
        public bool CanWalk(Vector3 start,Vector3 target,out Vector3 grounded){
            grounded=start;
            if(!studio || float.IsNaN(start.sqrMagnitude) || float.IsNaN(target.sqrMagnitude) ||
               start.sqrMagnitude>400 || target.sqrMagnitude>400 || Mathf.Abs(target.y)>.06f)return false;
            if(studio.Park){grounded=new Vector3(target.x,.003f,target.z);return studio.ParkClear(start,target);}
            Grid grid=Current;
            if(!grid.Clear(start,target))return false;
            grounded=target;grounded.y=Height(target);
            return true;
        }
        public bool Pick(Camera camera,Vector2 screenPoint,Vector3 start,out Vector3 grounded){
            grounded=start;
            if(!camera || !studio || !camera.pixelRect.Contains(screenPoint))return false;
            Ray ray=camera.ScreenPointToRay(screenPoint);
            if(ray.direction.y>=-.005f || ray.origin.y<=.02f)return false;
            float depth=ray.origin.y/-ray.direction.y;
            Grid grid=Current;
            Vector3 hit=ray.GetPoint(depth);
            int cell=grid.Cell(hit.x,hit.z);
            if(cell<0 || grid.ground[cell]==0)return false;
            // Intersect the raised rug surface before testing the straight path.
            depth=(ray.origin.y-grid.ground[cell]*.001f)/-ray.direction.y;
            if(depth<=0 || depth>camera.farClipPlane || grid.Obstructed(camera,ray,depth))return false;
            return CanWalk(start,ray.GetPoint(depth),out grounded);
        }
    }
}
