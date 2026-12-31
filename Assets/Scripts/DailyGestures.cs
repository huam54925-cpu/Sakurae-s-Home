using UnityEngine;

namespace PinkCompanion {
    public partial class CharacterCompanionController {
        int joyEyes=-1,joyMouth,sadEyes,sadBrow,smallMouth;
        void DailyExpression(){
            if(joyEyes<0){
                var m=skin.sharedMesh;
                joyEyes=m.GetBlendShapeIndex("Fcl_EYE_Joy");
                joyMouth=m.GetBlendShapeIndex("Fcl_MTH_Joy");
                sadEyes=m.GetBlendShapeIndex("Fcl_EYE_Sorrow");
                sadBrow=m.GetBlendShapeIndex("Fcl_BRW_Sorrow");
                smallMouth=m.GetBlendShapeIndex("Fcl_MTH_Small");
            }
            float weight=Resting||Mood!=0?0:Gate(emoteTime,.24f,4.38f,.83f);
            float FaceAmount(int id,CompanionExpression e)=>Mathf.Max(accents[id],emotion==e?weight:0);
            // A cheerful reply is still readable, with less exaggerated eyes
            // while she feels unwell. Leave player-selected moods untouched.
            float energy=Mood==0?1-.74f*Mathf.Clamp01(1.5f*careTired+careFrown):1;
            float laugh=FaceAmount(6,CompanionExpression.Laugh)*energy;
            float w=FaceAmount(7,CompanionExpression.Wink)*energy;
            float sad=FaceAmount(8,CompanionExpression.Concern);
            float ask=FaceAmount(9,CompanionExpression.Curious);
            float blink=skin.GetBlendShapeWeight(indices[5])*.01f;
            float open=1-blink;
            void Blend(int id,float value){
                if(id>=0)skin.SetBlendShapeWeight(id,Mathf.Clamp(value,0,100));
            }
            Blend(joyEyes,laugh*open*82);
            Blend(joyMouth,laugh*(speak>0?48:74));
            Blend(sadEyes,sad*open*59);
            Blend(sadBrow,sad*79);
            Blend(smallMouth,ask*32+sad*18);
            if(activity==DayTask.Wish){
                float quiet=Gate(activityTime-.76f,.38f,5.84f,.57f);
                Blend(indices[5],Mathf.Max(blink,quiet)*100);
                Blend(smallMouth,quiet*15);
            }
            float nervous=NervousAmount;
            if(nervous>0){
                // Let blinks and the independent eye contact/blush response run
                // under a slightly raised, worried brow and pursed lips.
                Blend(sadBrow,72*nervous);
                Blend(sadEyes,27*nervous*open);
                Blend(smallMouth,54*nervous);
                Blend(indices[0],skin.GetBlendShapeWeight(indices[0])*(1-nervous));
                Blend(indices[1],19*nervous);
                Blend(indices[2],32*nervous);
                Blend(browSmile,0);
            }
            if(activity==DayTask.Shower){
                float t=activityTime;
                float hum=Gate(t-11.74f,.72f,3.65f,.66f);
                if(hum>0){
                    Blend(indices[8],hum*(23+12*Mathf.Sin(t*8)));
                    Blend(indices[10],hum*(10+8*Mathf.Cos(t*5.2f)));
                }
            }
            if(w>0){
                float pulse=Mood==7?Gate(clock%2.4f,.18f,.88f,.22f):Gate(emoteTime-.36f,.16f,.94f,.25f);
                Blend(wink,Mathf.Max(skin.GetBlendShapeWeight(wink),pulse*w*98*open));
                Blend(indices[0],59*w);
            }
            if(sad>0)Blend(indices[2],27*sad);
            if(ask>0){
                Blend(indices[1],58*ask);
                Blend(indices[10],Mathf.Max(skin.GetBlendShapeWeight(indices[10]),22*ask));
            }
            if(action==CompanionAction.Yawn&&!Moving){
                float y=Gate(gestureTime-.44f,.54f,2.03f,.76f);
                Blend(indices[5],Mathf.Max(blink*100,y*94));
                Blend(indices[6],Mathf.Max(skin.GetBlendShapeWeight(indices[6]),y*56));
            }
        }

        void DailyGesture(){
            float t=gestureTime;
            if(Moving||t>=3.32f||action<CompanionAction.Heart)return;
            float k=Gate(t,.52f,3.25f,.64f);
            void Tilt(float pitch,float turn,float roll){
                Bone("head").localRotation*=Quaternion.Euler(pitch*k,turn*k,roll*k);
            }
            if(action==CompanionAction.Heart){
                Tilt(3,-3,-8);
                for(int i=0;i<2;i++){
                    int sign=i==0?1:-1;
                    Reach(i==0,new Vector3(.113f*sign,1.205f+.012f*Mathf.Sin(4*t),.24f),
                        new Vector3(sign,-.65f,-.12f),new Vector3(-sign*.78f,.52f,.03f),Vector3.down,k);
                    PoseDigits(i,k,false,true);
                    for(int j=0;j<12;j++){
                        var joint=knuckles[i,j];
                        if(joint)joint.localRotation*=Quaternion.Euler(0,0,-sign*k*(j<3?21:30));
                    }
                    var thumb=gestureThumbs[i,0];
                    if(thumb)thumb.localRotation*=Quaternion.Euler(0,-sign*k*43,sign*k*12);
                }
            }else if(action==CompanionAction.Clap){
                float apart=.5f+.5f*Mathf.Cos(Mathf.Clamp(t-.52f,0,2)*3*Mathf.PI);
                Tilt(4*(1-apart),1,2);
                for(int i=0;i<2;i++){
                    int sign=i==0?1:-1;
                    Reach(i==0,new Vector3(sign*(.031f+.15f*apart),1.195f+.023f*(1-apart),.254f),
                        new Vector3(sign,-1,-.42f),new Vector3(-.048f*sign,.92f,.41f),Vector3.back,k);
                    PoseDigits(i,k,false,true);
                }
            }else if(action==CompanionAction.ShadeEyes){
                Tilt(-5,20*Mathf.Sin(t*2.04f),-5);
                Reach(true,new Vector3(.105f,1.505f,.148f),new Vector3(1,-.46f,.82f),
                    new Vector3(-1,.02f,.02f),Vector3.back,k);
                PoseDigits(0,k,false,true);
            }else if(action==CompanionAction.Yawn){
                Tilt(-7,4,6);
                Reach(true,new Vector3(.046f,1.342f,.142f),new Vector3(.75f,-1,.2f),
                    new Vector3(-.29f,.98f,-.25f),Vector3.right,k);
                PoseDigits(0,k,false,true);
            }else if(action==CompanionAction.SideBend){
                float arc=Gate(t-.43f,.71f,2.12f,.68f);
                Bone("spine").localRotation*=Quaternion.Euler(0,0,9*arc);
                Bone("chest").localRotation*=Quaternion.Euler(0,0,7*arc);
                Tilt(-3,3,7);
                Reach(true,new Vector3(.384f-.47f*arc,1.511f+.18f*arc,.073f),
                    new Vector3(1,.55f,-.21f),new Vector3(-.23f-arc,.9f,.05f),Vector3.left,k);
                // Keep the supporting hand on the outside of the shorts as the
                // shoulder drops. The hip stays fixed relative to the pelvis.
                if(yogaOutfit){
                    SolveArm(arms[1],new Vector3(-.168f-.007f*arc,1.054f-.019f*arc,.035f),
                        new Vector3(-1,.05f,-.46f),new Vector3(.055f,-1,.62f),Vector3.up,k);
                    Curl(1,.38f,0,k);
                }else{
                    Reach(false,new Vector3(-.158f,1.035f,.084f),new Vector3(-1,.05f,-.46f),
                        new Vector3(.52f,-1,.31f),Vector3.up,k);
                }
                PoseDigits(0,k,false,true);
            }
        }
    }
}
