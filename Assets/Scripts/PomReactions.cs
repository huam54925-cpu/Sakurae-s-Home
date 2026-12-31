using UnityEngine;

namespace PinkCompanion {
    public partial class CharacterCompanionController {
        // Exact step for a damped spring at a constant target. No accumulated
        // pose deltas, and the same release timing at 30 and 60 Hz.
        struct PomSpring {
            public float value;
            float speed;
            public bool Step(float target,float omega,float dt,float damping=.61f){
                if(target==0 && speed==0 && value==0)return false;
                float decay=omega*damping;
                float freq=omega*Mathf.Sqrt(1-damping*damping);
                float c=Mathf.Cos(freq*dt),s=Mathf.Sin(freq*dt)/freq;
                float fade=Mathf.Exp(-decay*dt);
                float x=value-target;
                value=target+fade*(x*c+(speed+decay*x)*s);
                speed=fade*(speed*c-(omega*omega*x+decay*speed)*s);
                if(target==0 && Mathf.Abs(value)<.0005f && Mathf.Abs(speed)<.008f){
                    speed=value=0;
                    return false;
                }
                return true;
            }
        }
        PomSpring pomNod,pomTurn,pomChest,pomLean,pomArmR,pomArmL,pomLegR,pomLegL;
        PomSpring pomSweep,pomLift,pomImpactX,pomImpactZ;
        bool pomResponding;
        public void ClearPomPose(){
            pomNod=pomTurn=pomChest=pomLean=pomArmR=pomArmL=pomLegR=pomLegL=pomSweep=pomLift=pomImpactX=pomImpactZ=default;
            pomResponding=false;
        }
        public void DrivePom(int zone,float side,float force,Vector2 swipe,float dt){
            if(Moving||Picking){
                if(pomResponding)ClearPomPose();
                return;
            }
            if(zone<1||zone>4)force=0;
            // Retain the cheek/garment response while keeping protective hands
            // and a seated pose in place during a health episode.
            if(CarePoseActive||Resting||SofaHug||WearingShawl){
                if(zone==3||zone==4)force=0;
                else force*=zone==1?.76f:.35f;
            }
            if(force<=0&&!pomResponding)return;
            dt=Mathf.Clamp(dt,0,.1f);
            force=Mathf.Clamp01(force);
            side=Mathf.Clamp(side,-1,1);
            swipe=Vector2.ClampMagnitude(swipe,1f);
            float head=zone==1?force:0,body=zone==2?force:0;
            float arm=zone==3?force:0,leg=zone==4?force:0;
            float rightShare=side>=0?1f:0f;
            // A slight phase lag between head, chest and limbs makes a swipe
            // travel down the chain rather than rotating the character as a unit.
            pomResponding=pomNod.Step(head,25,dt);
            var reaction=pom&&force>0?transform.InverseTransformDirection(-pom.WorldNormal)
                *(Mathf.Clamp01(pom.LoadNewtons/3.3f)*force):Vector3.zero;
            pomResponding|=pomImpactX.Step(reaction.x,19,dt);
            pomResponding|=pomImpactZ.Step(reaction.z,19,dt);
            pomResponding|=pomTurn.Step(head*side,22,dt);
            pomResponding|=pomChest.Step(body,16,dt);
            pomResponding|=pomLean.Step(body*side,14,dt);
            pomResponding|=pomArmR.Step(arm*rightShare,22,dt);
            pomResponding|=pomArmL.Step(arm*(1-rightShare),22,dt);
            pomResponding|=pomLegR.Step(leg*rightShare,17,dt,.79f);
            pomResponding|=pomLegL.Step(leg*(1-rightShare),17,dt,.79f);
            pomResponding|=pomSweep.Step(force*swipe.x,24,dt);
            pomResponding|=pomLift.Step(force*swipe.y,24,dt);
        }

        float PomBalance=>Mathf.Clamp(Mathf.Max(0,pomLegR.value)-Mathf.Max(0,pomLegL.value),-1,1);

        // Applied after grounding and before leg IK. Only one shoe can lift.
        // Horizontal motion starts after toe clearance and ends before landing.
        void PomFeet(ref Contact rightTarget,ref Contact leftTarget){
            if(!pomResponding)return;
            float balance=PomBalance;
            float shift=-.028f*balance-.007f*pomLean.value;
            float sink=.003f*Mathf.Max(0,pomChest.value);
            var recoil=transform.right*pomImpactX.value+transform.forward*pomImpactZ.value;
            waist.localPosition+=waist.parent.InverseTransformVector(transform.right*shift-Vector3.up*sink+recoil*.007f);
            float lift=Ease((Mathf.Abs(balance)-.08f)/.92f);
            if(lift<=0)return;
            if(balance>0)PomRetract(ref rightTarget,1,lift);
            else PomRetract(ref leftTarget,-1,lift);
        }
        void PomRetract(ref Contact foot,int sign,float lift){
            float tuck=Ease((lift-.29f)/.71f);
            if(tuck>0){
                var reach=new Vector3(.012f*sign,0,-.021f);
                Vector3 from=transform.TransformPoint(foot.p);
                Vector3 to=from+transform.TransformVector(reach);
                from.y=to.y=spot.y;
                // Test the whole reach so the decision is stable at rug edges.
                if(Mathf.Abs(floor.Height(to)-floor.Height(from))<.004f)foot.p+=reach*tuck;
            }
            foot.p.y+=.021f*lift;
            foot.r=Quaternion.Euler(3.2f*lift,4f*sign*tuck,0)*foot.r;
        }

        // The base gesture is solved every tick. Apply only the offsets on top
        // of it, in the actor's axes, irrespective of VRoid's bind rotations.
        void PomRotate(Transform joint,Vector3 degrees){
            Quaternion basis=transform.rotation;
            joint.rotation=basis*Quaternion.Euler(degrees)*Quaternion.Inverse(basis)*joint.rotation;
        }
        void PomTorso(){
            if(!pomResponding)return;
            float roll=pomLean.value,body=pomChest.value,leg=PomBalance;
            float arms=pomArmR.value-pomArmL.value;
            float turn=pomTurn.value,nod=pomNod.value;
            PomRotate(Bone("spine"),new Vector3(-1.6f*body+.96f*pomImpactZ.value,-roll,1.2f*roll+.9f*leg-.96f*pomImpactX.value));
            PomRotate(Bone("chest"),new Vector3(-2.3f*body,-2.8f*roll-2f*arms,1.5f*roll-.7f*leg));
            PomRotate(Bone("neck"),new Vector3(1.4f*body,1.3f*roll+arms,-1.2f*roll));
            // Use the head pivot only for cheek pressure to keep the cheek
            // within reach even when the player holds a finger stationary.
            var angle=new Vector3(-1.45f*nod-.8f*pomLift.value,-2.1f*turn+pomSweep.value,3.8f*turn);
            PomRotate(Bone("head"),Vector3.ClampMagnitude(angle,4.8f));
            float brace=2.5f*body+1.8f*nod+1.8f*Mathf.Abs(leg);
            PomArm(true,pomArmR.value,brace);
            PomArm(false,pomArmL.value,brace);
        }
        void PomArm(bool rightArm,float amount,float brace){
            if(CarePoseActive||Resting||SofaHug||WearingShawl)return;
            int sign=rightArm?1:-1;
            float up=amount*pomLift.value,outward=amount*pomSweep.value;
            PomRotate(Bone(rightArm?"rightUpperArm":"leftUpperArm"),
                new Vector3(3.3f*amount,0,sign*(brace+4.5f*amount)+2.3f*outward));
            PomRotate(Bone(rightArm?"rightLowerArm":"leftLowerArm"),
                new Vector3(-10f*amount-6f*up-brace*2f,sign*2.5f*amount,sign*1.5f*amount));
            // Keep the wrist aligned with the solved forearm. Extra world-space
            // wrist turns here used to fight the hand orientation constraints.
        }
    }
}
