using UnityEngine;

namespace PinkCompanion {
    public partial class CharacterCompanionController {
        MaterialPropertyBlock blush;
        static readonly int ShyLeft=Shader.PropertyToID("_ShyLeft"),ShyRight=Shader.PropertyToID("_ShyRight"),ShyUp=Shader.PropertyToID("_ShyUp");
        public float BlushAmount {get;private set;}
        float ShyWeight=>Mathf.Max(Mathf.Max(accents[2],autoShy),emotion==CompanionExpression.Shy&&Mood==0&&!Moving&&!Resting?
            Gate(emoteTime,.36f,4.62f,.88f):0);
        void BashfulGesture(){
            float k=ShyWeight*(1-Lying)*(1-.8f*CarePoseWeight);
            if(k<.001f||Moving)return;
            float glance=Mood==2||autoShy>.1f?.73f+.26f*Mathf.Sin(clock*1.49f):Gate(emoteTime-.32f,.27f,2.35f,.69f);
            var head=Bone("head");
            head.localRotation*=Quaternion.Euler((6.5f+3.7f*glance)*k,8.2f*k*glance,-4.6f*k);
            var eyes=Quaternion.Euler(k*3f,k*6.2f*glance,0);
            Bone("leftEye").localRotation*=eyes;
            Bone("rightEye").localRotation*=eyes;
        }
        void ShyFace(float dt){
            var w=ShyWeight*(1-Lying);
            if(w>0&&(emotion==CompanionExpression.Shy||autoShy>0)&&Mood==0){
                void EaseShape(int slot,float target){
                    skin.SetBlendShapeWeight(slot,Mathf.Lerp(skin.GetBlendShapeWeight(slot),target,w));
                }
                EaseShape(indices[0],47);EaseShape(browSmile,63);
                EaseShape(softEyes,Mathf.Clamp01(1-values[5]*.01f)*37);
            }
            w=Mathf.Max(w,HealthBlush*(1-Lying));
            if(w<=0&&BlushAmount<=0)return;
            BlushAmount=Mathf.Lerp(BlushAmount,w,1-Mathf.Exp(-dt*(w>BlushAmount?6.1f:3.2f)));
            if(BlushAmount<.001f)BlushAmount=0;
            if(blush==null)blush=new MaterialPropertyBlock();
            var head=Bone("head");
            var turn=head.rotation*Quaternion.Inverse(bindWorld[head]);
            var centre=head.position+turn*new Vector3(0,.011f,.056f);
            var dx=turn*Vector3.right*.052f;
            Vector3 leftAt=centre-dx;
            skin.GetPropertyBlock(blush);
            blush.SetVector(ShyLeft,new Vector4(leftAt.x,leftAt.y,leftAt.z,.79f*BlushAmount));
            blush.SetVector(ShyRight,centre+dx);
            blush.SetVector(ShyUp,turn*Vector3.up);
            skin.SetPropertyBlock(blush);
        }
    }
}