using UnityEngine;

namespace PinkCompanion {
    public partial class CharacterCompanionController {
        // The outfits have no forearm twist bones. Their shoulder and finger
        // bind rotations must be measured before the first idle pose is applied.
        sealed class ArmRig {
            public Transform upper,lower,hand;
            public float a,b;
            public Quaternion upperBind,lowerBind,handBind,handRest;
            public Quaternion lastUpper,lastLower,lastHand;
            public Vector3 lastPole,lastThumb;
            public float lastRoll;
            public bool sampled;
        }
        readonly ArmRig[] arms=new ArmRig[2];

        void BindArms(){
            for(int side=0;side<2;side++){
                var key=side==0?"right":"left";
                var u=Bone(key+"UpperArm");
                var l=Bone(key+"LowerArm");
                var h=Bone(key+"Hand");
                Vector3 first=l.position-u.position,second=h.position-l.position;
                // Proximal -> intermediate avoids the offset of the knuckles
                // above the wrist. Index -> little would invert both palms.
                var fingers=knuckles[side,3]&&knuckles[side,4]?
                    knuckles[side,4].position-knuckles[side,3].position:second;
                var thumb=knuckles[side,0]&&knuckles[side,9]?
                    knuckles[side,0].position-knuckles[side,9].position:transform.forward;
                arms[side]=new ArmRig{
                    upper=u,lower=l,hand=h,handRest=h.localRotation,
                    a=transform.InverseTransformVector(first).magnitude,
                    b=transform.InverseTransformVector(second).magnitude,
                    upperBind=Quaternion.Inverse(Quaternion.LookRotation(first,transform.forward))*u.rotation,
                    lowerBind=Quaternion.Inverse(Quaternion.LookRotation(second,transform.forward))*l.rotation,
                    handBind=Quaternion.Inverse(Quaternion.LookRotation(fingers,thumb))*h.rotation
                };
            }
        }

        // Near a parallel pole or thumb hint, transport the last valid axis
        // across the singularity. All cached vectors are actor-local.
        static Vector3 StableAxis(Vector3 axis,Vector3 hint,ref Vector3 prior){
            Vector3 projected=Vector3.ProjectOnPlane(hint.normalized,axis);
            if(projected.sqrMagnitude<.0225f){
                var prev=Vector3.ProjectOnPlane(prior,axis);
                if(prev.sqrMagnitude<.0001f)
                    prev=Vector3.ProjectOnPlane(Mathf.Abs(axis.y)>.85f?Vector3.forward:Vector3.up,axis);
                float blend=Ease((projected.magnitude-.015f)/.135f);
                float angle=Vector3.SignedAngle(prev,projected,axis);
                projected=Quaternion.AngleAxis(angle*blend,axis)*prev;
            }
            return prior=projected.normalized;
        }

        void SolveArm(ArmRig arm,Vector3 wrist,Vector3 pole,Vector3 fingers,Vector3 thumb,float weight){
            if(weight<=0)return;
            arm.sampled=true;
            Vector3 target=wrist-transform.InverseTransformPoint(arm.upper.position);
            Vector3 ray=target.sqrMagnitude>1e-8f?target.normalized:Vector3.down;
            float a=arm.a,b=arm.b;
            // Keep a small elbow bend at extension, and prevent folding back
            // onto the shoulder if an animated prop gets too close.
            float d=Mathf.Clamp(target.magnitude,Mathf.Sqrt(a*a+b*b-1.84f*a*b),a+b-.001f);
            float along=(a*a-b*b+d*d)/(2*d);
            float height=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            var bend=StableAxis(ray,pole,ref arm.lastPole);
            var upper=(ray*along+bend*height)/a;
            var lower=(ray*(d-along)-bend*height)/b;
            // Both frames follow one hinge plane. No dependence on which
            // base gesture, sofa pose or outfit preceded this reach.
            var upperUp=ray*height-bend*along;
            var lowerUp=-ray*height-bend*(d-along);
            var forward=fingers.sqrMagnitude>1e-8f?fingers.normalized:lower;
            var cross=StableAxis(forward,thumb,ref arm.lastThumb);
            var swing=Vector3.Dot(lower,forward)<-.999f?
                Quaternion.AngleAxis(180,lowerUp):Quaternion.FromToRotation(lower,forward);
            // Undo wrist flexion to measure only the required forearm roll.
            var roll=Vector3.SignedAngle(lowerUp,Quaternion.Inverse(swing)*cross,lower);
            if(Mathf.Abs(roll)>145 && Mathf.Abs(arm.lastRoll)>90)
                roll=Mathf.Sign(arm.lastRoll)*Mathf.Abs(roll);
            arm.lastRoll=roll=Mathf.Clamp(roll,-112,112);
            swing=Quaternion.RotateTowards(Quaternion.identity,swing,59);
            var world=transform.rotation;
            var upperFrame=Quaternion.LookRotation(upper,upperUp);
            var lowerFrame=Quaternion.LookRotation(lower,lowerUp);
            var proximal=Quaternion.AngleAxis(roll*.76f,lower)*lowerFrame;
            var palm=swing*Quaternion.AngleAxis(roll,lower)*lowerFrame;

            // Compute all three locals from the complete solve before fading.
            var u=arm.upper.localRotation;
            var l=arm.lower.localRotation;
            var h=arm.hand.localRotation;
            arm.upper.rotation=world*upperFrame*arm.upperBind;
            arm.lower.rotation=world*proximal*arm.lowerBind;
            arm.hand.rotation=world*palm*arm.handBind;
            if(weight>=1)return;
            arm.hand.localRotation=Quaternion.Slerp(h,arm.hand.localRotation,weight);
            arm.lower.localRotation=Quaternion.Slerp(l,arm.lower.localRotation,weight);
            arm.upper.localRotation=Quaternion.Slerp(u,arm.upper.localRotation,weight);
        }

        void FinishArms(float dt){
            foreach(var arm in arms){
                var u=arm.upper.localRotation;
                var l=arm.lower.localRotation;
                var h=Quaternion.RotateTowards(arm.handRest,arm.hand.localRotation,68);
                // Ordinary reaches and claps pass unchanged. Catch abrupt
                // pose cancellations after the final animation layer instead
                // of filtering every frame and making props trail the hand.
                if(dt>0){
                    u=Quaternion.RotateTowards(arm.lastUpper,u,dt*465);
                    l=Quaternion.RotateTowards(arm.lastLower,l,dt*570);
                    h=Quaternion.RotateTowards(arm.lastHand,h,dt*480);
                }
                if(!arm.sampled || dt<=0){
                    arm.lastPole=arm.lastThumb=Vector3.zero;
                    arm.lastRoll=0;
                }
                arm.sampled=false;
                arm.lastUpper=arm.upper.localRotation=u;
                arm.lastLower=arm.lower.localRotation=l;
                arm.lastHand=arm.hand.localRotation=h;
            }
        }
    }
}
