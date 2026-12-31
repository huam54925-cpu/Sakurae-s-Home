using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PinkCompanion {
    public partial class CompanionStudio {
        Material parkSky,parkGarden;
        Mesh parkRim;
        Texture2D parkClouds;

        // Reuse the lake's sky cube, never its material. Both views (including
        // free flight) use the same camera with an asymmetric projection.
        void BuildParkSky(){
            var source=lake.transform.Find("Sky").GetComponent<MeshFilter>().sharedMesh;
            parkClouds=CloudBank();
            parkSky=new Material(Resources.Load<Shader>("ParkSky")){hideFlags=HideFlags.DontSave};
            parkSky.SetTexture("_Clouds",parkClouds);
            parkGarden=new Material(Resources.Load<Shader>("ParkGarden")){hideFlags=HideFlags.DontSave};
            parkRim=new Garden().Create();
            void Set(string label,Mesh mesh,Material paint){
                var obj=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer)){hideFlags=HideFlags.DontSave};
                obj.transform.SetParent(ParkSite.transform,false);
                obj.GetComponent<MeshFilter>().sharedMesh=mesh;
                var r=obj.GetComponent<MeshRenderer>();
                r.sharedMaterial=paint;
                r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
                r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
                r.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            }
            Set("Park sky",source,parkSky);
            Set("Hills and flower borders",parkRim,parkGarden);
        }
        void DisposeParkSky(){
            if(parkSky)Destroy(parkSky);
            if(parkGarden)Destroy(parkGarden);
            if(parkClouds)Destroy(parkClouds);
            if(parkRim)Destroy(parkRim);
        }

        // Form overlapping billows once, with a soft underside and a sunlit rim.
        // R is coverage, G is light and B holds the long, high-altitude streaks.
        static Texture2D CloudBank(){
            const int width=2048,height=256;
            var pixels=new Color32[width*height];
            var rng=new System.Random(2731);
            float Pick(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
            void Puff(float cx,float cy,float rx,float ry,float baseY,bool streak=false){
                for(int y=Mathf.Max(0,(int)(cy-ry));y<=cy+ry&&y<height;y++){
                    float dy=(y-cy)/ry;
                    float under=Mathf.SmoothStep(0,1,(y-baseY+3)/7);
                    for(int x=(int)(cx-rx);x<=cx+rx;x++){
                        float dx=(x-cx)/rx;
                        float edge=1-dx*dx-dy*dy;
                        if(edge<=0)continue;
                        int j=(x&(width-1))+y*width;
                        float alpha=Mathf.Clamp01(edge*ry*.57f);
                        if(streak){
                            pixels[j].b=(byte)Mathf.Max(pixels[j].b,240*alpha*edge);
                            continue;
                        }
                        float light=Mathf.Clamp01(.56f+.42f*dy-.12f*dx+.22f*(1-edge));
                        pixels[j].r=(byte)Mathf.Max(pixels[j].r,255*alpha*under);
                        pixels[j].g=(byte)Mathf.Max(pixels[j].g,255*light*under*Mathf.Min(1,alpha*2));
                    }
                }
            }
            for(int k=0;k<32;k++){
                float x=width*(k+Pick(-.32f,.32f))/32;
                float y=k%2==0?Pick(43,83):Pick(94,161);
                float size=Pick(.42f,.83f);
                Puff(x,y+6*size,61*size,9*size,y);
                for(int p=-3;p<=3;p++){
                    float r=(4-Mathf.Abs(p))*Pick(3.6f,7.8f)*size+3;
                    Puff(x+(p*16+Pick(-5,5))*size,y+.54f*r+2,r*Pick(.88f,1.29f),r,y);
                }
                for(int j=0;j<4;j++)
                    Puff(x+Pick(-99,99),y+Pick(-13,50),Pick(16,64),Pick(1.5f,3.9f),0,true);
            }
            var map=new Texture2D(width,height,TextureFormat.RGBA32,true,true){
                name="Park cloud relief",wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp,
                filterMode=FilterMode.Bilinear,hideFlags=HideFlags.DontSave};
            map.SetPixels32(pixels);map.Apply(true,true);
            return map;
        }

        // A single non-colliding mesh. The four vertex channels select leaves,
        // blossom, garden flowers and distant slopes in the seasonal shader.
        sealed class Garden {
            readonly List<Vector3> points=new List<Vector3>();
            readonly List<Color> colors=new List<Color>();
            readonly List<Vector2> data=new List<Vector2>();
            readonly List<int> triangles=new List<int>();
            readonly System.Random random=new System.Random(4608);
            float Pick(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
            static Vector3 Radial(float a)=>new Vector3(Mathf.Sin(a),0,-Mathf.Cos(a));
            static readonly Color Leaf=new Color(1,0,0,0),Petal=new Color(0,1,0,0),
                Flower=new Color(0,0,1,0),Hill=new Color(0,0,0,1);
            int Point(Vector3 p,Color c,float haze,float stem=0){
                points.Add(p);colors.Add(c);data.Add(new Vector2(haze,stem));
                return points.Count-1;
            }
            void Face(int a,int b,int c){
                triangles.Add(a);triangles.Add(b);triangles.Add(c);
            }
            // Each ring is closed explicitly. The inner edge sits underneath
            // the outer lawn and the outermost peaks fade into the sky.
            void Ridge(float distance,float height,float width,float haze,int layer){
                const int slices=96;
                int start=points.Count;
                for(int i=0;i<slices;i++){
                    float a=2*Mathf.PI*i/slices;
                    float roll=.8f+.21f*Mathf.Sin(4*a+layer*2)+.16f*Mathf.Sin(7*a-layer)+.095f*Mathf.Cos(13*a+layer);
                    float h=height*(roll+Pick(-.05f,.05f));
                    Vector3 ray=Radial(a);
                    var c=Color.Lerp(Leaf,Hill,layer==0?.33f:layer==1?.77f:1);
                    Point(ray*(distance-width)-Vector3.up*.13f,c*.98f,haze*.91f);
                    Point(ray*(distance-width*Pick(.38f,.55f))+Vector3.up*h*.55f,c*Pick(.90f,1.02f),haze);
                    Point(ray*distance+Vector3.up*h,c*1.07f,haze+.035f);
                    Point(ray*(distance+4)-Vector3.up*.16f,c,haze);
                }
                for(int i=0;i<slices;i++){
                    int a=start+i*4,b=start+(i+1)%slices*4;
                    for(int j=0;j<3;j++){
                        Face(a+j,b+j,a+j+1);Face(b+j,b+j+1,a+j+1);
                    }
                }
            }
            // Low, irregular crowns in groups, with gaps to see the hills.
            void Crown(Vector3 center,float r,Color c,float haze){
                const int sides=7;
                int tip=Point(center+Vector3.up*r*.74f,c*1.10f,haze);
                int bottom=Point(center-Vector3.up*r*.79f,c*.82f,haze);
                float spin=Pick(0,6.28f);
                for(int i=0;i<sides;i++){
                    float a=spin+i*2*Mathf.PI/sides;
                    Point(center+(Radial(a)*Pick(.65f,.93f)+Vector3.up*Pick(.32f,.57f))*r,c*Pick(.98f,1.07f),haze);
                    Point(center+(Radial(a+.43f)*Pick(.78f,1.11f)-Vector3.up*Pick(.12f,.37f))*r,c*Pick(.77f,.93f),haze);
                }
                for(int i=0;i<sides;i++){
                    int p=bottom+1+2*i,q=bottom+1+2*((i+1)%sides);
                    Face(tip,p,q);Face(p,q,p+1);Face(q,q+1,p+1);Face(bottom,p+1,q+1);
                }
            }
            void Tree(Vector3 root,float r,Color c,float haze){
                float height=r*Pick(1.14f,1.85f);
                var bark=Color.Lerp(Leaf,Petal,.49f)*.53f;
                int start=points.Count;
                for(int i=0;i<5;i++){
                    var side=Radial(i*1.256637f)*.088f*r;
                    Point(root+side-Vector3.up*.08f,bark,haze);
                    Point(root+side*.59f+Vector3.up*height,bark,haze);
                }
                for(int i=0;i<5;i++){
                    int a=start+2*i,b=start+2*((i+1)%5);
                    Face(a,b,a+1);Face(a+1,b,b+1);
                }
                var top=root+Vector3.up*height;
                Crown(top,r,c,haze);
                Crown(top+new Vector3(.57f,-.23f,.08f)*r,r*.59f,c*.96f,haze);
                Crown(top+new Vector3(-.61f,-.11f,-.12f)*r,r*.62f,c*1.02f,haze);
            }
            void Grove(){
                // Keep the existing houses and the south walk open. Scatter
                // small copses at different depths to leave gaps in the canopy.
                for(int i=0;i<63;i++){
                    float a=2*Mathf.PI*i/63;
                    float distance=Pick(21.4f,25.5f);
                    float size=Pick(.78f,1.53f);
                    for(int j=0;j<3;j++){
                        var c=Color.Lerp(Leaf,Petal,Pick(0,1)>.65f?Pick(.62f,1):0);
                        float r=size*Pick(.77f,1.17f);
                        var root=Radial(a+.041f*j+Pick(-.012f,.012f))*(distance-1.85f*j);
                        if(root.z<-12&&Mathf.Abs(root.x)<14)root*=1.18f;
                        if(root.z>12&&Mathf.Abs(root.x)<2.75f)continue;
                        if(j==0||j==1&&i%3==0)Tree(root,r*(i%4==0?1.24f:1f),c,.28f);
                        else Crown(root+Vector3.up*r*.23f,r*.72f,c,.17f);
                    }
                }
            }
            void Border(Vector3 center,Vector3 along,float spacing){
                var front=Vector3.Cross(along,Vector3.up);
                if(Vector3.Dot(front,center)>0)front=-front;
                for(int i=0;i<18;i++){
                    var root=center+along*Pick(-spacing,spacing)+front*Pick(-.16f,.16f);
                    float h=Pick(.115f,.285f),r=Pick(.035f,.063f);
                    float spin=Pick(0,6.28f);
                    var stem=root+Vector3.up*h+along*Pick(-.045f,.045f);
                    var green=Leaf*Pick(.68f,1.0f);
                    int l=Point(root-.009f*along,green,0),k=Point(root+.009f*along,green,0);
                    int top=Point(stem,green,0,1);
                    Face(l,k,top);
                    for(int side=-1;side<=1;side+=2){
                        int end=Point(root+side*along*.088f+Vector3.up*h*.61f+front*.032f,Leaf,0,.49f);
                        int mid=Point(root+side*along*.034f+Vector3.up*.031f,green,0,.2f);
                        Face(l,end,mid);Face(l,end,Point(root+Vector3.up*h*.39f+front*.007f,Leaf*.94f,0,.36f));
                    }
                    var normal=(front*Pick(.26f,1.25f)+Vector3.up+along*Pick(-.63f,.63f)).normalized;
                    var right=Vector3.Cross(normal,Vector3.up).normalized;
                    var up=Vector3.Cross(right,normal);
                    Vector3 Edge(float a)=>r*(right*Mathf.Cos(a)+up*Mathf.Sin(a));
                    bool cream=i%3==0;
                    float tone=Pick(.93f,1.09f);
                    int centre=Point(stem+normal*r*.27f,Flower,0,1);
                    for(int p=0;p<5;p++){
                        float a=spin+p*1.256637f;
                        int b=Point(stem+Edge(a-.5f)*.4f,Flower*.88f,cream?-.92f:0,1);
                        int c=Point(stem+Edge(a+.5f)*.4f,Flower*.88f,cream?-.92f:0,1);
                        int d=Point(stem+Edge(a-.32f)*.96f+normal*.013f,Flower*tone,cream?-1:0,1);
                        int e=Point(stem+Edge(a+.32f)*.96f+normal*.013f,Flower*tone,cream?-1:0,1);
                        Face(centre,b,c);Face(b,d,e);Face(e,b,c);
                    }
                }
            }
            void GateWalk(){
                // Carry the entrance paving into the trees without extending the walkable area.
                int first=points.Count;
                for(int j=0;j<=16;j++){
                    float t=j/16f;
                    float x=1.65f*(1-Mathf.Cos(t*4.7f));
                    float halfWidth=Mathf.Lerp(1.75f,1.03f,Mathf.SmoothStep(0,1,t*3));
                    float z=12.48f+12.2f*t;
                    float y=.002f+.008f*t;
                    Point(new Vector3(-12,y-.004f,z),Leaf*1.07f,.12f);
                    Point(new Vector3(x-halfWidth,y,z),Leaf*1.05f,.12f);
                    Point(new Vector3(x-halfWidth,y,z),Flower,-.885f);
                    Point(new Vector3(x+halfWidth,y,z),Flower,-.885f);
                    Point(new Vector3(x+halfWidth,y,z),Leaf*1.05f,.12f);
                    Point(new Vector3(12,y-.004f,z),Leaf*1.07f,.12f);
                    if(j==0)continue;
                    for(int i=0;i<6;i+=2){
                        int a=first+(j-1)*6+i;
                        Face(a,a+6,a+1);Face(a+1,a+6,a+7);
                    }
                }
                foreach(int side in new[]{-1,1}){
                    Border(new Vector3(2.08f*side,0,13.35f),Vector3.forward,.60f);
                    Border(new Vector3(1.98f*side+.58f,0,14.88f),Vector3.forward,.60f);
                    Tree(new Vector3(3.56f*side+.84f,0,16.22f),1.56f,side<0?Petal:Leaf,.14f);
                    Crown(new Vector3(2.91f*side+.6f,.13f,15.94f),.71f,Leaf,.06f);
                }
                Crown(new Vector3(1.5f,.11f,19.2f),.82f,Leaf,.17f);
                Tree(new Vector3(.1f,0,20.4f),1.09f,Petal,.22f);
            }
            public Mesh Create(){
                Ridge(34,4.2f,10,.23f,0);
                Ridge(46,7.9f,16,.43f,1);
                Ridge(64,11.2f,21,.60f,2);
                Grove();
                foreach(int s in new[]{-1,1}){
                    foreach(float z in new[]{-8.2f,-5.4f,-1.6f,2.3f,5.6f,8.7f})
                        Border(new Vector3(s*7.32f,.002f,z),Vector3.forward,.93f);
                    Border(new Vector3(s*4.4f,.002f,10.64f),Vector3.right,.91f);
                    Border(new Vector3(s*4.2f,.002f,-10.68f),Vector3.right,1.16f);
                }
                GateWalk();
                var mesh=new Mesh{name="Park gardens",hideFlags=HideFlags.DontSave};
                mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetUVs(0,data);
                mesh.SetTriangles(triangles,0);mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
