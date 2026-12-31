using System;
using System.Collections.Generic;
using UnityEngine;
using UniVRM10;

namespace PinkCompanion
{
    // The baked Blender gait supplies the weight transfer and vertical timing.
    // Stance contacts and knee rotations are solved for the actual route length.
    [Serializable] public class StepFrame { public float d, side, down; }
    [Serializable] public class Stroll { public StepFrame[] frames; }

    public partial class CharacterCompanionController : MonoBehaviour
    {
        public Camera mainCamera;
        public bool IsResident;
        public bool SpareOutfit;
        public SkinnedMeshRenderer hair;
        public void WearFrom(CharacterCompanionController source){
            Initialize();
            // A previously stowed outfit may still be next to a sofa or bed.
            // Carry the current floor position, never the old camera anchor.
            UseFurniture(0);SetMood(0);
            spot=Destination=source.spot;
            AtWindow=source.AtWindow;AtCustom=source.AtCustom;CustomWalk=source.CustomWalk;
            CloseUp=source.CloseUp;zoom=source.zoom;
            WalkAmount=source.WalkAmount;Picking=false;
            yaw=source.yaw;targetYaw=source.targetYaw;
            gestureTime=emoteTime=100;action=CompanionAction.None;
            speak=tiltLag=0;blending=false;clock=source.clock;
            CopyCare(source);
            ClearPomPose();
            studio.guide.actor=this;studio.hairMesh=hair;studio.ApplyHair(hair);
            Tick(0);
            if(Application.isPlaying)vrm.Runtime.SpringBone.RestoreInitialTransform();
        }
        public void Stow(){
            contact.gameObject.SetActive(false);leftFoot.gameObject.SetActive(false);rightFoot.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }
        public TextAsset walk;
        public SkinnedMeshRenderer skin, dress;
        public CompanionStudio studio;
        public RoomFloor floor;
        public PomContact pom;
        public Transform contact, rightFoot, leftFoot;
        public static readonly Vector3 StartSpot=new Vector3(0,.016f,0);
        public static readonly Vector3 WindowSpot=new Vector3(-.56f,.003f,-1.4f);
        public Vector3 HomePosition=>studio.Park?studio.ParkSite.Anchor("Entry_Spawn").position:studio.RoomId!=0?new Vector3(0,.002f,0):StartSpot;
        public Vector3 PresetPosition=>studio.Lake?CompanionStudio.LakeSpot:studio.Bath?studio.bathSpot:studio.Level?studio.levelSpot:studio.Kitchen?studio.kitchenSpot:studio.Bedroom?new Vector3(-1.34f,.005f,-.76f):WindowSpot;
        public bool AtWindow {get; private set;}
        public bool AtCustom {get; private set;}
        public bool CustomWalk {get; private set;}
        public bool Moving {get; private set;}
        public bool Picking {get;set;}
        public bool CloseUp {get; private set;}
        public bool IsSpeaking => speak>0;
        public bool Baked => frames!=null && frames.Length==121;
        public float WalkAmount {get;private set;}
        public Vector3 Destination {get; private set;}
        public bool FastWalking=>Moving&&fast;
        public event Action Arrived;

        readonly Dictionary<string,Transform> bones=new Dictionary<string,Transform>();
        readonly Dictionary<Transform,Quaternion> rest=new Dictionary<Transform,Quaternion>();
        readonly Dictionary<Transform,Quaternion> bindWorld=new Dictionary<Transform,Quaternion>();
        readonly string[] keys={"Fcl_MTH_Fun","Fcl_BRW_Surprised","Fcl_MTH_Down","Fcl_ALL_Surprised","Fcl_ALL_Angry","Fcl_EYE_Close","Fcl_MTH_A","Fcl_MTH_I","Fcl_MTH_U","Fcl_MTH_E","Fcl_MTH_O"};
        Vrm10Instance vrm;
        public int BoundBones {get;private set;}
        int wink,browSmile,softEyes;
        readonly float[] values=new float[11];
        readonly int[] indices=new int[11];
        Transform waist;
        Vector3 waistHome;
        Transform[] gestures;
        Quaternion[] previousPose;
        bool blending;
        StepFrame[] frames;
        float clock, yaw, targetYaw, zoom, blinkAt, speak, talkAge;
        float gestureTime=100, emoteTime=100, moveTime, walkSwing, moveMix, lead, gait, tiltLag;
        int count;
        float stepTime,stride,startAngle,heading,exitAngle,turnIn,turnOut,startAmount;
        bool ready,fast,chosen,toPreset;
        Vector3 origin,spot,prop;
        CompanionExpression emotion;
        CompanionAction action;
        public Transform Bone(string key)=>bones[key];
        struct Leg {
            public Transform upper,lower,foot;
            public Vector3 sole;
            public float thigh,shin;
        }
        Leg right,left;
        bool yogaOutfit;
        Leg ReadLeg(string side){
            var a=Bone(side+"UpperLeg");var b=Bone(side+"LowerLeg");var c=Bone(side+"Foot");
            return new Leg{upper=a,lower=b,foot=c,sole=transform.InverseTransformPoint(c.position),
                thigh=Vector3.Distance(a.position,b.position),shin=Vector3.Distance(b.position,c.position)};
        }
        // Keep the established gesture scripts and touch regions usable with VRM names.
        void Alias(string old,string current)=>bones[old]=bones[current];
        void BindNames(){
            // Read the actual VRM mapping. Imported VRoid joints have non-zero
            // local bind rotations and cannot be reoriented or matched by name.
            vrm=GetComponent<Vrm10Instance>();
            vrm.UpdateType=Vrm10Instance.UpdateTypes.None;
            for(int i=0;i<(int)HumanBodyBones.LastBone;i++){
                var id=(HumanBodyBones)i;
                Transform node=vrm.Humanoid.GetBoneTransform(id);
                if(!node)continue;
                string name=id.ToString();
                name=char.ToLowerInvariant(name[0])+name.Substring(1);
                // Unity calls the first two thumb segments proximal/intermediate.
                name=name.Replace("ThumbProximal","ThumbMetacarpal").Replace("ThumbIntermediate","ThumbProximal");
                bones[name]=node;BoundBones++;
            }
            Alias("腰","hips");Alias("下半身","hips");Alias("上半身","spine");Alias("上半身2","chest");
            Alias("上半身3","upperChest");Alias("首","neck");Alias("頭","head");
            foreach(var s in new[]{".R",".L"}){
                string side=s==".R"?"right":"left";
                Alias("足"+s,side+"UpperLeg");Alias("ひざ"+s,side+"LowerLeg");Alias("足首"+s,side+"Foot");
                Alias("足先EX"+s,side+"Toes");Alias("目"+s,side+"Eye");
                Alias("肩"+s,side+"Shoulder");Alias("腕"+s,side+"UpperArm");Alias("ひじ"+s,side+"LowerArm");
                Alias("手首"+s,side+"Hand");
            }
        }
        void Awake(){Initialize();}
        public void Initialize(){
            if(ready)return;
            Application.targetFrameRate=60;
            foreach(var b in GetComponentsInChildren<Transform>(true)){
                bones[b.name]=b;
                rest[b]=b.localRotation;
                bindWorld[b]=Quaternion.Inverse(transform.rotation)*b.rotation;
            }
            yogaOutfit=name=="Yoga";
            BindNames();BindFingers();BindArms();
            gestures=Array.FindAll(Bone("spine").GetComponentsInChildren<Transform>(true),
                t=>!t.name.StartsWith("J_Sec_",StringComparison.Ordinal));
            previousPose=new Quaternion[gestures.Length];
            waist=Bone("hips");waistHome=waist.localPosition;
            right=ReadLeg("right");left=ReadLeg("left");
            if(walk)frames=JsonUtility.FromJson<Stroll>(walk.text).frames;
            for(int i=0;i<keys.Length;i++){
                indices[i]=skin.sharedMesh.GetBlendShapeIndex(keys[i]);
                if(indices[i]<0)throw new InvalidOperationException("Missing VRM expression "+keys[i]);
            }
            foreach(var renderer in GetComponentsInChildren<SkinnedMeshRenderer>()) renderer.updateWhenOffscreen=true;
            wink=skin.sharedMesh.GetBlendShapeIndex("Fcl_EYE_Close_R");
            browSmile=skin.sharedMesh.GetBlendShapeIndex("Fcl_BRW_Fun");
            softEyes=skin.sharedMesh.GetBlendShapeIndex("Fcl_EYE_Fun");
            if(wink<0||browSmile<0||softEyes<0)throw new InvalidOperationException("VRoid expressions missing");
            // Capture the bind pose before the first procedural animation sample.
            if(Application.isPlaying){var runtime=vrm.Runtime;}
            if(!IsResident&&!SpareOutfit)studio.Load();
            floor.Initialize(studio);
            QualitySettings.antiAliasing=4;
            if(IsResident)clock=name=="Chengyin"?1.17f:2.52f;
            blinkAt=IsResident?clock+(name=="Chengyin"?1.61f:3.3f):2.45f;ready=true;
            PlaceAtHome();
        }
        void PlaceAtHome(){
            action=CompanionAction.None;gestureTime=emoteTime=100;speak=0;
            CloseUp=Picking=CustomWalk=AtCustom=AtWindow=Moving=blending=false;
            WalkAmount=zoom=tiltLag=0;yaw=targetYaw=Facing(false);
            spot=HomePosition;spot.y=floor.Height(spot);Destination=spot;
            Tick(0);
        }
        public void ChangeRoom(int id){
            if(Moving)return;
            UnderUmbrella=false;
            ClearRest();studio.EnterRoom(id);
            PlaceAtHome();
        }
        public void ToggleView(){if(!Moving)CloseUp=!CloseUp;}
        public void Drag(float dx){if(!Moving)targetYaw=Mathf.Clamp(targetYaw-150*dx,-125,125);}
        float Facing(bool away)=>studio.Level||studio.Kitchen||studio.Bath||studio.Lake?0:studio.Bedroom?studio.BedroomAngle:(away?12:0);
        public void TurnForPom(float dx){
            if(!Moving&&pom&&pom.Active)targetYaw=Mathf.Repeat(targetYaw-240*dx+180,360)-180;
        }
        public void FaceMe(){if(!Moving)targetYaw=Facing(AtWindow);}
        public void React(CompanionAction act,CompanionExpression exp,float duration)=>
            React(act,exp,duration,false);
        public void React(CompanionAction act,CompanionExpression exp,float duration,bool explicitGesture){
            if(Moving)return;
            if(act==CompanionAction.Walk){
                bool away=!AtWindow&&!AtCustom;
                if(!BeginWalk(away?PresetPosition:HomePosition,false,false,away))return;
            }else FaceMe();
            speak=duration;talkAge=0;
            emotion=exp;emoteTime=0;
            // Dialogue, petting and observation prompts can change the voice and
            // expression without resetting the hands, their phase or an explicit pose.
            if(!explicitGesture&&act!=CompanionAction.Walk&&RequestedCare!=IdleCare.None)return;
            SaveGesture();
            deliberateGesture=explicitGesture;
            action=act;gestureTime=0;
        }
        public bool TryWalk(Vector3 target,bool fast=false){
            if(!BeginWalk(target,fast,true,false))return false;
            SaveGesture();
            action=CompanionAction.Walk;emotion=CompanionExpression.Smile;
            emoteTime=gestureTime=talkAge=0;speak=.78f;
            return true;
        }
        static float TurnDuration(float a,float b){
            float degrees=Mathf.Abs(Mathf.DeltaAngle(a,b));
            return degrees<.1f?0:Mathf.Clamp(.15f+degrees*.0039f,.21f,.84f);
        }
        bool BeginWalk(Vector3 target,bool brisk,bool custom,bool away){
            if(Moving||!floor.CanWalk(spot,target,out var goal))return false;
            Vector3 delta=goal-spot;delta.y=0;
            float length=delta.magnitude;
            // A second map selection can finish within a few mm of home.
            // Still let the return button restore the regular room framing.
            if(custom&&length<.035f)return false;
            chosen=custom;toPreset=away;
            CustomWalk=custom||AtCustom;
            origin=spot;Destination=goal;startAmount=WalkAmount;
            fast=brisk&&length>.48f;
            count=Mathf.Max(2,Mathf.RoundToInt(length/(fast?.352f:.305f))+1);
            stride=length/(count-1);
            stepTime=(fast?.295f:.414f)*Mathf.Lerp(.62f,1,Mathf.Clamp01(length/.48f));
            startAngle=yaw;heading=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;exitAngle=Facing(away);
            turnIn=TurnDuration(startAngle,heading);turnOut=TurnDuration(heading,exitAngle);
            CloseUp=false;Moving=true;moveTime=0;
            return true;
        }
        static float Ease(float f){f=Mathf.Clamp01(f);return f*f*(3-2*f);}
        static float Gate(float t,float fadeIn,float end,float fadeOut){return Ease(t/fadeIn)*Ease((end-t)/fadeOut);}
        void Update(){Tick(Mathf.Min(.06f,Time.deltaTime));}

        // Each contact is expressed in the moving actor frame. The supporting foot
        // cancels root translation until it is lifted for its next step.
        struct Contact {
            public Vector3 p;
            public Quaternion r;
            public Contact(Vector3 p,Quaternion r){this.p=p;this.r=r;}
        }
        Contact Step(Leg leg,int side,int step,float u,float advance){
            bool swing=(step&1)==side;
            int begin=swing?Mathf.Max(0,step-1):step;
            int end=swing?Mathf.Min(count-1,step+1):begin;
            var p=leg.sole;
            p.z+=(Mathf.Lerp(begin,end,Ease(u))-advance)*stride;
            float arch=swing?Mathf.Sin(Mathf.PI*u):0;
            arch*=arch*Mathf.Clamp01(stride/.25f);
            p.y+=arch*(fast?.084f:.061f);
            float toe=(fast?14:10)*Mathf.Sin(2*Mathf.PI*u)*arch;
            return new Contact(p,Quaternion.Euler(toe,0,0));
        }
        // Take small pivot steps through a heading change rather than spinning
        // two flat shoes in place. Each pivot starts and ends with feet together.
        Contact Pivot(Leg leg,bool isRight,float angle,int step,int steps,float u,float body){
            bool swing=((step&1)==0)==(isRight==(angle>0));
            int begin=swing?Mathf.Max(0,step-1):step;
            int end=swing?Mathf.Min(steps-1,step+1):begin;
            float foot=Mathf.Lerp(begin,end,Ease(u))/(steps-1);
            var rotation=Quaternion.Euler(0,(foot-body)*angle,0);
            Vector3 p=rotation*leg.sole;
            if(swing)p.y+=.034f*Mathf.Clamp01(Mathf.Abs(angle)/50)*Mathf.Pow(Mathf.Sin(u*Mathf.PI),2);
            return new Contact(p,rotation);
        }
        void Turn(float start,float end,float t,out Contact r,out Contact l,out float lateral,out float down){
            float angle=Mathf.DeltaAngle(start,end);
            int steps=Mathf.Max(2,Mathf.CeilToInt(Mathf.Abs(angle)/48)+1);
            t=Mathf.Clamp01(t);
            float body=Ease(t),s=t*steps;
            int step=Mathf.Min(steps-1,(int)s);
            float u=s-step;
            yaw=start+angle*body;lead=Mathf.Clamp(angle/115,-1,1)*Mathf.Sin(t*Mathf.PI);
            r=Pivot(right,true,angle,step,steps,u,body);l=Pivot(left,false,angle,step,steps,u,body);
            lateral=.012f*(angle>0?-1:1)*Mathf.Sin(s*Mathf.PI)*Mathf.Clamp01(Mathf.Abs(angle)/48);
            down=.011f*Mathf.Abs(lead);
        }
        void Travel(float t,out Contact r,out Contact l,out float lateral,out float down){
            gait=Mathf.Clamp(t/stepTime,0,count);
            int step=Mathf.Min(count-1,Mathf.FloorToInt(gait));
            float u=gait-step;
            float advance=gait<1?.5f*gait*gait:gait>count-1?count-1-.5f*(count-gait)*(count-gait):gait-.5f;
            float progress=advance/(count-1);
            spot=Vector3.Lerp(origin,Destination,progress);
            spot.y=floor.Height(spot);
            WalkAmount=Mathf.Lerp(startAmount,toPreset?1:0,progress);
            yaw=heading;
            moveMix=Gate(gait,.43f,count,.43f)*Mathf.Clamp01(stride/.24f);
            r=Step(right,0,step,u,advance);l=Step(left,1,step,u,advance);
            if(Baked){
                float sample=40+20*((step&1)+u);
                int i=(int)sample;float v=sample-i;
                lateral=Mathf.Lerp(frames[i].side,frames[i+1].side,v)*moveMix;
                down=Mathf.Lerp(frames[i].down,frames[i+1].down,v)*moveMix;
            }else{
                lateral=-.026f*Mathf.Sin(gait*Mathf.PI)*moveMix;
                down=(.022f+.008f*Mathf.Cos(2*gait*Mathf.PI))*moveMix;
            }
            if(fast){lateral*=.86f;down*=1.17f;}
        }
        void Ground(ref Contact foot){
            Vector3 at=transform.TransformPoint(foot.p);
            at.y=spot.y;foot.p.y+=floor.Height(at)-spot.y;
        }
        float Clearance(Leg leg,Contact target){
            Vector3 d=transform.TransformPoint(target.p)-leg.upper.position;
            float length=leg.thigh+leg.shin-.0001f;
            return -d.y-Mathf.Sqrt(Mathf.Max(0,length*length-d.x*d.x-d.z*d.z));
        }
        void PoseLeg(Leg leg,Contact target){
            Transform a=leg.upper,b=leg.lower,c=leg.foot;
            a.localRotation=rest[a];b.localRotation=rest[b];c.localRotation=rest[c];
            Vector3 toFoot=transform.TransformPoint(target.p)-a.position;
            if((toFoot-(c.position-a.position)).sqrMagnitude>1e-10f){
                float d=Mathf.Clamp(toFoot.magnitude,Mathf.Abs(leg.thigh-leg.shin)+.00001f,leg.thigh+leg.shin-.00001f);
                var axis=toFoot.normalized;
                float along=(leg.thigh*leg.thigh-leg.shin*leg.shin+d*d)/(2*d);
                var pole=transform.forward;
                if(OnMat)pole+=transform.right*((leg.upper==right.upper?-.041f:.041f)*picnicSit);
                var bend=Vector3.ProjectOnPlane(pole,axis).normalized;
                var knee=axis*along+bend*Mathf.Sqrt(Mathf.Max(0,leg.thigh*leg.thigh-along*along));
                a.rotation=Quaternion.FromToRotation(b.position-a.position,knee)*a.rotation;
                b.rotation=Quaternion.FromToRotation(c.position-b.position,axis*d-knee)*b.rotation;
            }
            c.rotation=transform.rotation*target.r*bindWorld[c];
        }
        public void Tick(float dt){
            if(pom)pom.Step(dt);
            clock+=dt;gestureTime+=dt;emoteTime+=dt;talkAge+=dt;
            if(TravelFrame!=null&&action!=CompanionAction.None){
                gestureTime=Mathf.Min(gestureTime,1.02f);emoteTime=Mathf.Min(emoteTime,.94f);
            }
            speak=Mathf.Max(0,speak-dt);
            float k=1-Mathf.Exp(-dt*8);
            zoom=Mathf.Lerp(zoom,CloseUp?1:0,k);
            moveMix=lead=gait=0;
            float lateral=0,down=0;
            bool arrived=false;
            Contact r=new Contact(right.sole,Quaternion.identity),l=new Contact(left.sole,Quaternion.identity);
            if(Moving){
                if(!AtPastime)moveTime+=dt;
                float travel=stepTime*count;
                float t=moveTime-turnIn;
                if(t<0)Turn(startAngle,heading,moveTime/turnIn,out r,out l,out lateral,out down);
                else if(t<travel)Travel(t,out r,out l,out lateral,out down);
                else{
                    spot=Destination;
                    WalkAmount=toPreset?1:0;
                    if(t<travel+turnOut)Turn(heading,exitAngle,(t-travel)/turnOut,out r,out l,out lateral,out down);
                    else{
                        Moving=false;
                        AtWindow=toPreset;
                        AtCustom=CustomWalk=chosen;
                        yaw=targetYaw=exitAngle;
                        action=CompanionAction.Nod;gestureTime=0;
                        arrived=true;
                    }
                }
            }else yaw=Mathf.LerpAngle(yaw,targetYaw,k);
            waistOffset=0;
            if(studio.Park)ParkLegs(ref r,ref l,ref lateral,ref down);
            transform.SetPositionAndRotation(spot,Quaternion.Euler(0,yaw,0));
            if(Furniture==2)transform.SetPositionAndRotation(BedCentre,Quaternion.Euler(0,61.64065f,0));
            Ground(ref r);Ground(ref l);
            waist.localRotation=rest[waist];
            waist.localPosition=waistHome+waist.parent.InverseTransformVector(transform.right*lateral+transform.forward*waistOffset);
            PomFeet(ref r,ref l);
            down=Mathf.Max(down,Mathf.Max(Clearance(right,r),Clearance(left,l)));
            waist.localPosition-=waist.parent.InverseTransformVector(Vector3.up*down);
            PoseLeg(right,r);PoseLeg(left,l);
            walkSwing=Mathf.Clamp(Vector3.Dot(right.foot.position-left.foot.position,transform.forward)/.3079f,-1.15f,1.15f);
            tiltLag=Mathf.Lerp(tiltLag,lead*5+walkSwing*3,1-Mathf.Exp(-dt*9));
            StepCare(dt);
            float overhead=action==CompanionAction.Stretch?Gate(gestureTime,.62f,3.02f,.75f):0;
            if(!IsResident)studio.ArmReach=Mathf.Lerp(studio.ArmReach,overhead,1-Mathf.Exp(-dt*10));
            UpperBody();
            if(blending)BlendGesture();
            PomTorso();
            if(Furniture==2)waist.localPosition=waistHome;
            PoseRest(dt);
            DayPose();
            CarePose();
            Attention(dt);SeatGlance(dt);
            BashfulGesture();
            if(studio.Park)ParkArms();
            if(UnderUmbrella)UmbrellaPose();
            // Constrain the final blended pose, including interruptions and
            // additive touch offsets, before sleeves and hair are simulated.
            FinishArms(dt);
            // Only UniVRM spring physics runs after our body, gaze and hand poses.
            if(dt>0 && Application.isPlaying)vrm.Runtime.SpringBone.Process(dt);
            FitSeatedCloth();
            if(pom)pom.FabricStep(clock*2.46f,walkSwing*moveMix,1-Mathf.Clamp01(Sitting+Lying));
            MealTick(TravelFrame!=null?0:dt);
            Face(dt);
            RestFace();MoodFace(dt);DailyExpression();HomeBiteFace();ShyFace(dt);CareExpression();
            if(pom)pom.ApplyFace();
            Shadow();
            if(!IsResident)Frame(mainCamera.aspect);
            if(arrived)Arrived?.Invoke();
        }
        // Interrupting a line should not teleport a raised hand to the hip.
        // Only blend the upper body, keeping planted feet under the IK solver.
        void SaveGesture(){
            // The care layer fades independently. Saving it as a base pose
            // would apply its torso and wrist offsets twice on the next frame.
            blending=!CarePoseActive&&gestureTime<3.3f;
            if(!blending)return;
            for(int i=0;i<gestures.Length;i++)previousPose[i]=gestures[i].localRotation;
        }
        void BlendGesture(){
            float t=Ease(gestureTime/.21f);
            if(t>=1){blending=false;return;}
            for(int i=0;i<gestures.Length;i++){
                Transform joint=gestures[i];
                joint.localRotation=Quaternion.Slerp(previousPose[i],joint.localRotation,t);
            }
        }
        void Rotate(string name,float x,float y,float z){
            var t=Bone(name);
            var spin=transform.rotation*Quaternion.Euler(x,y,z)*Quaternion.Inverse(transform.rotation);
            t.rotation=spin*t.parent.rotation*rest[t];
        }
        public void LookAtProp(string name){
            switch(name){
                case "bear":prop=new Vector3(1.48f,.87f,-3.34f);break;
                case "moon":prop=new Vector3(1.85f,2.65f,-3.01f);break;
                case "sofa":prop=new Vector3(1.14f,.69f,-1.33f);break;
                default:prop=new Vector3(-.84f,1.18f,-2.1f);break;
            }
        }
        void Reach(bool rightSide,Vector3 wrist,Vector3 pole,Vector3 fingers,Vector3 thumb,float weight){
            if(weight<=0)return;
            var arm=arms[rightSide?0:1];
            // Authored reach heights are relative to the former shoulder height.
            wrist.y+=transform.InverseTransformPoint(arm.upper.position).y-1.335f;
            SolveArm(arm,wrist,pole,fingers,thumb,weight);
        }

        readonly Transform[,] knuckles=new Transform[2,12];
        void BindFingers(){
            string[] digits={"Index","Middle","Ring","Little"};
            string[] segments={"Proximal","Intermediate","Distal"};
            for(int side=0;side<2;side++)
                for(int i=0;i<12;i++)
                    bones.TryGetValue((side==0?"right":"left")+digits[i/3]+segments[i%3],out knuckles[side,i]);
        }
        void Curl(int side,float grip,float pointing,float weight=1){
            for(int i=0;i<12;i++){
                Transform joint=knuckles[side,i];if(!joint)continue;
                float flex=i%3==0?9:i%3==1?13:7;
                float amount=i<3?grip*(1-pointing):grip+pointing*1.18f;
                var goal=rest[joint]*Quaternion.Euler(0,0,(side==0?-1:1)*flex*(.83f+.13f*(i/3))*amount);
                joint.localRotation=weight>=1?goal:Quaternion.Slerp(joint.localRotation,goal,weight);
            }
        }
        void UpperBody(){
            float t=gestureTime;
            float wave=action==CompanionAction.Wave?Gate(t,.49f,2.76f,.58f):0;
            float nod=action==CompanionAction.Nod?Gate(t,.22f,1.58f,.48f)*Mathf.Sin(7.8f*t)*10:0;
            float tilt=action==CompanionAction.TiltHead?Gate(t,.45f,2.7f,.65f)*12:0;
            float show=action==CompanionAction.Present?Gate(t,.68f,2.94f,.77f):0;
            float hair=action==CompanionAction.Hair?Gate(t,.64f,2.76f,.65f):0;
            float clasp=action==CompanionAction.Clasp?Gate(t,.58f,activity==DayTask.Wish?5f:2.7f,.64f):0;
            float bow=action==CompanionAction.Bow?Gate(t,.68f,2.27f,.76f):0;
            float think=action==CompanionAction.Think?Gate(t,.60f,3.05f,.61f):0;
            Vector3 toward=transform.InverseTransformPoint(prop)-Vector3.up*1.3f;
            float side=toward.x>=0?1:-1;
            float turn=side*show;
            float breath=Mathf.Sin(clock*1.92f);
            float sway=1.05f*Mathf.Sin(clock*1.17f)*(1-.6f*moveMix);
            float swing=-walkSwing*(16+moveMix*(fast?11:3));
            float hello=wave*Mathf.Sin((t-.43f)*9.15f);
            float tiltBody=sway+.88f*moveMix*Mathf.Sin(gait*Mathf.PI);
            Rotate("spine",breath*.72f+moveMix*(fast?5.8f:3.05f)+bow*11,walkSwing*2.9f+turn*15+lead*4,tiltBody*.57f);
            Rotate("chest",breath*.59f+bow*6,walkSwing*2.3f+turn*17+lead*6,tiltBody*.43f);
            Rotate("neck",nod*.45f+bow*5,turn*15+lead*5,tilt*.38f-3*hair+think*2);
            Rotate("head",nod*.55f+clasp*5+bow*6-think*4-show*toward.normalized.y*23-moveMix*2+Mathf.Sin(clock*1.6f)*.86f,
                Mathf.Sin(clock*.91f)*2.45f+turn*24+lead*11-(AtWindow&&!Moving?6:0)-think*5,tilt*.62f-wave*4.6f-6*hair+think*7);
            // A small saccade leads each turn. Avoid exaggerating the eye bones
            // when the head is already pointing at a prop.
            float focusX=Mathf.Sin(clock*.73f)*1.32f+lead*4.4f+turn*2.7f-think*3;
            float focusY=Mathf.Sin(clock*1.29f)*.68f+bow*2.3f-think*3;
            Rotate("leftEye",focusY,focusX,0);Rotate("rightEye",focusY,focusX,0);
            Rotate("rightShoulder",0,0,2.2f*wave-.75f*walkSwing);
            Rotate("leftShoulder",0,0,-.75f*walkSwing);
            // The imported VRM is T-posed. Lower both arms in character space
            // before adding the elbow swing. Keep arm and opposite ankle in phase.
            // Spread the hands just enough to clear the flared sides on Outfit01.
            float relax=(SpareOutfit&&name=="Petal"?61.8f:name=="Soft"?67.5f:name=="Winter"?69.3f:74.4f)+breath*.68f+moveMix*1.6f;
            float flex=-12-moveMix*(fast?16:5);
            Rotate("leftUpperArm",swing,0,relax);
            Rotate("rightUpperArm",-swing,0,-relax);
            Rotate("leftLowerArm",flex,0,2.4f);
            Rotate("rightLowerArm",flex,0,-2.4f);
            Rotate("leftHand",3,-2,2.6f);
            Rotate("rightHand",3,2,-2.6f);
            if(wave>0){
                var wrist=new Vector3(.294f+.035f*hello,1.423f+.011f*Mathf.Sin(5*t),.176f);
                var fingers=new Vector3(.14f+.43f*Mathf.Sin((t-.49f)*9.15f),1,-.065f);
                Reach(true,wrist,new Vector3(1,-1,.34f),fingers,Vector3.left,wave);
            }
            if(show>0){
                Vector3 point=(toward.normalized+new Vector3(.68f*side,.06f,0)).normalized;
                Vector3 reach=new Vector3(.11f*side,1.295f,-.058f)+point*.382f;
                Reach(side>0,reach,new Vector3(side,-1,0),point,Vector3.up,show);
            }
            if(hair>0){
                float brush=Mathf.Sin(t*5.75f)*.012f;
                Reach(true,new Vector3(.165f+brush,1.402f+brush,.117f),new Vector3(1,-.83f,.74f),
                    new Vector3(-.38f,.88f,-.19f),Vector3.back,hair);
            }
            if(think>0){
                Reach(true,new Vector3(.117f,1.318f,.195f),new Vector3(.69f,-1,.18f),
                    new Vector3(-.57f,.76f,-.26f),Vector3.back,think);
            }
            if(clasp>0||bow>0){
                float y=Mathf.Lerp(1.217f+.013f*Mathf.Sin(t*6),1.094f,bow);
                for(int sign=-1;sign<=1;sign+=2)
                    Reach(sign==1,new Vector3(.041f*sign,y,.217f+bow*.021f),new Vector3(.93f*sign,-1,.15f),
                        new Vector3(-.26f*sign,1,-.14f),Vector3.back,clasp+bow);
            }
            float grip=1+moveMix*(fast?.9f:.25f)-.67f*clasp-.45f*bow;
            Curl(0,grip-.93f*wave-.58f*hair-.65f*show,think);
            Curl(1,grip-.65f*show,0);
            AdditionalGestures();
            DailyGesture();
        }
        void Face(float dt){
            float fade=1-Ease((emoteTime-3.5f)/1.2f);
            float step=1-Mathf.Exp(-dt*10);
            if(clock>blinkAt+.20f)blinkAt=clock+2.55f+1.5f*Mathf.Abs(Mathf.Sin(clock*2.813f));
            float t=clock-blinkAt;
            float blink=t<0?0:t<.074f?Ease(t/.074f):1-Ease((t-.074f)/.126f);
            float oneEye=action==CompanionAction.Peace?Gate(gestureTime-.73f,.115f,.64f,.165f):0;
            // Avoid closing both eyes over the intentional one-eye cue or the first smile.
            bool cue=(Mood==7&&clock%2.4f<.94f)||(Mood==0&&emoteTime<1.32f&&
                (emotion==CompanionExpression.Wink||emotion==CompanionExpression.Laugh));
            if(oneEye>0||cue)blink=0;
            skin.SetBlendShapeWeight(wink,100*oneEye);
            int vowel=(int)(talkAge*7.8f);
            int slot=(vowel*7+vowel/3)%5;
            float pulse=37+15*Mathf.Sin(talkAge*28);
            if(speak<.12f||vowel%8==6)pulse=0;
            for(int i=0;i<indices.Length;i++){
                float goal=i==0?23:0;
                if(i<5&&(int)emotion==i+1)goal=Mathf.Lerp(goal,i==0?89:76,fade);
                if(i==0&&(int)emotion>2)goal*=1-fade;
                if(i==5)goal=blink*100;
                if(i>=6)goal=i==6+slot?pulse*(1-.006f*values[3]):0;
                if(OnMat&&i==6)goal=Mathf.Max(goal,47*Gate(activityTime-7.61f,.19f,.55f,.17f));
                values[i]=i==5?goal:Mathf.Lerp(values[i],goal,i>5?Mathf.Min(1,step*2):step);
                skin.SetBlendShapeWeight(indices[i],i==0?values[i]*(speak>0?.60f:.89f):values[i]);
            }
            skin.SetBlendShapeWeight(browSmile,values[0]*.37f);
            skin.SetBlendShapeWeight(softEyes,values[0]*.16f*(1-blink)*(1-oneEye));
        }
        void Shadow(){
            bool grounded=activity!=DayTask.Swim&&Furniture!=2&&Sitting<.33f;
            contact.gameObject.SetActive(grounded);
            leftFoot.gameObject.SetActive(grounded);rightFoot.gameObject.SetActive(grounded);
            contact.position=transform.position+transform.forward*waistOffset+new Vector3(.052f,.004f,.006f);
            Foot(rightFoot,right);Foot(leftFoot,left);
        }
        void Foot(Transform shadow,Leg leg){
            var p=leg.foot.position+.046f*leg.foot.forward;
            p.y=spot.y;p.y=floor.Height(p)+.004f;
            shadow.SetPositionAndRotation(p,Quaternion.Euler(90,leg.foot.eulerAngles.y,0));
            shadow.localScale=new Vector3(.145f,.315f,1)*Mathf.Clamp01(1-(leg.foot.position.y-p.y-leg.sole.y)*8);
        }
        public void Frame(float aspect){
            if(TravelFrame!=null){TravelFrame(aspect);return;}
            if(FacingTable){FrameTable();return;}
            studio.PomFocus=pom?pom.Focus:0;
            studio.FrameCharacter(transform.position+transform.forward*waistOffset+Vector3.forward*(ToiletSit*.426f)+DeskFocus,aspect,zoom,WalkAmount,CustomWalk,Picking);
            if(DeskSit>0)studio.ShowDiningTable(DeskSit);
            if(Furniture!=0&&!studio.Flying&&(!studio.Observing||Furniture==2))studio.FrameFurniture(transform.position,aspect,Furniture,Sitting,Lying);
        }
    }
}

