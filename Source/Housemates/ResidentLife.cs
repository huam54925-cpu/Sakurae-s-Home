using UnityEngine;
using Actor = PinkCompanion.CharacterCompanionController;

namespace PinkCompanion {
    // Residents share the same locomotion, IK, expressions, seat and baked floors as
    // the player. Only the player owns the room, lens, GUI and input.
    public partial class CharacterCompanionController {
        internal void PlaceResident(Vector3 home,float angle){
            if(!ready)Initialize();
            UseFurniture(0);
            action=CompanionAction.None;
            gestureTime=emoteTime=100;
            speak=0;
            CloseUp=Picking=CustomWalk=AtCustom=AtWindow=Moving=blending=false;
            WalkAmount=zoom=tiltLag=0;
            spot=Destination=home;
            yaw=targetYaw=angle;
            Tick(0);
        }
        internal void StopResident(){
            if(!Moving)return;
            SaveGesture();
            Moving=false;
            Destination=spot;
            action=CompanionAction.None;
            gestureTime=speak=0;
        }
        internal void FaceResident(float angle){
            if(!Moving)targetYaw=angle;
            else{
                exitAngle=angle;
                turnOut=TurnDuration(heading,angle);
            }
        }
        internal void MakeRoom(){
            // A short, brisk side step. Do not spend half of the walk turning
            // in place when the player's chosen path crosses a resident's feet.
            turnIn=Mathf.Min(turnIn,.08f);
            stepTime=Mathf.Min(stepTime,.165f);
            speak=0;
        }
    }

    public sealed class ResidentLife {
        enum Task { Idle, Explore, Home, ToSeat, Seated, Rise, Yield, Listen }
        sealed class Guest {
            public Actor actor;
            public Renderer[] body;
            public Renderer[] shades;
            public Vector3 anchor,goal;
            public float wait;
            public Task task;
            public bool hidden;
            public Guest(Actor a){
                actor=a;
                body=a.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                shades=new Renderer[]{a.contact.GetComponent<Renderer>(),a.leftFoot.GetComponent<Renderer>(),a.rightFoot.GetComponent<Renderer>()};
            }
            public void Hide(bool value){
                if(value==hidden)return;
                hidden=value;
                foreach(var r in body)r.forceRenderingOff=value;
                foreach(var r in shades)if(r)r.forceRenderingOff=value;
            }
        }
        readonly CompanionUI ui;
        readonly Guest[] guests;
        readonly System.Random random=new System.Random();
        Actor Main=>ui.controller;
        int room=-1,seat=-1,nextSeat;
        float sofaDelay;
        public int Speaker{get;private set;}=-1;
        public int Walks{get;private set;}
        public int Seats{get;private set;}
        public Actor Get(int index)=>guests[index].actor;
        public bool Visible(int index)=>!guests[index].hidden;
        CompanionAction act;
        CompanionExpression mood;
        float seconds;
        bool pendingSpeech;
        const float Space=.55f;
        public ResidentLife(CompanionUI ui,Actor blue,Actor green){
            this.ui=ui;
            guests=new[]{new Guest(blue),new Guest(green)};
            Tick(0);
        }
        float Range(float lo,float hi)=>Mathf.Lerp(lo,hi,(float)random.NextDouble());
        static Vector3 Flat(Vector3 p){p.y=0;return p;}
        static float Gap(Vector3 a,Vector3 b)=>Flat(a-b).magnitude;
        static float Bearing(Vector3 from,Vector3 to){
            var d=to-from;
            return Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
        }
        static float Front(int i)=>i==0?-24:24;
        static Vector3 End(Actor c)=>c.Moving?c.Destination:c.transform.position;
        static float Dist(Vector3 p,Vector3 a,Vector3 b){
            var d=Flat(b-a);
            float t=Mathf.Clamp01(Vector3.Dot(p-a,d)/Mathf.Max(.000001f,d.sqrMagnitude));
            return Gap(p,a+t*d);
        }
        static float Cross(Vector3 a,Vector3 b)=>a.x*b.z-a.z*b.x;
        static bool Clear(Vector3 a,Vector3 b,Actor c,float margin){
            Vector3 p=c.transform.position,q=End(c);
            if(Cross(b-a,p-a)*Cross(b-a,q-a)<0 && Cross(q-p,a-p)*Cross(q-p,b-p)<0)return false;
            return Dist(a,p,q)>=margin&&Dist(b,p,q)>=margin&&Dist(p,a,b)>=margin&&Dist(q,a,b)>=margin;
        }
        bool Path(int i,Vector3 from,Vector3 to){
            if(!Main.floor.CanWalk(from,to,out _))return false;
            if(!Clear(from,to,Main,Space)||!Clear(from,to,Get(1-i),Space))return false;
            if(seat>=0&&seat!=i&&Dist(Actor.SofaSide,from,to)<.65f)return false;
            return true;
        }
        void Enter(){
            room=Main.studio.RoomId;
            Speaker=seat=-1;pendingSpeech=false;
            nextSeat=random.Next(2);
            sofaDelay=Range(8,14);
            for(int i=0;i<2;i++){
                Guest g=guests[i];
                // The first two beats of the scene keep both faces in frame
                // even on narrow screens. A planter occupies the left rear of the sunroom.
                Vector3 p=i==0?new Vector3(.582f,0,room==3?-.27f:-.41f):
                    new Vector3(-.578f,0,room==0?.225f:room==3?-.29f:-.43f);
                if(!Main.floor.CanWalk(p,p,out var home))
                    throw new System.InvalidOperationException("Resident home has no support in room "+room);
                g.anchor=g.goal=home;
                g.actor.PlaceResident(home,Front(i));
                g.Hide(false);
                g.task=Task.Idle;g.wait=Range(3,5)+i*2.5f;
            }
        }

        // Recheck the entire next segment against the two other bodies, including
        // their reserved walking segments. Side-step if a new player path cuts in.
        bool Yield(int i){
            Guest g=guests[i];Actor c=g.actor;
            var at=c.transform.position;
            if(Clear(at,End(c),Main,Space-.001f))return false;
            if(c.Resting){Rise(i);return true;}
            if(g.task==Task.Yield&&c.Moving&&Dist(c.Destination,Main.transform.position,End(Main))>=Space)return true;
            c.StopResident();
            if(seat==i)FreeSeat();
            var from=Main.transform.position;
            var to=End(Main);
            float best=float.MaxValue;
            Vector3 step=at;
            for(int k=0;k<4;k++)for(int j=0;j<16;j++){
                float t=j*Mathf.PI/8;
                var point=Flat(at)+new Vector3(Mathf.Sin(t),0,Mathf.Cos(t))*(.43f+k*.235f);
                float gap=Dist(point,from,to);
                // A brief side step may be closer to the original position than
                // the full idle spacing, provided the landing clears the route.
                if(gap<Space+.02f||Dist(from,at,point)<Mathf.Min(.45f,Gap(at,from)-.001f))continue;
                if(!Clear(at,point,Get(1-i),Space)||!Main.floor.CanWalk(at,point,out _))continue;
                float score=k*.42f-.25f*gap+.17f*Gap(g.anchor,point);
                if(score<best){best=score;step=point;}
            }
            if(best<float.MaxValue&&c.TryWalk(step,true)){
                c.FaceResident(Front(i));c.MakeRoom();Walks++;
            }
            g.task=Task.Yield;g.wait=.9f;
            return true;
        }

        // A single bend suffices for the coffee table and the corners nearest
        // the two home positions. Every leg must independently pass the floor test.
        bool Route(int i,Vector3 target,Task task){
            Guest g=guests[i];var c=g.actor;
            Vector3 at=c.transform.position;
            if(c.Moving||c.Resting||Gap(at,target)<.04f)return false;
            Vector3 step=target;
            if(!Path(i,at,target)){
                float best=float.MaxValue;
                for(int x=-4;x<=5;x++)for(int z=-4;z<=3;z++){
                    var mid=new Vector3(x*.37f,0,z*.375f);
                    float d=Gap(at,mid)+Gap(mid,target);
                    if(d>=best||Gap(at,mid)<.19f||Gap(mid,target)<.19f)continue;
                    if(Path(i,at,mid)&&Path(i,mid,target)){best=d;step=mid;}
                }
                if(best==float.MaxValue)return false;
            }
            bool last=Gap(step,target)<.01f;
            if(!c.TryWalk(step,task==Task.Listen))return false;
            c.FaceResident(!last?Bearing(step,target):task==Task.ToSeat?180:
                task==Task.Listen?Bearing(step,Main.transform.position):Front(i));
            g.goal=target;g.task=task;g.wait=0;Walks++;
            return true;
        }
        void Idle(int i,float pause){
            Guest g=guests[i];g.task=Task.Idle;g.wait=pause;
            g.actor.FaceResident(Front(i)+Range(-9,9));
        }
        void FreeSeat(){
            if(seat>=0)nextSeat=1-seat;
            seat=-1;sofaDelay=Range(12,25);
        }
        void Rise(int i){
            Guest g=guests[i];
            if(g.task==Task.Rise)return;
            g.actor.Rest(0);g.task=Task.Rise;
        }
        void Explore(int i){
            Guest g=guests[i];
            for(int n=0;n<20;n++){
                // Walk on the open side of the sunroom's planter.
                var goal=room==0&&i==1?new Vector3(-Range(.57f,1.18f),0,Range(.68f,1.17f)):
                    new Vector3((i==0?1:-1)*Range(.54f,1.36f),0,Range(-1.26f,.48f));
                Vector3 from=g.actor.transform.position;
                if(Gap(goal,from)<.44f||!Path(i,from,goal))continue;
                if(Route(i,goal,Task.Explore))return;
            }
            Idle(i,Range(2,4));
        }
        void Return(int i){
            if(!Route(i,guests[i].anchor,Task.Home))Idle(i,Range(2,4));
        }

        public void Talk(int index,CompanionAction action,CompanionExpression expression,float duration){
            if((uint)index>=2)return;
            Tick(0);
            if(Speaker!=index)FinishTalk();
            Speaker=index;
            act=action==CompanionAction.Walk?CompanionAction.Nod:action;
            mood=expression;seconds=duration;pendingSpeech=true;
            var g=guests[index];var c=g.actor;
            if(c.Resting){Rise(index);return;}
            if(g.task!=Task.Listen)c.StopResident();
            if(seat==index)FreeSeat();
            if(!c.Moving)Listen(index);
        }
        void Listen(int i){
            Guest g=guests[i];var c=g.actor;
            if(pendingSpeech){
                var p=c.transform.position;
                var target=Main.transform.position;
                float side=p.x>=target.x?1:-1;
                if(Gap(target,p)>1.02f || Mathf.Abs(p.x-target.x)<.41f || p.z>target.z+.32f){
                    var ideal=Flat(target)+new Vector3(.58f*side,0,-.27f);
                    if(Route(i,ideal,Task.Listen)||Route(i,g.anchor,Task.Listen))return;
                }
                c.React(act,mood,seconds);
                pendingSpeech=false;
            }
            g.task=Task.Listen;
            c.FaceResident(Bearing(c.transform.position,Main.transform.position));
        }
        public void FinishTalk(){
            if(Speaker<0)return;
            var g=guests[Speaker];
            if(g.task==Task.Listen&&!g.actor.Moving)Idle(Speaker,Range(3,6));
            pendingSpeech=false;Speaker=-1;
        }

        void Advance(int i,float dt){
            Guest g=guests[i];var c=g.actor;
            if(g.task==Task.Rise){
                if(c.Resting)return;
                c.UseFurniture(0);
                FreeSeat();Idle(i,.1f);
            }
            if(ui.RestMode&&seat==i){
                if(c.Resting){Rise(i);return;}
                c.StopResident();FreeSeat();Idle(i,.25f);
            }
            if(Yield(i)||c.Moving)return;
            if(g.task==Task.ToSeat||g.task==Task.Home||g.task==Task.Listen||g.task==Task.Explore){
                if(Gap(c.transform.position,g.goal)>.04f && (g.task!=Task.Listen || pendingSpeech)){
                    if(Route(i,g.goal,g.task))return;
                    if(seat==i)FreeSeat();
                    Idle(i,1);
                }
            }
            if(Speaker==i){Listen(i);return;}
            if(g.task==Task.ToSeat){
                c.UseFurniture(1);
                g.task=Task.Seated;g.wait=Range(7,15);Seats++;
                return;
            }
            if(g.task==Task.Home||g.task==Task.Listen){Idle(i,Range(4,8));return;}
            if(g.task==Task.Explore){
                c.React(random.Next(2)==0?CompanionAction.TiltHead:CompanionAction.Think,CompanionExpression.Neutral,0);
                Idle(i,Range(2,5));return;
            }
            if(ui.Exchanging||ui.WalkMode||ui.PomMode||ui.RestMode||Main.Moving)return;
            g.wait-=dt;
            if(g.task==Task.Seated){
                if(g.wait<=0)Rise(i);
                return;
            }
            if(room==2&&seat<0&&(nextSeat==i||nextSeat==Speaker)&&sofaDelay<=0&&Gap(Main.transform.position,Actor.SofaSide)>1){
                if(Route(i,Actor.SofaSide,Task.ToSeat)){seat=i;return;}
                nextSeat=1-i;sofaDelay=3;
            }
            if(g.wait>0)return;
            if(Gap(c.transform.position,g.anchor)>.23f){Return(i);return;}
            if(random.Next(4)==0){
                c.React(i==0?CompanionAction.Think:CompanionAction.Nod,CompanionExpression.Smile,0);
                Idle(i,Range(2,5));return;
            }
            Explore(i);
        }
        void Visibility(int i){
            var g=guests[i];var cam=Main.mainCamera;
            if(!cam||cam.orthographic){g.Hide(false);return;}
            // Cut away a foreground guest only while between the lens and the player.
            var p=Main.transform.position;
            var q=g.actor.transform.position;
            var lens=cam.transform.position;
            float near=Gap(lens,q);
            bool inFront=near<Gap(lens,p)-.10f;
            g.Hide(near<.36f||(inFront&&Dist(q,lens,p)<(g.hidden?.42f:.34f)));
        }
        public void Tick(float dt){
            if(room!=Main.studio.RoomId)Enter();
            if(room==2&&!ui.RestMode&&!ui.WalkMode&&!ui.PomMode&&!Main.Moving)
                sofaDelay-=dt;
            for(int i=0;i<guests.Length;i++){
                Advance(i,dt);
                Visibility(i);
            }
        }
    }
}
