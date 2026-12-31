using UnityEngine;
namespace PinkCompanion {
    public partial class CharacterCompanionController {
        public int Mood{get;private set;}
        readonly float[] accents=new float[10];
        public void SetMood(int id){Mood=Mathf.Clamp(id,0,9);}
        void MoodFace(float dt){
            float full=0;
            for(int i=1;i<accents.Length;i++){
                accents[i]=Mathf.Lerp(accents[i],i==Mood?1:0,1-Mathf.Exp(-11*dt));
                if(accents[i]<.001f)accents[i]=0;
                full+=accents[i];
            }
            if(full==0)return;
            float happy=accents[1],shy=accents[2],wow=accents[3],sleep=accents[4],cross=accents[5];
            float calm=Mathf.Max(0,1-full);
            void Set(int slot,float weight){
                skin.SetBlendShapeWeight(slot,Mathf.Clamp(calm*skin.GetBlendShapeWeight(slot)+weight,0,100));
            }
            Set(indices[0],89*happy+48*shy+13*sleep);
            Set(browSmile,54*happy+74*shy);
            Set(softEyes,68*happy+39*shy);
            Set(indices[1],wow*12);Set(indices[2],cross*12);
            Set(indices[3],wow*82);Set(indices[4],cross*80);
            Set(indices[5],Mathf.Max(100*sleep,values[5]*(1-sleep))+8*shy);
            if(!IsSpeaking||(!CarePoseActive&&seatTalk<=0)){
                for(int j=6;j<11;j++)Set(indices[j],j==10?wow*34:j==8?sleep*(9+8*Mathf.Sin(clock*2)):0);
            }
        }
    }
}
