using UnityEngine;

namespace PinkCompanion {
    public partial class CharacterCompanionController {
        public bool InWater {get;private set;}
        internal const float LakeLevel=-1.568f;
        internal static float WaterLine(Vector3 p){
            float t=Time.time;
            return LakeLevel+.019f*(Mathf.Sin(1.9f*p.x+1.47f*p.z+.65f*t)+.74f*Mathf.Cos(3.1f*p.z-.67f*t));
        }
        public void EndSwim(){
            InWater=false;
            transform.SetPositionAndRotation(spot,Quaternion.Euler(0,yaw,0));
            var upper=Bone("upperChest");
            upper.localRotation=rest[upper];
        }

        // Keep the original navigation position on land. Traverse the ladder in
        // reverse on the way back so cancellation never leaves a water destination.
        void SwimPose(float t){
            t=Mathf.Clamp(t,0,24);
            float u=Mathf.Min(t,24-t);
            float edge=Ease(u/.86f),pivot=Ease((u-.72f)/.78f),back=Ease((u-1.17f)/.61f);
            float step=9*Ease((u-1.68f)/2.69f);
            float floatOut=Ease((u-4.24f)/1.33f);
            float swim=Ease((u-4.63f)/1.06f);
            float grip=Ease((u-1.04f)/.54f)*(1-Ease((u-4.12f)/.38f));
            float x=Mathf.Lerp(spot.x,-1.038f,edge)-.523f*back;
            float y=.002f-.3f*step;
            float heading=-90+180*pivot;
            // Closed out-and-back curve. The derivative gives the facing direction.
            float a=Mathf.PI*Mathf.Clamp01((t-5.57f)/12.86f);
            float sn=Mathf.Sin(a),cs=Mathf.Cos(a);
            float z=-5.7f+1.19f*sn*Mathf.Sin(2*a);
            float course=Mathf.Atan2(-4.23f*cs,1.19f*(cs*Mathf.Sin(2*a)+2*sn*Mathf.Cos(2*a)))*Mathf.Rad2Deg;
            float phase=t*(2*Mathf.PI/1.86f);
            float pull=.5f-.5f*Mathf.Cos(phase);
            var root=new Vector3(Mathf.Lerp(x,-2.65f-4.23f*sn,floatOut),y,z);
            root.y=Mathf.Lerp(y,WaterLine(root)-1.172f-.029f*Mathf.Cos(phase-.47f),floatOut);
            if(t<12)heading-=180*Ease((u-4.23f)/1.02f);
            if(u>=5.57f)heading=course;
            InWater=root.y<LakeLevel;
            transform.SetPositionAndRotation(root,Quaternion.Euler(0,heading,0));
            float crouch=.048f*back*(1-swim);
            waist.localPosition=waistHome-waist.parent.InverseTransformVector(Vector3.up*crouch);
            float tilt=58-12*pull,roll=2.5f*Mathf.Sin(phase);
            float weight=Ease(u/.62f);
            float lean=grip*9;
            RestOrient(waist,Quaternion.Euler(Mathf.Lerp(lean,tilt,swim),0,roll*swim),weight);
            RestOrient(Bone("spine"),Quaternion.Euler(Mathf.Lerp(lean,tilt-3,swim),0,roll*swim),weight);
            RestOrient(Bone("chest"),Quaternion.Euler(Mathf.Lerp(lean,tilt-8,swim),0,roll*swim),weight);
            RestOrient(Bone("upperChest"),Quaternion.Euler(Mathf.Lerp(lean,tilt-12,swim),0,roll*swim),weight);
            RestOrient(Bone("neck"),Quaternion.Euler(Mathf.Lerp(24*grip,21-8*pull,swim),0,0),weight);
            RestOrient(Bone("head"),Quaternion.Euler(Mathf.Lerp(25*grip,9-9*pull,swim),5*Mathf.Sin(.73f*t),0),weight);
            for(int i=0;i<2;i++){
                int sign=i==0?1:-1;
                var leg=i==0?right:left;
                // Each foot stays on its rung until the other foot lands.
                int n=Mathf.Min(8,Mathf.FloorToInt(step));
                float f=step-n;
                bool active=(n&1)==i;
                float rung=active?Mathf.Lerp(Mathf.Max(0,n-1),n+1,Ease(f)):n;
                float arc=active?Mathf.Sin(f*Mathf.PI):0;
                var p=leg.sole;
                p.y+=(step-rung)*.30f+.038f*arc+.068f*Mathf.Max(0,sign*Mathf.Sin(edge*4*Mathf.PI));
                p.z+=.156f*back-.11f*arc-.102f*sign*Mathf.Sin(edge*2*Mathf.PI);
                if(swim<1)PoseLeg(leg,new Contact(p,Quaternion.identity));
                if(grip>0){
                    float handOver=Mathf.Cos(Mathf.PI*step)*sign;
                    float high=Mathf.Min(.77f-root.y,1.282f+.145f*handOver);
                    float reach=1.335f+high-transform.InverseTransformPoint(Bone(i==0?"rightUpperArm":"leftUpperArm").position).y;
                    Reach(i==0,new Vector3(sign*.275f,reach,.21f),new Vector3(sign,-1,-.5f),Vector3.forward,Vector3.up,grip);
                    Curl(i,2.7f*grip,0);
                }
                if(swim<=0)continue;
                // Breaststroke: sweep, tuck, extend. Heels draw in after the
                // catch, then kick back into the glide.
                float kick=Mathf.Pow(.5f-.5f*Mathf.Cos(phase-.92f),2);
                float spread=.5f-.5f*Mathf.Cos(phase-1.5f);
                RestOrient(leg.upper,Quaternion.Euler(63-54*kick,0,sign*(2+17*spread)),swim);
                RestOrient(leg.lower,Quaternion.Euler(62+59*kick,0,sign*(4+21*spread)),swim);
                RestOrient(leg.foot,Quaternion.Euler(64+19*kick,sign*34*kick,0),swim);
                float sweep=Mathf.Max(0,Mathf.Sin(phase));
                float tuck=Mathf.Max(0,-Mathf.Sin(phase));
                var wrist=new Vector3(sign*(.095f+.363f*sweep+.056f*pull),1.328f-.081f*pull-.061f*tuck,.732f-.382f*pull);
                Reach(i==0,wrist,new Vector3(sign,-.68f,-.38f),
                    new Vector3(-sign*.75f*pull,-.14f,1),new Vector3(-sign,.1f,0),swim);
                Curl(i,.17f,0);
            }
        }
    }
}
