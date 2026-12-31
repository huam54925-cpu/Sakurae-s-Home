using UnityEngine;

namespace PinkCompanion {
    public partial class CharacterCompanionController {
        // UpperBody has already applied the idle pose, including the usual finger curl.
        // Rebuild the thumbs from the bind pose too, so interrupted actions fade cleanly.
        readonly Transform[,] gestureThumbs=new Transform[2,3];
        bool thumbsBound;
        void BindGestureThumbs(){
            string[] parts={"ThumbMetacarpal","ThumbProximal","ThumbDistal"};
            for(int side=0;side<2;side++){
                for(int j=0;j<3;j++){
                    if(!bones.TryGetValue((side==0?"right":"left")+parts[j],out var joint))
                        bones.TryGetValue((side==0?"J_Bip_R_Thumb":"J_Bip_L_Thumb")+(j+1),out joint);
                    gestureThumbs[side,j]=joint;
                }
            }
            thumbsBound=true;
        }
        // VRoid's T-pose has the right fingertips along +X and thumb toward +Z.
        // Bend along local Z and splay only the base of each finger along local Y.
        void PoseDigits(int side,float amount,bool peace,bool open){
            float sign=side==0?1:-1;
            for(int i=0;i<12;i++){
                Transform joint=knuckles[side,i];
                if(!joint)continue;
                int finger=i/3,segment=i%3;
                bool extended=open||(peace&&finger<2);
                float bend=extended ? (open?4f+finger:2f) : (segment==0?66f:segment==1?77f:42f);
                float spread=0;
                if(segment==0){
                    if(open)spread=(1.5f-finger)*5;
                    else if(peace&&extended)spread=finger==0?15f:-12f;
                }
                var pose=rest[joint]*Quaternion.Euler(0,-sign*spread,-sign*bend);
                joint.localRotation=Quaternion.Slerp(joint.localRotation,pose,amount);
            }
            // The thumb's local Y brings it across the palm before it folds.
            for(int j=0;j<3;j++){
                var joint=gestureThumbs[side,j];
                if(!joint)continue;
                float across=peace?(j==0?30f:j==1?38f:17f):(j==0?44f:j==1?13f:17f);
                float fold=peace?(j==0?14f:j==1?52f:17f):(j==0?1f:j==1?53f:39f);
                if(open){across=0;fold=-4;}
                joint.localRotation=rest[joint]*Quaternion.Euler(0,-sign*across*amount,-sign*fold*amount);
            }
        }
        void AdditionalGestures(){
            if(!thumbsBound)BindGestureThumbs();
            for(int i=0;i<2;i++)for(int j=0;j<3;j++){
                var joint=gestureThumbs[i,j];
                if(joint)joint.localRotation=rest[joint];
            }
            float t=gestureTime;
            if(t>=3f||Moving)return;
            if(action==CompanionAction.Peace){
                float lift=Gate(t,.56f,2.88f,.65f);
                float bob=Mathf.Sin((t-.52f)*5.4f);
                Rotate("rightShoulder",0,0,3.4f*lift);
                Bone("head").localRotation*=Quaternion.Euler(1.4f*lift,-4f*lift,-8f*lift);
                Reach(true,new Vector3(.166f+.008f*bob,1.383f+.009f*bob,.151f),
                    new Vector3(.83f,-1,.19f),new Vector3(-.21f+.09f*bob,1,-.04f),Vector3.left,lift);
                PoseDigits(0,Gate(t,.44f,2.69f,.40f),true,false);
            }else if(action==CompanionAction.Stretch){
                float reach=Gate(t,.58f,3f,.63f);
                float rise=Gate(t-.26f,.69f,2.43f,.62f);
                float sway=Mathf.Sin((t-.98f)*3.6f)*rise;
                Bone("chest").localRotation*=Quaternion.Euler(-4*rise,0,2.8f*sway);
                Bone("head").localRotation*=Quaternion.Euler(-8*rise,0,-3.6f*sway);
                for(int side=0;side<2;side++){
                    int sign=side==0?1:-1;
                    Rotate(side==0?"rightShoulder":"leftShoulder",0,0,sign*11f*rise);
                    var wrist=new Vector3(sign*(.351f-.072f*rise)-.036f*sway,
                        1.366f+.303f*rise+sign*.014f*sway,.159f-.112f*rise);
                    var fingers=Vector3.Lerp(new Vector3(-sign*.08f,.68f,.76f),
                        new Vector3(-sign*.30f,1,.065f),rise);
                    Reach(side==0,wrist,new Vector3(sign,-.32f,-.43f),
                        fingers,new Vector3(-sign,0,-.33f),reach);
                    PoseDigits(side,reach,false,true);
                }
            }else if(action==CompanionAction.Cheer){
                float up=Gate(t,.46f,2.87f,.53f);
                float nod=Gate(t-.41f,.23f,1.92f,.33f)*Mathf.Sin((t-.46f)*8.3f);
                Bone("head").localRotation*=Quaternion.Euler(4*nod,0,2.5f*up);
                for(int side=0;side<2;side++){
                    int sign=side==0?1:-1;
                    float age=t-.10f*side;
                    float pump=Gate(age-.45f,.21f,.57f,.26f)+Gate(age-1.25f,.25f,.74f,.34f);
                    Rotate(side==0?"rightShoulder":"leftShoulder",0,0,sign*4*pump);
                    var wrist=new Vector3(sign*(.168f+.022f*pump),1.194f+.132f*pump,.179f+.018f*pump);
                    var fingers=new Vector3(-sign*.28f,.66f+.32f*pump,.71f-.37f*pump);
                    Reach(side==0,wrist,new Vector3(sign*.72f,-1,-.07f),
                        fingers,new Vector3(sign*.58f,0,-.84f),up);
                    PoseDigits(side,Gate(t,.35f,2.69f,.43f),false,false);
                }
            }
        }
    }
}
