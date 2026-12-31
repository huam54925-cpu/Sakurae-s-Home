using System.Collections.Generic;
using UnityEngine;

namespace PinkCompanion {
    public partial class CompanionUI {
        GameObject farBank;
        Mesh farShapes;

        // Place small groups along the first ridge (radius 19). The channel
        // remains open in the middle, and the closer gate has its own skyline.
        void PlantFarBank(Transform shore){
            var hills=shore.Find("Hills");
            if(!hills)return;
            var rng=new System.Random(8679);
            float Pick(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
            var verts=new List<Vector3>();
            var cols=new List<Color32>();
            var normals=new List<Vector3>();
            var indices=new List<int>();
            void Face(Vector3 p, Vector3 q,Vector3 r,Vector3 center,Color32 c){
                Vector3 n=Vector3.Cross(q-p,r-p).normalized;
                if(Vector3.Dot(n,p-center)<0)n=-n;
                int start=verts.Count;
                verts.Add(p);verts.Add(q);verts.Add(r);
                for(int i=0;i<3;i++){
                    indices.Add(start+i);normals.Add(n);cols.Add(c);
                }
            }
            void Volume(Vector3 center,Vector3 radius,Color32 c,bool trunk){
                int count=trunk?4:7;
                Vector3[] band=new Vector3[count*2];
                float start=Pick(0,6.28f);
                for(int j=0;j<2;j++){
                    for(int i=0;i<count;i++){
                        float angle=start+Mathf.PI*2*(i+j*.39f)/count;
                        float h=trunk?(j==0?-.99f:.99f):(j==0?-.42f:.48f)+Pick(-.14f,.14f);
                        float w=trunk?1:Pick(.79f,1.09f);
                        band[j*count+i]=center+Vector3.Scale(radius,new Vector3(w*Mathf.Cos(angle),h,w*Mathf.Sin(angle)));
                    }
                }
                for(int i=0;i<count;i++){
                    int k=(i+1)%count;
                    Vector3 a=band[i],b=band[k],d=band[i+count],e=band[k+count];
                    Face(a,b,d,center,c);Face(b,e,d,center,c);
                    if(trunk)continue;
                    Face(a,b,center-Vector3.up*radius.y,center,c);
                    Face(d,e,center+Vector3.up*radius.y,center,c);
                }
            }
            Color32 bark=new Color32(146,89,90,255);
            Color32[] palette={
                new Color32(236,130,169,255), new Color32(255,178,201,255),
                new Color32(255,208,198,255), new Color32(165,209,179,255)
            };
            // A continuous low apron ties the first row of trunks to the water.
            // Its inner edge dips below the waves. Tops sit on the near face
            // of the baked ridge instead of being hidden behind it.
            Vector3 Point(float angle,float r,float y)=>new Vector3(r*Mathf.Sin(angle),y,-r*Mathf.Cos(angle));
            Color32 beach=new Color32(152,142,142,255),grass=new Color32(142,193,141,255);
            void Grove(float angle,int count,float height){
                const float gap=4.7f;
                for(int j=0;j<count;j++){
                    float a=(angle+gap*j)*Mathf.Deg2Rad;
                    float da=gap*.5f*Mathf.Deg2Rad;
                    float scale=j==0||j==count-1?.69f:1;
                    float width=scale*Pick(.92f,1.52f);
                    float foot=-1.54f+width*.41f;
                    var pos=Point(a+Pick(-.014f,.014f),16.55f-width*.23f,foot);
                    var left=Point(a-da,16.69f,-1.25f);
                    var right=Point(a+da,16.69f,-1.25f);
                    var backLeft=Point(a-da,17.86f,-.46f);
                    var backRight=Point(a+da,17.86f,-.46f);
                    var toe=Point(a,16.55f-width,-1.82f);
                    var toeLeft=Point(a-da,15.86f,-1.82f);
                    var toeRight=Point(a+da,15.86f,-1.82f);
                    Vector3 under=pos+Vector3.down*3;
                    Face(left,backLeft,pos,under,grass);Face(pos,backLeft,backRight,under,grass);
                    Face(pos,backRight,right,under,grass);Face(left,pos,toe,under,grass);
                    Face(toe,pos,right,under,grass);Face(toeLeft,left,toe,under,beach);
                    Face(toe,right,toeRight,under,beach);
                    Face(toeLeft,backLeft,left,under,beach);Face(right,backRight,toeRight,under,beach);
                    float h=height*Pick(.88f,1.37f);
                    Vector3 crown=pos+Vector3.up*h;
                    Volume(pos+Vector3.up*(h*.46f),new Vector3(.098f,h*.56f,.1f),bark,true);
                    var c=palette[rng.Next(palette.Length)];
                    Volume(crown,new Vector3(.33f,.36f,.35f)*h,c,false);
                    Volume(crown+new Vector3(-.235f,-.095f,0)*h,new Vector3(.24f,.24f,.27f)*h,c,false);
                    Volume(crown+new Vector3(.245f,-.14f,.08f)*h,new Vector3(.26f,.25f,.27f)*h,c,false);
                    var rock=Vector3.Lerp(pos,toe,.70f);
                    Volume(rock,new Vector3(.4f,.21f,.36f)*scale,beach,false);
                    if(j%3!=0)Volume(Vector3.Lerp(pos,right,.51f),new Vector3(.52f,.4f,.39f),grass,false);
                }
            }
            Grove(-94,6,2.2f); Grove(-51,5,2.9f); Grove(-27,6,2.32f);
            Grove(5,3,1.83f); Grove(37,7,2.56f); Grove(79,7,2.34f);
            Grove(136,5,2f); Grove(-157,6,2.54f);
            farShapes=new Mesh{name="Distant orchard",hideFlags=HideFlags.DontSave};
            farShapes.SetVertices(verts);farShapes.SetColors(cols);farShapes.SetNormals(normals);
            farShapes.SetTriangles(indices,0);farShapes.UploadMeshData(true);
            farBank=ShoreDecoration("Far orchard",shore,farShapes,hills.GetComponent<MeshRenderer>().sharedMaterial);
            var block=new MaterialPropertyBlock();
            block.SetFloat(ShoreZone,1);
            farBank.GetComponent<MeshRenderer>().SetPropertyBlock(block);
        }
    }
}
