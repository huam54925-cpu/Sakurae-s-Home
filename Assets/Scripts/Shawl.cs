using UnityEngine;
using UnityEngine.Rendering;

namespace PinkCompanion {
    public partial class CharacterCompanionController {
        // Imported VRMs have different bind rotations. Remove the bind rotation
        // before applying the chest's motion to the shared garment.
        internal Quaternion ClothFrame(Transform joint)=>joint.rotation*Quaternion.Inverse(bindWorld[joint]);
    }

    public partial class CompanionUI {
        Mesh shawl;
        SkinnedMeshRenderer shawlSkin;
        readonly Transform[] pins=new Transform[5];
        CharacterCompanionController shawlOwner;
        Transform shoulderL,shoulderR,chest;
        readonly Transform[] wrists=new Transform[2];
        readonly float[] opening=new float[2];
        float tail,tailVelocity,previousYaw;
        bool wrapped;
        public bool HasShawl=>wrapped;
        public bool ShawlVisible=>shawlSkin&&shawlSkin.enabled;
        void MakeShawl(){
            // Reuse the textile's double-sided material. The shelf and original
            // draped FBX stay unchanged. There is one reusable skin for all outfits.
            var root=HomeGroup(careTools,"Shoulder shawl",Vector3.zero);
            shawlSkin=root.gameObject.AddComponent<SkinnedMeshRenderer>();
            shawlSkin.sharedMaterial=goods["Blanket_01_Draped"].GetComponentInChildren<MeshRenderer>().sharedMaterial;
            shawlSkin.shadowCastingMode=ShadowCastingMode.Off;
            shawlSkin.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            var labels=new[]{"Chest","Right shoulder","Left shoulder","Right hem","Left hem"};
            var bind=new Matrix4x4[pins.Length];
            for(int k=0;k<pins.Length;k++){
                pins[k]=HomeGroup(root,labels[k],Vector3.zero);
                bind[k]=Matrix4x4.identity;
            }
            const int columns=64,rows=26,stride=columns+1;
            var p=new Vector3[stride*(rows+1)];
            var tex=new Vector2[p.Length];
            var foldIn=new Vector3[p.Length];
            var open=new[]{new Vector3[p.Length],new Vector3[p.Length]};
            var weights=new BoneWeight[p.Length];
            var tris=new int[columns*rows*6];
            int ti=0;
            for(int j=0;j<=rows;j++){
                float v=(float)j/rows;
                float shoulder=Mathf.Sqrt(1-Mathf.Pow(Mathf.Max(0,1-v*2.76f),2));
                float sleeve=Mathf.SmoothStep(0,1,Mathf.Clamp01(v*2.3f));
                float hang=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.66f,v));
                float edge=j==0||j==rows?-.004f:j==1||j==rows-1?.003f:0;
                for(int i=0;i<=columns;i++){
                    float u=(float)i/columns;
                    float a=(u-.5f)*(6.21f-.10f*v);
                    float c=-Mathf.Cos(a),s=Mathf.Sin(a);
                    float front=Mathf.Max(0,c);
                    float fold=(.004f+.010f*v)*Mathf.Cos(a*13+.55f*v)+edge;
                    float rx=.096f+.134f*shoulder+.043f*sleeve+fold;
                    float rz=.093f+.022f*shoulder+.018f*sleeve+fold;
                    float chestDepth=.092f*shoulder+.082f*Mathf.Sin(v*Mathf.PI*.92f);
                    int b=j*stride+i;
                    float y=-.4f*v-.053f*front+.013f*Mathf.Cos(a*5)*v;
                    p[b]=new Vector3(s*rx,y,c*rz+front*chestDepth+.008f);
                    tex[b]=new Vector2(u,1-v);
                    // When the arms relax, the front drops back against the chest.
                    float sign=s>0?1:-1;
                    float r=a-sign*(.045f+.15f*hang)*front;
                    Vector3 Relaxed(float angle){
                        float z=-Mathf.Cos(angle);
                        float x=Mathf.Sin(angle);
                        return new Vector3(x*rx,y+.044f*x*x*hang,z*rz+Mathf.Max(0,z)*.061f*shoulder+.009f);
                    }
                    var resting=Relaxed(r);
                    foldIn[b]=resting-p[b];
                    // Sweep either lapel out of the forearm's path. The collar
                    // stays pinned while each free side moves independently.
                    float sweep=Mathf.Abs(a)/Mathf.PI;
                    float loosen=Mathf.SmoothStep(0,1,Mathf.Clamp01(v*2.7f));
                    float outAngle=r*(1-.428f*loosen);
                    var raised=Relaxed(outAngle)+Vector3.up*(.042f*loosen*sweep*v);
                    open[s>0?0:1][b]=raised-resting;
                    float side=Mathf.Abs(s)*(.48f+.52f*shoulder);
                    float hem=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.32f,.99f,v));
                    int pin=s>0?1:2;
                    weights[b]=new BoneWeight{boneIndex0=0,boneIndex1=pin,boneIndex2=pin+2,
                        weight0=1-side,weight1=side*(1-hem),weight2=side*hem};
                    if(i==columns||j==rows)continue;
                    tris[ti++]=b;tris[ti++]=b+1;tris[ti++]=b+stride;
                    tris[ti++]=b+1;tris[ti++]=b+stride+1;tris[ti++]=b+stride;
                }
            }
            shawl=new Mesh{name="Shoulder blanket",vertices=p,uv=tex,triangles=tris,bindposes=bind,boneWeights=weights};
            shawl.RecalculateNormals();shawl.RecalculateBounds();
            shawl.AddBlendShapeFrame("Relax",100,foldIn,null,null);
            shawl.AddBlendShapeFrame("Right opening",100,open[0],null,null);
            shawl.AddBlendShapeFrame("Left opening",100,open[1],null,null);
            shawlSkin.sharedMesh=shawl;shawlSkin.bones=pins;shawlSkin.rootBone=pins[0];
            shawlSkin.localBounds=new Bounds(Vector3.down*.2f,new Vector3(1.25f,.94f,1.16f));
            shawlSkin.quality=SkinQuality.Bone4;
        }
        bool PuttingOn=>Observing&&task==DayTask.Wrap&&phase==Stage.Activity;
        void FollowShawl(float dt){
            if(!shawlSkin)return;
            controller.pom.ShawlSurface=shawlSkin;
            bool active=(wrapped||PuttingOn)&&!Traveling&&!Swimming&&!beforeShower&&
                controller.Furniture!=2&&(!ActivityOverlay||PhoneOpen)&&
                !(Observing&&phase==Stage.Activity&&task!=DayTask.Wrap&&task!=DayTask.Hug&&task!=DayTask.Drink&&
                    task!=DayTask.Tissue&&task!=DayTask.Television&&task!=DayTask.Phone&&task!=DayTask.Eat&&task!=DayTask.PlayPom);
            if(!active){shawlSkin.enabled=false;return;}
            if(shawlOwner!=controller||!shawlSkin.enabled){
                shawlOwner=controller;
                chest=controller.Bone("upperChest");
                shoulderR=controller.Bone("rightUpperArm");shoulderL=controller.Bone("leftUpperArm");
                wrists[0]=controller.Bone("rightHand");wrists[1]=controller.Bone("leftHand");
                opening[0]=opening[1]=0;
                previousYaw=controller.transform.eulerAngles.y;tail=tailVelocity=0;
            }
            shawlSkin.enabled=true;
            var axis=controller.ClothFrame(chest);
            var span=shoulderR.position-shoulderL.position;
            var top=(shoulderR.position+shoulderL.position)*.5f+axis*new Vector3(0,.088f,-.006f);
            float yaw=controller.transform.eulerAngles.y;
            float turn=dt>0?Mathf.Clamp(Mathf.DeltaAngle(yaw,previousYaw)/dt*.026f,-5,5):0;
            previousYaw=yaw;
            if(dt>0)tail=Mathf.SmoothDamp(tail,turn,ref tailVelocity,.105f,40,dt);
            // Seated hands grip the lapels from the start. Only the standing
            // wrap animation crosses both arms underneath the fabric.
            bool crossing=PuttingOn&&!controller.SofaWrap;
            float lift=crossing?Mathf.SmoothStep(0,1,Mathf.Clamp01((elapsedDay-.13f)/.68f)):
                controller.SofaWrap?Mathf.SmoothStep(0,1,Mathf.Clamp01(sofaWrapTime/.57f)):1;
            float relaxed=crossing?Mathf.Clamp01((elapsedDay-5.65f)/.83f):1;
            shawlSkin.SetBlendShapeWeight(0,100*relaxed);
            float width=Outfit==3||Outfit==6?1.055f:1;
            for(int i=0;i<2;i++){
                var wrist=Quaternion.Inverse(axis)*(wrists[i].position-top);
                float reach=Mathf.InverseLerp(-.49f,-.29f,wrist.y);
                float stride=Mathf.InverseLerp(.10f,.35f,wrist.z);
                float target=crossing?0:Mathf.Max(reach,stride*.75f)*(controller.SofaHug?1:1-.30f*controller.Sitting);
                opening[i]=Mathf.MoveTowards(opening[i],target,dt*8);
                shawlSkin.SetBlendShapeWeight(i+1,100*opening[i]);
            }
            var scale=new Vector3(width,(.10f+.9f*lift)*(1-.145f*controller.Sitting),width);
            pins[0].SetPositionAndRotation(top,axis);pins[0].localScale=scale;
            var delta=Quaternion.Inverse(axis)*span*.5f;
            delta.x=Mathf.Clamp(delta.x-.157f,-.016f,.016f);
            delta.z=Mathf.Clamp(delta.z,-.023f,.023f);
            for(int k=1;k<=2;k++){
                int sign=k==1?1:-1;
                // Follow each acromion without inheriting arm twist.
                var pos=top+axis*(delta*sign);
                pins[k].SetPositionAndRotation(pos,axis);pins[k].localScale=scale;
                var flare=Quaternion.Euler(-controller.Sitting*5,tail,sign*controller.Sitting*3);
                pins[k+2].SetPositionAndRotation(pos,axis*flare);pins[k+2].localScale=scale;
            }
        }
        void RemoveShawl(){
            wrapped=false;
            if(shawlSkin)shawlSkin.enabled=false;
            string line="暖和过来了。叠好放回去，下次再一起盖。";
            if(Observing){CloseChoices();if(PuttingOn)Schedule(DayTask.Roam);activityText.text=line;}
            else if(tool==9){RefreshCareButtons();careTalk.text=line;}
            else Show(line,true);
        }
    }
}
