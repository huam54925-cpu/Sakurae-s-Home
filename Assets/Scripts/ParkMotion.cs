using UnityEngine;
using PinkPark.Seasons;

namespace PinkCompanion {
    public partial class CharacterCompanionController {
        ParkCourse sport;
        ParkSample sample;
        const float RunStance=.32f;
        float exerciseTime,runMix,armSwing,bendKnees,spread,seatWeight,leanDown,sip,handAction;
        int propPhase;
        bool onSwing;
        float seatSteps;
        internal bool Boarding=>seatSteps>.001f;
        public bool ParkAirborne=>sport!=null&&sample.position.y>.005f;
        public string CurrentSport=>sport?.id;
        internal void StopParkMotion(){
            if(Boarding){
                spot=studio.ParkSite.Anchor(onSwing?"Swing_Approach":"Bench_Approach").position;
                spot.y=.003f;Destination=spot;transform.position=spot;
            }
            sport=null;sample=default;
            picnicSit=picnicReach=picnicEdge=0;
            seatWeight=leanDown=bendKnees=spread=armSwing=runMix=sip=handAction=0;
            onSwing=false;seatSteps=0;propPhase=0;
        }
        internal void TrackSport(ParkCourse route,ParkSample frame,float t){
            sport=route;sample=frame;exerciseTime=t;
            spot=frame.position;spot.y=.003f;
            yaw=targetYaw=Mathf.Atan2(frame.forward.x,frame.forward.z)*Mathf.Rad2Deg;
        }
        // Preserve sole height. The flight arc is applied above the grounded root,
        // so projected foot shadows never climb into the air.
        void ParkLegs(ref Contact r,ref Contact l,ref float lateral,ref float down){
            if(Moving)return;
            if(OnMat){PicnicLegs(ref r,ref l,ref down);return;}
            if(sport==null){
                if(Boarding&&seatWeight<=0){
                    ParkSeatSteps(ref r,ref l,ref down);
                }else if(seatWeight>0){
                    float swing=onSwing?studio.ParkSite.swing:0;
                    float w=seatWeight;
                    var pivot=studio.ParkSite.Anchor(onSwing?"Seat_Swing":"Seat_Bench");
                    var hips=Quaternion.Inverse(Quaternion.Euler(0,yaw,0))*(pivot.position-spot);
                    // Seat is directly under the pelvis. Keep both thighs in front of the edge.
                    float travel=Mathf.Lerp(0,hips.z,w);
                    float height=hips.y+.126f;
                    waistOffset=travel;
                    down=Mathf.Max(0,waistHomeHeight-height)*w;
                    float phase=activityTime*3.5f;
                    Contact Sit(Leg leg,float sign){
                        var p=leg.sole;
                        float push=onSwing?Mathf.Sin(swing*Mathf.Deg2Rad)*.4f:.035f*Mathf.Sin(phase)*sign;
                        p.z=Mathf.Lerp(p.z,.41f+push,w)+travel;
                        p.y+=w*(onSwing?.074f+Mathf.Max(0,hips.y-.47f)+Mathf.Abs(push)*.32f:.021f+.019f*Mathf.Cos(phase*2));
                        return new Contact(p,Quaternion.Euler(w*(onSwing?10:4),0,0));
                    }
                    r=Sit(right,1);l=Sit(left,-1);
                }else if(leanDown>0){
                    down=leanDown*.407f;
                    waistOffset=leanDown*(activity==DayTask.ParkTap?.066f:-.145f);
                    r.p.x+=leanDown*.064f;l.p.x-=leanDown*.064f;
                }
                return;
            }
            string action=sample.step.action;
            float u=sample.fraction;
            float t=exerciseTime;
            runMix=bendKnees=spread=0;
            if(sport.id=="lap"||sport.id=="dash"||sport.id=="puddle"&&action!="jump"){
                bool dash=sport.id=="dash";
                float start=dash?.68f:sport.id=="lap"?1.25f:0;
                float end=sport.id=="lap"?sport.duration-1.5f:sport.id=="dash"?sport.duration-1.2f:sport.duration-.44f;
                runMix=Gate(t-start,.38f,end-start,.45f);
                if(sport.id=="puddle")runMix*=.69f;
                float phase=(t-start)*(dash?3.24f:2.93f);
                // The feet pass one another halfway through stance. Time the
                // opposite arm to that crossing, independently of lateral sway.
                armSwing=Mathf.Sin((phase-RunStance)*Mathf.PI);
                float mix=runMix;
                Contact Jog(Leg leg,float offset){
                    var p=leg.sole;
                    float s=Mathf.Repeat(phase*.5f+offset,1);
                    const float stance=RunStance;
                    float v=Mathf.Clamp01((s-stance)/(1-stance));
                    float lift=Mathf.Sin(v*Mathf.PI);
                    float forward=s<stance?.5f-s/stance:Ease(v)-.5f;
                    p.z+=mix*((dash?.56f:.48f)*forward-.128f*lift*Mathf.Sin(v*Mathf.PI*2));
                    p.y+=mix*lift*lift*(.205f+.076f*Mathf.Cos(v*Mathf.PI));
                    return new Contact(p,Quaternion.Euler(mix*lift*(35-49*v),0,0));
                }
                r=Jog(right,0);l=Jog(left,.5f);
                lateral=.024f*Mathf.Sin(phase*Mathf.PI)*runMix;
                down=runMix*(.044f-.018f*Mathf.Cos(phase*2*Mathf.PI));
                return;
            }
            float arc=action=="jump"?4*u*(1-u):0;
            bendKnees=action=="land"||action=="bend"||action=="balance"?Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.PI*u)),1.4f):0;
            spread=Gate(t,.48f,sport.duration,.75f);
            float jumpHeight=sample.position.y;
            string before="both",from=sport.start;
            for(int i=sample.index-1;i>=0;i--){
                var prev=sport.steps[i];
                if(!string.IsNullOrEmpty(prev.feet)){before=prev.feet;from=prev.to;break;}
            }
            bool air=action=="jump";
            string after=air?sample.step.feet:before, to=air?sample.step.to:from;
            float blend=air?Ease(u):0;
            float Side(string feet)=>feet=="both"?0:feet=="left"?.047f:-.047f;
            lateral=Mathf.Lerp(Side(before),Side(after),blend);
            float Drop(string key)=>key.Contains("+")?.052f:.027f;
            float drop=Mathf.Lerp(Drop(from),Drop(to),blend)+bendKnees*.095f;
            down=drop-jumpHeight;
            Contact HopLeg(Leg leg,int sign){
                Vector3 Target(string feet,string name){
                    Vector3 p=leg.sole;
                    if(feet=="both"){if(name.Contains("+"))p.x=sign*.25f;}
                    else if((sign==1)==(feet=="right"))p.x=0;
                    else{p.x=sign*.165f;p.z-=.17f;p.y+=.169f;}
                    return p;
                }
                var target=Vector3.Lerp(Target(before,from),Target(after,to),blend);
                float fold=Mathf.Clamp01((target.y-leg.sole.y)/.169f);
                target.y+=jumpHeight+.028f*arc;
                return new Contact(target,Quaternion.Euler(fold*19+arc*6,0,0));
            }
            r=HopLeg(right,1);l=HopLeg(left,-1);
        }
        // Move the feet past the seat edge in alternating short steps before lowering the hips.
        void ParkSeatSteps(ref Contact r,ref Contact l,ref float down){
            int steps=onSwing?6:3;
            float g=seatSteps*steps;
            int k=Mathf.Min(steps-1,(int)g);
            float f=g-k;
            float travel=g<1?.5f*g*g:g>steps-1?steps-1-.5f*(steps-g)*(steps-g):g-.5f;
            float width=(onSwing?1.46f:.47f)/(steps-1);
            Contact Footstep(Leg leg,int side){
                bool moving=(k&1)==side;
                float a=moving?Mathf.Max(0,k-1):k;
                float b=moving?Mathf.Min(steps-1,k+1):a;
                var p=leg.sole;
                p.z-=(Mathf.Lerp(a,b,Ease(f))-travel)*width;
                if(moving)p.y+=.045f*Mathf.Pow(Mathf.Sin(Mathf.PI*f),2);
                return new Contact(p,Quaternion.identity);
            }
            r=Footstep(right,0);l=Footstep(left,1);
            down=.01f*Mathf.Abs(Mathf.Sin(g*Mathf.PI));
        }
        float waistOffset;
        float waistHomeHeight=>transform.InverseTransformPoint(waist.parent.TransformPoint(waistHome)).y;
        void ParkArms(){
            if(sport!=null){
                if(runMix>0){
                    bool dash=sport.id=="dash";
                    // Crossfade from the current walk or idle pose at both ends.
                    void BlendTurn(string key,float pitch,float yaw,float roll){
                        var joint=Bone(key);
                        var from=joint.localRotation;
                        Rotate(key,pitch,yaw*armSwing,roll*armSwing);
                        joint.localRotation=Quaternion.Slerp(from,joint.localRotation,runMix);
                    }
                    BlendTurn("spine",dash?9f:6.5f,-3.5f,.65f);
                    BlendTurn("chest",0,-1.2f,0);
                    BlendTurn("rightShoulder",0,0,-.2f);
                    BlendTurn("leftShoulder",0,0,-.2f);
                    for(int side=0;side<2;side++){
                        var arm=arms[side];
                        int s=side==0?1:-1;
                        float reach=s*armSwing;
                        // Swing from the moving shoulder. Derive the wrist from
                        // measured limb lengths so the elbow never folds up to the face.
                        float swing=((dash?-12f:-11f)+(dash?26f:19f)*reach)*Mathf.Deg2Rad;
                        float bend=(87f+5f*reach)*Mathf.Deg2Rad;
                        float sn=Mathf.Sin(swing),cs=Mathf.Cos(swing);
                        var upper=new Vector3(s*(.36f-.055f*reach),-cs,sn).normalized;
                        var forward=Vector3.ProjectOnPlane(new Vector3(s*(.055f-.15f*reach),sn,cs),upper).normalized;
                        var forearm=upper*Mathf.Cos(bend)+forward*Mathf.Sin(bend);
                        var wrist=transform.InverseTransformPoint(arm.upper.position)+upper*arm.a+forearm*arm.b;
                        SolveArm(arm,wrist,upper,forearm,Vector3.up,runMix);
                        PoseDigits(side,(dash?.61f:.52f)*runMix,false,false);
                    }
                }else if(spread>0){
                    Rotate("spine",5+10*bendKnees,0,0);
                    Rotate("head",12*spread,0,0);
                    float flight=Mathf.Clamp01(sample.position.y/.15f);
                    for(int side=0;side<2;side++){
                        int s=side==0?1:-1;
                        float sideReach=.354f+.084f*flight;
                        var wrist=new Vector3(s*sideReach,1.045f+.098f*flight-.125f*bendKnees,.119f+.035f*Mathf.Sin(exerciseTime*5+s));
                        SolveArm(arms[side],wrist,new Vector3(s,-1,-.51f),new Vector3(s,-.82f,.43f),Vector3.forward,spread);
                    }
                }
            }else if(OnMat)PicnicArms();
            else ParkPropArms();
        }
    }
}