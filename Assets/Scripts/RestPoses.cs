using UnityEngine;

namespace PinkCompanion {
    public partial class CharacterCompanionController {
        // A reversible motion. The second segment starts from the exact end
        // pose of the first, so changing one's mind never snaps between clips.
        public int RestTarget { get; private set; }
        public float Sitting { get; private set; }
        public float Lying { get; private set; }
        public bool Resting => RestTarget!=0 || restPhase>0;
        float restPhase;

#if UNITY_EDITOR
        // The short front panel shares its weights between hips and thighs.
        // Build a single corrective pose, leaving the source VRM untouched.
        public static Mesh BuildRestGarment(SkinnedMeshRenderer body,Transform actor,int hemSlot=1){
            var mesh=Object.Instantiate(body.sharedMesh);
            mesh.name="Refined body with seated hem";
            var local=actor.worldToLocalMatrix*body.transform.localToWorldMatrix;
            var inverse=local.inverse;
            var vertices=mesh.vertices;
            var weights=mesh.boneWeights;
            var joints=body.bones;
            var delta=new Vector3[vertices.Length];
            var isLeg=new bool[joints.Length];
            for(int i=0;i<joints.Length;i++)isLeg[i]=joints[i]&&joints[i].name.EndsWith("_UpperLeg");
            float LegWeight(int index,float weight)=>weight>0&&isLeg[index]?weight:0;
            var done=new bool[vertices.Length];
            // Use coordinates relative to the thigh pivot. A heel change shifts
            // the entire body a few centimetres without changing skirt topology.
            float heightOffset=actor.InverseTransformPoint(actor.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.RightUpperLeg).position).y-.9593f;
            foreach(int i in mesh.GetTriangles(hemSlot)){
                if(done[i])continue;
                done[i]=true;
                Vector3 p=local.MultiplyPoint3x4(vertices[i]);
                p.y-=heightOffset;
                if(p.y<.85f||p.y>=1.018f||p.z<=-.045f)continue;
                var w=weights[i];
                float influence=LegWeight(w.boneIndex0,w.weight0)+LegWeight(w.boneIndex1,w.weight1)
                                +LegWeight(w.boneIndex2,w.weight2)+LegWeight(w.boneIndex3,w.weight3);
                float edge=Ease((p.z+.045f)/.127f);
                float drop=Ease((1.018f-p.y)/.118f);
                // Invert the blended rotation of the folded leg and pelvis.
                Vector3 axis=new Vector3(0,.9593f,.0003f);
                var hip=Quaternion.Euler(-6,0,0);
                var leg=Quaternion.Euler(-63.2f,0,0);
                var up=Vector3.Lerp(hip*Vector3.up,leg*Vector3.up,influence);
                var forward=Vector3.Lerp(hip*Vector3.forward,leg*Vector3.forward,influence);
                var current=up*(p.y-axis.y)+forward*p.z;
                float taper=Mathf.Clamp01((Mathf.Abs(p.x)-.105f)/.066f);
                float y=.071f-.055f*drop-.055f*taper;
                float z=.121f+.060f*drop-.070f*taper;
                var diff=new Vector3(0,y,z)-current;
                float mix=edge*Ease((1.018f-p.y)/.053f);
                var shift=new Vector3(p.x*.07f*drop,Vector3.Dot(diff,up)*mix/up.sqrMagnitude,
                    Vector3.Dot(diff,forward)*mix/forward.sqrMagnitude);
                delta[i]=inverse.MultiplyVector(shift);
            }
            mesh.AddBlendShapeFrame("Rest_Hem",100,delta,null,null);
            return mesh;
        }
#endif
        void RestHem(float amount){
            int key=dress.sharedMesh.GetBlendShapeIndex("Rest_Hem");
            if(key>=0)dress.SetBlendShapeWeight(key,100*amount);
        }

        public void Rest(int mode){
            if(Moving || (mode!=0 && (mode!=Furniture || (mode!=1 && mode!=2))))return;
            if(!ready)Initialize();
            RestTarget=Mathf.Clamp(mode,0,2);
            if(RestTarget>0){
                if(Furniture==0)FaceMe();
                if(restPhase<=0)SaveGesture();
                action=CompanionAction.None;
                gestureTime=0;
            }
        }
        public void ClearRest(){
            RestTarget=0;
            sofaTime=0;
            restPhase=Sitting=Lying=0;
            if(waist){
                waist.localRotation=rest[waist];
                waist.localPosition=waistHome;
                var upper=Bone("upperChest");
                upper.localRotation=rest[upper];
                RestHem(0);
            }
        }

        // VRoid's bind rotations vary by joint. Author absolute rotations as
        // adjustments to the T-pose in character space, then reapply each bind.
        static Quaternion RestAngle(float roll,float pitch,float yaw=0){
            return Quaternion.AngleAxis(-roll,Vector3.forward)*
                   Quaternion.AngleAxis(pitch,Vector3.right)*
                   Quaternion.AngleAxis(yaw,Vector3.up);
        }
        void RestOrient(Transform joint,Quaternion rotation,float amount=1){
            var target=transform.rotation*rotation*bindWorld[joint];
            joint.rotation=amount>=1?target:Quaternion.Slerp(joint.rotation,target,amount);
        }
        public bool FaceUp {get;internal set;}
        // In bed +X points at the pillow. Turn the full skeleton onto
        // its back, keeping the hips and both heels on the mattress.
        void BackPose(float lie,float breath){
            float k=Ease((lie-.24f)/.76f);
            if(k<=0)return;
            var flat=Quaternion.LookRotation(Vector3.up,Vector3.right);
            void Place(Transform joint,float bend,float twist=0,float spread=0){
                RestOrient(joint,flat*Quaternion.Euler(bend,twist,spread),k);
            }
            var hips=new Vector3(.056f,.134f,-.123f);
            waist.position=Vector3.Lerp(waist.position,transform.TransformPoint(hips),k);
            Place(waist,1);
            Place(Bone("spine"),4+.48f*breath);
            Place(Bone("chest"),11+.6f*breath);
            Place(Bone("upperChest"),14+.35f*breath);
            Place(Bone("neck"),16);
            Place(Bone("head"),-2,-6);
            void SetSide(int s,Leg leg){
                Place(leg.upper,-3,s*3,s*3);
                Place(leg.lower,6,s*4,s*1.5f);
                Place(leg.foot,30,s*13,s*2);
                // Arms rest beside the torso, palms towards the duvet.
                string side=s==1?"right":"left";
                Place(Bone(side+"UpperArm"),0,0,-s*75);
                Place(Bone(side+"LowerArm"),-7,0,-s*93);
                Place(Bone(side+"Hand"),-6,0,-s*97);
                Curl(s==1?0:1,.36f,0);
            }
            SetSide(1,right);SetSide(-1,left);
        }
        void PoseRest(float dt){
            if(!Resting)return;
            if(Moving){ClearRest();return;}
            // The regular standing solver animates 'chest' but inherits the
            // upper chest from its parent. Avoid accumulating our extra roll.
            var upperChest=Bone("upperChest");
            upperChest.localRotation=rest[upperChest];
            if(Furniture==1){SofaPose(dt);return;}
            float step=restPhase>1 || (restPhase>=1 && RestTarget==2)?1.68f:1.54f;
            restPhase=Mathf.MoveTowards(restPhase,Mathf.Max(1,RestTarget),dt/step);
            Sitting=Ease(restPhase);
            Lying=Ease(restPhase-1);
            float sit=Sitting,lie=Lying;
            RestHem(Ease(sit/.52f)*(1-.81f*Ease((lie-.46f)/.54f)));
            if(sit<=0)return;
            float bend=Mathf.Sin(sit*Mathf.PI);
            float breath=Mathf.Sin(clock*1.72f);
            float fall=Mathf.Sin(lie*Mathf.PI);
            float weight=Ease(sit/.29f);
            // Fold at the knees, roll over the toes, then settle onto the heels.
            // The pivot heights come from the sole, toe and ankle of the new shoe.
            float shoe=130*Ease((sit-.19f)/.81f);
            float angle=shoe*Mathf.Deg2Rad;
            float cos=Mathf.Cos(angle),sin=Mathf.Sin(angle);
            float ankle=Mathf.Max(.063f,Mathf.Max(.144f*cos+.052f*sin,.132f*cos+.123f*sin))+.019f;
            float thigh=62*sit+23*bend;
            float shin=90*sit+34*bend;
            float knee=Mathf.Max(.080f,ankle+right.shin*Mathf.Cos(shin*Mathf.Deg2Rad));
            // Roll toward the supporting arm. Both shins stay folded until they
            // are nearly horizontal, then the legs lengthen out along the bed.
            float roll=90*lie;
            float thighRoll=89*Ease(lie/.94f);
            float shinRoll=90*Ease(lie/.53f);
            float stretch=Ease((lie-.46f)/.54f);
            thigh=Mathf.Lerp(thigh,19,stretch);
            shin=Mathf.Lerp(shin,24,stretch);
            shoe=Mathf.Lerp(shoe,43,stretch);
            float r=roll*Mathf.Deg2Rad;
            float height=knee+.040f*Mathf.Cos(r)+.077f*Mathf.Sin(r)
                       +right.thigh*Mathf.Cos(thigh*Mathf.Deg2Rad)*Mathf.Cos(thighRoll*Mathf.Deg2Rad);
            height-=.026f*Ease((sit-.76f)/.155f)*(1-Ease(lie/.59f));
            height=Mathf.Max(height,.196f);
            float back=-.045f*sit-.124f*bend+.018f*lie;
            Vector3 center=new Vector3(.093f*lie+.044f*fall,height,back);
            float contact=Ease(sit/.18f);
            waist.position=Vector3.Lerp(waist.position,transform.TransformPoint(center),contact);
            RestOrient(waist,RestAngle(roll,-6*sit+4*lie),contact);
            RestLeg(right,thighRoll,shinRoll-5*stretch,thigh,shin,shoe,contact);
            // Let the upper knee rest alongside the lower thigh, without
            // scissoring through the shorts when she settles on her side.
            float kneeSpace=yogaOutfit?7*stretch:0;
            RestLeg(left,thighRoll-6*stretch+kneeSpace,shinRoll-9*stretch-.8f*kneeSpace,
                thigh+5*stretch,shin-3*stretch,shoe-6*stretch,contact);

            // Let the upper body lead as she reaches sideways. Rest the head on
            // the lower forearm with the face turned slightly toward the ceiling.
            float chestRoll=roll+7*fall-15*lie;
            float fold=18*bend+3*(sit-lie);
            RestOrient(Bone("spine"),RestAngle(roll+4*fall-12*lie,fold+.9f*breath),weight);
            RestOrient(Bone("chest"),RestAngle(chestRoll,fold*.87f+breath*1.25f,-5*lie),weight);
            RestOrient(upperChest,RestAngle(chestRoll,fold*.74f+breath*.8f,-8*lie),weight);
            float nod=10*bend+5*fall;
            RestOrient(Bone("neck"),RestAngle(roll+3*fall-20*lie,nod+1,-11*lie),weight);
            RestOrient(Bone("head"),RestAngle(roll-3*(sit-lie)+1.8f*fall-5*lie,
                nod-5*(sit-lie)+.75f*breath,-17*lie+2*Mathf.Sin(clock*.7f)*(1-lie)),weight);
            RestArm(true,center,bend,lie,weight);
            RestArm(false,center,bend,lie,weight);
            if(FaceUp)BackPose(lie,breath);
        }
        void RestLeg(Leg leg,float roll,float lowRoll,float thigh,float shin,float shoe,float amount){
            RestOrient(leg.upper,RestAngle(roll,-thigh-1.2f),amount);
            RestOrient(leg.lower,RestAngle(lowRoll,shin-3.45f),amount);
            RestOrient(leg.foot,RestAngle(lowRoll,shoe),amount);
        }

        void RestArm(bool rightSide,Vector3 center,float bend,float lie,float weight){
            int s=rightSide?1:-1;
            var wrist=center+new Vector3(s*(.104f+.08f*bend),.016f+.011f*bend,.145f+.176f*bend);
            if(yogaOutfit)wrist+=new Vector3(.013f*s,.058f,.014f);
            var pole=new Vector3(s*.80f,-.30f,-.68f);
            var fingers=new Vector3(-s*.16f,-.51f,1);
            var thumb=Vector3.left*s;
            if(rightSide){
                float support=Ease(lie/.44f),reach=Ease((lie-.27f)/.73f);
                wrist=Vector3.Lerp(wrist,new Vector3(.46f,.082f,.074f),support);
                wrist=Vector3.Lerp(wrist,new Vector3(.685f,.178f,-.032f),reach);
                pole=Vector3.Lerp(pole,new Vector3(1,.12f,.67f),support);
                pole=Vector3.Lerp(pole,new Vector3(0,-.14f,1),reach);
                fingers=Vector3.Lerp(fingers,new Vector3(.93f,-.13f,.31f),support);
                thumb=Vector3.Lerp(thumb,Vector3.forward,support);
            }else{
                float settle=Ease(lie/.64f);
                var palm=yogaOutfit?new Vector3(.446f,.118f,.219f):new Vector3(.415f,.072f,.254f);
                wrist=Vector3.Lerp(wrist,palm,settle);
                // Lift the far hand off the skirt before rolling. This leaves
                // the near arm free to take her weight during the transition.
                wrist+=new Vector3(-.161f,.288f,-.030f)*Mathf.Sin(lie*Mathf.PI);
                if(yogaOutfit)wrist.z+=.09f*Mathf.Sin(lie*Mathf.PI);
                pole=Vector3.Lerp(pole,new Vector3(-1.3f,.34f,.79f),Ease(lie/.20f));
                // Let the upper elbow lead the roll in front of the shirt.
                if(yogaOutfit)pole=Vector3.Lerp(pole,new Vector3(.05f,.92f,1.05f),Ease((lie-.32f)/.43f));
                else pole=Vector3.Lerp(pole,new Vector3(-.65f,.65f,.89f),Ease((lie-.79f)/.21f));
                fingers=Vector3.Lerp(fingers,new Vector3(1,-.11f,-.17f),settle);
                thumb=Vector3.Lerp(thumb,Vector3.back,settle);
            }
            SolveArm(arms[rightSide?0:1],wrist,pole,fingers,thumb,weight);
            Curl(rightSide?0:1,Mathf.Lerp(1,.34f,weight),0);
        }
        void RestFace(){
            if(!Resting)return;
            float still=Ease(Sitting/.7f);
            float sleep=Ease((Lying-.29f)/.55f);
            float eyes=Mathf.Max(sleep,skin.GetBlendShapeWeight(indices[5])*.01f);
            skin.SetBlendShapeWeight(indices[5],eyes*100);
            skin.SetBlendShapeWeight(softEyes,Mathf.Lerp(skin.GetBlendShapeWeight(softEyes),18*(1-eyes),still));
            skin.SetBlendShapeWeight(browSmile,Mathf.Lerp(skin.GetBlendShapeWeight(browSmile),17-10*sleep,still));
            float smile=Mathf.Lerp(42,13+2*Mathf.Sin(clock*1.72f),sleep);
            skin.SetBlendShapeWeight(indices[0],Mathf.Lerp(skin.GetBlendShapeWeight(indices[0]),smile,still));
            for(int i=1;i<=4;i++)skin.SetBlendShapeWeight(indices[i],values[i]*(1-still));
            for(int i=6;i<indices.Length;i++)skin.SetBlendShapeWeight(indices[i],values[i]*(1-sleep));
        }
    }
}
