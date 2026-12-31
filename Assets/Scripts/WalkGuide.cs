using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PinkCompanion {
    // A single unlit floor overlay. The scatter is cached while choosing, and the
    // animated trail marks only a confirmed, unobstructed segment.
    public sealed class WalkGuide:MonoBehaviour {
        public CharacterCompanionController actor;
        Mesh surface;
        MeshRenderer display;
        readonly List<Vector3> vertices=new List<Vector3>(22000);
        readonly List<Color32> colors=new List<Color32>(22000);
        readonly List<int> indices=new List<int>(59000);
        Vector3 lastOrigin;
        bool dots;int room=-1;
        static readonly Color32 white=new Color32(255,255,252,250);
        static readonly Color32 edge=new Color32(137,42,76,205);
        static readonly Color32 rose=new Color32(238,59,112,245);
        static readonly Color32 under=new Color32(93,46,65,65);
        static readonly Color32 soft=new Color32(255,255,249,157);
        public static WalkGuide Create(CompanionStudio studio, CharacterCompanionController owner,Material mat){
            var go=new GameObject("Walk destination",typeof(MeshFilter),typeof(MeshRenderer));
            var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=mat;r.receiveShadows=false;
            r.shadowCastingMode=ShadowCastingMode.Off;r.enabled=false;
            var guide=go.AddComponent<WalkGuide>();guide.actor=owner;return guide;
        }
        void OnDestroy(){if(surface){if(Application.isPlaying)Destroy(surface);else DestroyImmediate(surface);}}
        void Put(Vector3 p,Color32 c){vertices.Add(p);colors.Add(c);}
        void Disc(Vector3 p,float radius,Color32 color,int sides=10){
            int n=vertices.Count;
            for(int i=0;i<sides;i++){
                float a=i*2*Mathf.PI/sides;
                Put(p+new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*radius,color);
                if(i>1){indices.Add(n);indices.Add(n+i-1);indices.Add(n+i);}
            }
        }
        void Ring(Vector3 p,float radius,float thickness,Color32 color){
            int n=vertices.Count;
            for(int i=0;i<=40;i++){
                float a=i*2*Mathf.PI/40;var v=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                Put(p+v*radius,color);Put(p+v*(radius-thickness),color);
                if(i==0)continue;
                int b=n+i*2;
                indices.Add(b-2);indices.Add(b-1);indices.Add(b);
                indices.Add(b);indices.Add(b-1);indices.Add(b+1);
            }
        }
        public void Sync(Vector3 origin,bool picking){
            bool moving=!actor.studio.Observing&&actor.Moving&&actor.CustomWalk;
            if(!surface){
                display=GetComponent<MeshRenderer>();
                surface=new Mesh{name="Walkable area"};surface.MarkDynamic();
                GetComponent<MeshFilter>().sharedMesh=surface;
            }
            if(!picking&&!moving){display.enabled=false;dots=false;return;}
            if(dots&&!moving&&room==actor.studio.RoomId&&(origin-lastOrigin).sqrMagnitude<.0001f)return;
            vertices.Clear();colors.Clear();indices.Clear();
            if(moving){
                dots=false;
                Vector3 goal=actor.Destination;
                float length=Vector3.Distance(origin,goal);
                float pulse=.5f+.5f*Mathf.Sin(7*Time.unscaledTime);
                for(float t=.24f;t<length-.20f;t+=.17f){
                    var mid=Vector3.Lerp(goal,origin,t/length);mid.y=actor.floor.Height(mid)+.022f;
                    Disc(mid,.030f,edge);Disc(mid,.021f,white);
                }
                goal.y+=.028f;
                Ring(goal,.193f+.043f*pulse,.012f,soft);
                Disc(goal,.17f,edge,40);Disc(goal,.158f,white,40);
                Disc(goal,.126f,rose,40);Disc(goal,.067f,white,32);
                Disc(goal,.029f,edge,20);
            } else {
                dots=true;lastOrigin=origin;room=actor.studio.RoomId;
                const float spacing=.29f;
                for(int x=-15;x<=15;x++)for(int z=-15;z<=15;z++){
                    var trial=new Vector3(Mathf.Round(origin.x/spacing)+x,0,Mathf.Round(origin.z/spacing)+z)*spacing;
                    if((trial-origin).sqrMagnitude<.115f||!actor.floor.CanWalk(origin,trial,out var p))continue;
                    p.y+=.017f;Disc(p,.022f,under,8);Disc(p,.014f,soft,8);
                }
                origin.y+=.025f;
                Ring(origin,.27f,.023f,edge);Ring(origin,.265f,.012f,white);
            }
            surface.Clear();surface.SetVertices(vertices);surface.SetColors(colors);surface.SetTriangles(indices,0,true);
            display.enabled=vertices.Count>0;
        }
    }
}
