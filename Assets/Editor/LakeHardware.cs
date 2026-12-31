#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace PinkCompanion.EditorTools {
    public static partial class LakeImport {
        // Retain the broad lake extent. Only subdivide closely along the swim lane.
        static List<float> Axis(int start,int end){
            var xs=new List<float>();
            for(int i=-32;i<start;i++)xs.Add(i);
            for(int i=start*9;i<end*9;i++)xs.Add(i/9f);
            for(int i=end;i<=32;i++)xs.Add(i);
            return xs;
        }
        static void RefineWater(ref Vector3[] vertices,ref Vector3[] normals,ref Color32[] colors,ref int[] ids){
            float y=vertices[0].y;
            var xs=Axis(-9,0);var zs=Axis(-9,-3);
            int w=xs.Count,h=zs.Count;
            vertices=new Vector3[w*h];normals=new Vector3[w*h];colors=new Color32[w*h];
            ids=new int[(w-1)*(h-1)*6];
            int n=0;
            for(int j=0;j<h;j++)for(int i=0;i<w;i++){
                int k=j*w+i;
                vertices[k]=new Vector3(xs[i],y,zs[j]);
                normals[k]=Vector3.up;colors[k]=new Color32(255,255,255,255);
                if(i+1==w||j+1==h)continue;
                ids[n++]=k;ids[n++]=k+w;ids[n++]=k+1;
                ids[n++]=k+1;ids[n++]=k+w;ids[n++]=k+w+1;
            }
        }
        // One combined mesh with the pier, including a striped turning buoy.
        static void Ladder(ref Vector3[] vertices,ref Vector3[] normals,ref Color32[] colors,ref int[] ids){
            var v=new List<Vector3>(vertices);var normal=new List<Vector3>(normals);
            var color=new List<Color32>(colors);var faces=new List<int>(ids);
            var pink=new Color32(253,114,160,255);var white=new Color32(255,238,218,255);
            void Tube(Vector3 a,Vector3 b,float radius,Color32 c){
                const int sides=10;
                var frame=Quaternion.LookRotation(b-a,Mathf.Abs((b-a).normalized.y)>.99f?Vector3.right:Vector3.up);
                int start=v.Count;
                for(int i=0;i<sides;i++){
                    float angle=2*Mathf.PI*i/sides;
                    Vector3 dir=frame*new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
                    v.Add(a+dir*radius);v.Add(b+dir*radius);
                    normal.Add(dir);normal.Add(dir);color.Add(c);color.Add(c);
                    int u=start+2*i,w=start+2*((i+1)%sides);
                    faces.Add(u);faces.Add(w);faces.Add(u+1);
                    faces.Add(w);faces.Add(w+1);faces.Add(u+1);
                }
            }
            const float lane=-5.7f;
            for(int s=-1;s<=1;s+=2){
                float z=lane+.275f*s;
                Tube(new Vector3(-1.31f,-2.92f,z),new Vector3(-1.31f,.62f,z),.032f,pink);
                for(int i=0;i<8;i++){
                    Vector3 Arch(int j)=>new Vector3(-1.11f-.2f*Mathf.Cos(j*Mathf.PI/8),.612f+.2f*Mathf.Sin(j*Mathf.PI/8),z);
                    Tube(Arch(i),Arch(i+1),.033f,i<2||i>=6?pink:white);
                }
                Tube(new Vector3(-.91f,.62f,z),new Vector3(-.91f,0,z),.032f,pink);
                Tube(new Vector3(-.91f,.05f,z),new Vector3(-.91f,-.02f,z),.062f,white);
            }
            for(int i=1;i<=9;i++){
                float y=-.30f*i-.023f;
                Tube(new Vector3(-1.31f,y,lane-.274f),new Vector3(-1.31f,y,lane+.274f),.026f,white);
            }
            Vector3 Ring(int j)=>new Vector3(-7.84f+.314f*Mathf.Cos(j*Mathf.PI/12),-1.548f,lane+.314f*Mathf.Sin(j*Mathf.PI/12));
            for(int i=0;i<24;i++)Tube(Ring(i),Ring(i+1),.086f,(i/3)%2==0?pink:white);
            vertices=v.ToArray();normals=normal.ToArray();colors=color.ToArray();ids=faces.ToArray();
        }
    }
}
#endif
