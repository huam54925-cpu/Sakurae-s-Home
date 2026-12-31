#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using GridMap = PinkCompanion.RoomFloor.Grid;

namespace PinkCompanion.EditorTools {
    public static class RoomFloorBake {
        const int Scale=RoomFloor.CellsPerMetre;
        const float Size=1f/Scale;
        const float StepOver=.022f; // All actual carpet edges are below 16 mm.
        const float TopLimit=2.54f;
        const float FloorBottom=-.009f;
        const float Headroom=RoomFloor.Headroom;

        sealed class Raster {
            readonly GridMap g;
            readonly bool bedroom,level;
            readonly Vector3 levelMin,levelMax,preset;
            readonly Vector3[] temp=new Vector3[12], poly=new Vector3[12];
            readonly byte[] solid;
            readonly Vector2 axisX=new Vector2(.475f,-.8799858f),axisZ=new Vector2(-.8799858f,-.475f);
            public Raster(bool bedroom){
                this.bedroom=bedroom;
                preset=bedroom ? new Vector3(-1.34f,0,-.76f) : CharacterCompanionController.WindowSpot;
                g=bedroom ? new GridMap{x0=-3.1f,z0=-4.4f,width=370,rows=375} :
                    new GridMap{x0=-3f,z0=-2.5f,width=300,rows=390};
                solid=Allocate(g);
            }
            // Level geometry may contain adjacent rooms. Do not use the model's
            // combined bounds as the walkable region or infer a floor from them.
            public Raster(Bounds room,Vector3 levelSpot){
                level=true;
                levelMin=room.min;levelMax=room.max;preset=levelSpot;
                if(!(room.size.x>0 && room.size.z>0 && room.size.x<=40 && room.size.z<=40 &&
                    Interior(0,0) && Interior(preset.x,preset.z) && Mathf.Abs(preset.y)<=.06f &&
                    preset.sqrMagnitude<=400))
                    throw new Exception($"Level bounds must contain home and preset in metres. bounds={room}, preset={preset}");
                // Include an outside border for the clearance pass and wall
                // occlusion tests. Keep grid edges aligned to world centimetres.
                int border=Mathf.CeilToInt(RoomFloor.Clearance*Scale)+1;
                int x0=Mathf.FloorToInt(levelMin.x*Scale)-border;
                int z0=Mathf.FloorToInt(levelMin.z*Scale)-border;
                g=new GridMap{x0=x0*Size,z0=z0*Size,
                    width=Mathf.CeilToInt(levelMax.x*Scale)+border-x0,
                    rows=Mathf.CeilToInt(levelMax.z*Scale)+border-z0};
                solid=Allocate(g);
            }
            static byte[] Allocate(GridMap g){
                int n=g.width*g.rows;
                g.allowed=new byte[n];g.ground=new byte[n];g.bottom=new byte[n];g.top=new byte[n];
                Array.Fill(g.bottom,(byte)255);
                return new byte[n];
            }

            // Clip each triangle to the cell in XZ. The remaining polygon's
            // vertical extents retain tabletops, slim posts and door frames.
            static int Slice(Vector3[] src,Vector3[] dst,int count,int axis,float value,bool lower){
                if(count==0)return 0;
                int outCount=0;
                Vector3 prev=src[count-1];
                bool prevIn=lower ? prev[axis]>=value : prev[axis]<=value;
                for(int k=0;k<count;k++){
                    var v=src[k];
                    bool inside=lower ? v[axis]>=value : v[axis]<=value;
                    if(inside!=prevIn)dst[outCount++]=Vector3.LerpUnclamped(prev,v,(value-prev[axis])/(v[axis]-prev[axis]));
                    if(inside)dst[outCount++]=v;
                    prev=v;prevIn=inside;
                }
                return outCount;
            }
            void Triangle(Vector3 a,Vector3 b,Vector3 c){
                float lo=Mathf.Min(a.y,Mathf.Min(b.y,c.y)),hi=Mathf.Max(a.y,Mathf.Max(b.y,c.y));
                if(lo>TopLimit || hi<FloorBottom)return;
                bool support=false;
                if(hi<=StepOver){
                    if(lo<FloorBottom)return;
                    Vector3 n=Vector3.Cross(b-a,c-a);
                    if(n.y*n.y<.6f*n.sqrMagnitude || n.sqrMagnitude<1e-20f)return;
                    support=true;
                }
                int left=Mathf.Max(0,Mathf.FloorToInt((Mathf.Min(a.x,Mathf.Min(b.x,c.x))-g.x0)*Scale));
                int right=Mathf.Min(g.width-1,Mathf.FloorToInt((Mathf.Max(a.x,Mathf.Max(b.x,c.x))-g.x0)*Scale));
                int back=Mathf.Max(0,Mathf.FloorToInt((Mathf.Min(a.z,Mathf.Min(b.z,c.z))-g.z0)*Scale));
                int front=Mathf.Min(g.rows-1,Mathf.FloorToInt((Mathf.Max(a.z,Mathf.Max(b.z,c.z))-g.z0)*Scale));
                for(int z=back;z<=front;z++){
                    float z0=g.z0+z*Size;
                    for(int x=left;x<=right;x++){
                        float x0=g.x0+x*Size;
                        poly[0]=a;poly[1]=b;poly[2]=c;
                        int n=Slice(poly,temp,3,0,x0,true);
                        n=Slice(temp,poly,n,0,x0+Size,false);
                        n=Slice(poly,temp,n,2,z0,true);
                        n=Slice(temp,poly,n,2,z0+Size,false);
                        if(n==0)continue;
                        float y0=poly[0].y,y1=y0;
                        for(int j=1;j<n;j++){
                            y0=Mathf.Min(y0,poly[j].y);
                            y1=Mathf.Max(y1,poly[j].y);
                        }
                        int i=z*g.width+x;
                        if(support){
                            int mm=Mathf.RoundToInt(y1*1000);
                            // The wood surface is at -1mm and the rug at 13mm.
                            mm=bedroom||level ? Mathf.Max(0,mm)+2 : Mathf.Max(3,mm+3);
                            if(mm>g.ground[i])g.ground[i]=(byte)mm;
                        }else if(y1>StepOver && y0<=TopLimit){
                            int bottom=Mathf.Max(0,Mathf.FloorToInt(y0*100));
                            int top=Mathf.Min(255,Mathf.CeilToInt(y1*100));
                            if(bottom<g.bottom[i])g.bottom[i]=(byte)bottom;
                            if(top>g.top[i])g.top[i]=(byte)top;
                            if(y0<=Headroom+.022f)solid[i]=1;
                        }
                    }
                }
            }
            bool Interior(float x,float z){
                if(level)return x>levelMin.x && x<levelMax.x && z>levelMin.z && z<levelMax.z;
                if(!bedroom) return Mathf.Abs(x)<2.86f && z> -2.33f && z<5.09f;
                Vector2 p=new Vector2(x,z);
                float u=Vector2.Dot(p,axisX),v=Vector2.Dot(p,axisZ);
                return u> -1.77f && u<3.54f && v> -2.75f && v<2.34f;
            }
            static bool VisiblePart(MeshFilter mf,Transform root){
                // The entire level is normally hidden during the bake.
                // Ignore only disabled renderers and inactive child variants.
                if(!mf.TryGetComponent<MeshRenderer>(out var r)||!r.enabled)return false;
                for(var t=mf.transform;t!=root;t=t.parent)if(!t.gameObject.activeSelf)return false;
                return true;
            }
            int HomeRegion(int[] queue){
                int home=g.Cell(0,0);
                if(home<0 || g.allowed[home]==0)return 0;
                // The padded exterior is always blocked. Reuse the completed
                // difference buffer for a four-connected flood from the spawn.
                int size=0;
                void Visit(int i){
                    if(g.allowed[i]!=1)return;
                    g.allowed[i]=2;queue[size++]=i;
                }
                Visit(home);
                for(int k=0;k<size;k++){
                    int i=queue[k];
                    Visit(i-1);Visit(i+1);Visit(i-g.width);Visit(i+g.width);
                }
                for(int i=0;i<g.allowed.Length;i++)g.allowed[i]=(byte)(g.allowed[i]==2 ? 1 : 0);
                return size;
            }
            string Status(Vector3 p){
                int i=g.Cell(p.x,p.z);
                if(i<0)return "outside";
                return $"{p} floor={g.ground[i]}mm, obstacle={g.bottom[i]}..{g.top[i]}cm, clear={g.allowed[i]}";
            }
            public GridMap Generate(GameObject room){
                int faceCount=0;
                foreach(var mf in room.GetComponentsInChildren<MeshFilter>(true)){
                    if(!mf.sharedMesh || (level&&!VisiblePart(mf,room.transform)))continue;
                    var mesh=mf.sharedMesh;
                    var vertices=mesh.vertices;
                    var indices=mesh.triangles;
                    Matrix4x4 world=mf.transform.localToWorldMatrix;
                    for(int i=0;i<vertices.Length;i++)vertices[i]=world.MultiplyPoint3x4(vertices[i]);
                    faceCount+=indices.Length/3;
                    for(int i=0;i<indices.Length;i+=3)
                        Triangle(vertices[indices[i]],vertices[indices[i+1]],vertices[indices[i+2]]);
                }

                // Dilate all unsupported and occupied cells by the dressed actor's radius.
                // A difference array makes this a row scan rather than stamping disks.
                var diff=new int[g.width*g.rows];
                int radius=Mathf.CeilToInt(RoomFloor.Clearance*Scale);
                int[] span=new int[2*radius+1];
                for(int j=-radius;j<=radius;j++)
                    span[j+radius]=Mathf.CeilToInt(Mathf.Sqrt(radius*radius-j*j));
                for(int z=0;z<g.rows;z++)for(int x=0;x<g.width;x++){
                    int i=z*g.width+x;
                    if(solid[i]==0 && g.ground[i]!=0 && Interior(g.x0+(x+.5f)*Size,g.z0+(z+.5f)*Size))continue;
                    for(int dz=-radius;dz<=radius;dz++){
                        if(z+dz<0 || z+dz>=g.rows)continue;
                        int dx=span[radius+dz],offset=(z+dz)*g.width;
                        diff[offset+Mathf.Max(x-dx,0)]++;
                        if(x+dx+1<g.width)diff[offset+x+dx+1]--;
                    }
                }
                int allowed=0;
                for(int z=0;z<g.rows;z++){
                    int n=0;
                    for(int x=0;x<g.width;x++){
                        int i=z*g.width+x;
                        n+=diff[i];
                        if(n==0){g.allowed[i]=1;allowed++;}
                    }
                }
                Vector3 origin=Vector3.zero;
                if(level)allowed=HomeRegion(diff);
                bool route=g.Clear(origin,preset);
                Debug.Log($"FLOOR {room.name} faces={faceCount}, clear={allowed*Size*Size:F2}m2, preset={route}, home={Status(origin)}, target={Status(preset)}");
                if(!route || (!level && allowed<1000))
                    throw new Exception($"Room floor validation failed: {room.name}, home={Status(origin)}, target={Status(preset)}");
                return g;
            }
        }
        // Dimensions inset from the edges of the dock in LakeImport. Water has no support.
        static GridMap LakeFloor(){
            var map=new GridMap{x0=-3,z0=-7,width=300,rows=450};
            int n=map.width*map.rows;
            map.allowed=new byte[n];map.ground=new byte[n];map.top=new byte[n];map.bottom=new byte[n];
            for(int i=0;i<n;i++){
                float x=map.x0+(i%map.width+.5f)/Scale,z=map.z0+(i/map.width+.5f)/Scale;
                bool deck=Mathf.Abs(x)<=2.64f&&z>=-1.7f&&z<=1.72f;
                bool pier=Mathf.Abs(x)<=.54f&&z>=-6.7f&&z<=-1.5f;
                if(!deck&&!pier)continue;
                map.ground[i]=2;
                float d=(x+2.30f)*(x+2.30f)+(z+.85f)*(z+.85f);
                if(d<.24f){if(d<.052f)map.top[i]=76;continue;}
                map.allowed[i]=1;
            }
            if(!map.Clear(Vector3.zero,CompanionStudio.LakeSpot))throw new Exception("Lake dock route");
            return map;
        }
        public static void RefreshBedroom(){
            var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/PinkCompanionMain.unity");
            var ui=UnityEngine.Object.FindAnyObjectByType<CompanionUI>();
            var floor=ui.controller.floor;
            var bed=new Raster(true).Generate(ui.controller.studio.bedroom);
            FurnitureLifeBake.ReserveWardrobe(bed);
            floor.SetBedroomGrid(bed);EditorUtility.SetDirty(floor);
            if(!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene))throw new Exception("Bedroom grid save failed");
            Debug.Log("Bedroom floor refreshed");
        }
        public static void Build(RoomFloor floor,CompanionStudio studio){
            var sun=new Raster(false).Generate(studio.sunroom);
            var bed=new Raster(true).Generate(studio.bedroom);
            var level=studio.level ? new Raster(studio.levelBounds,studio.levelSpot).Generate(studio.level) : null;
            var kitchen=studio.kitchen ? new Raster(studio.kitchenBounds,studio.kitchenSpot).Generate(studio.kitchen) : null;
            var bath=new Raster(studio.bathBounds,studio.bathSpot).Generate(studio.bath);
            FurnitureLifeBake.Build(studio,bed,kitchen);
            // Use the visible opaque geometry for line-of-sight tests, including door motion.
            // Layer 9 is independent from the orbit camera's distance limiter on layer 8.
            foreach(var room in new[]{studio.level,studio.kitchen,studio.bath}){
                foreach(var part in room.GetComponentsInChildren<MeshFilter>(true)){
                    if(!part.sharedMesh||part.name.ToLowerInvariant().Contains("glass")||part.GetComponent<Collider>())continue;
                    var paint=part.GetComponent<Renderer>().sharedMaterial;
                    if(paint&&paint.HasProperty("_Mask")&&paint.GetFloat("_Mask")>.5f)continue;
                    part.gameObject.layer=9;
                    part.gameObject.AddComponent<MeshCollider>().sharedMesh=part.sharedMesh;
                }
            }
            floor.SetBaked(sun,bed,level,kitchen,bath,LakeFloor());
            floor.Initialize(studio);
            EditorUtility.SetDirty(floor);
        }
    }
}
#endif
