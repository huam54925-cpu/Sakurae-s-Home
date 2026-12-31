using UnityEngine;

namespace PinkCompanion {
    public partial class CompanionUI {
        // Idle exchanges borrow the caption only. The current question and
        // button handlers remain intact, and a tap always wins immediately.
        static readonly string[,] asides={
            {"澄音，你听，窗台上的薄荷在拍手。","是风。我给它记一票，节拍很稳。"},
            {"那片叶子在玻璃上留了个小手印。","别擦，我想给它补一枚绿色的邮戳。"},
            {"我把闹钟挪远了，明早一定起得来！","嗯。今天早上你连枕头一起搬过去了。"},
            {"窗帘缝里漏进来一条月光。","刚好给小熊铺条回家的路。"},
            {"沙发缝里长出一颗瓜子，还能种吗？","先听听。它旁边好像还有半袋同伴。"},
            {"今天的沙发坐下去会响两声。","第一声是沙发，第二声是我藏的玩具鸭！"},
            {"我想给每个香草罐贴一片自己的叶子。","给盐罐贴什么？一小片海吗？"},
            {"水开之前，壶里有很小的雷声。","那我来下场薄荷雨。茶杯准备好了吗？"}
        };
        readonly int[] exchanges=new int[4];
        float nextAside=24,asideTime;
        int phrase=-1;
        public bool Exchanging=>phrase>=0;
        void StopAside(){
            if(!Exchanging)return;
            phrase=-1;
            caption.text=FitLine(Reply);
            speakerLabel.text=data.characterName;
            if(Speaker==0){
                blue.FaceResident(-24);green.FaceResident(24);
            }
        }
        void SayAside(int line){
            int owner=(phrase+line)%2==0?1:0;
            var a=Life.Get(owner);var b=Life.Get(1-owner);
            var delta=b.transform.position-a.transform.position;
            var angle=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
            a.React(owner==0?CompanionAction.Nod:CompanionAction.TiltHead,CompanionExpression.Smile,2.75f);
            a.FaceResident(angle);b.FaceResident(angle+180);
            speakerLabel.text=HouseLines.Name(owner+1);
            caption.text=FitLine(asides[phrase,line]);
        }
        bool InView(CharacterCompanionController c){
            var uv=controller.mainCamera.WorldToViewportPoint(c.Bone("head").position);
            return !c.Moving&&!c.Resting&&uv.z>0&&uv.x>.02f&&uv.x<.98f&&uv.y>.35f&&uv.y<.92f;
        }
        void AdvanceAsides(float dt){
            if(Life==null)return;
            if(tool!=0||Speaker!=0||history.Count>0||branch.Count>0||Studio.Free||
               busy||IsStoryPage||controller.CloseUp||controller.Moving||controller.IsSpeaking){
                StopAside();nextAside=24;return;
            }
            if(Exchanging){
                float before=asideTime;
                asideTime+=dt;
                if(asideTime>=7.3f){StopAside();return;}
                if(before<3.45f&&asideTime>=3.45f)SayAside(1);
                return;
            }
            nextAside-=dt;
            if(nextAside>0)return;
            if(!Life.Visible(0)||!Life.Visible(1)||!InView(blue)||!InView(green)){
                nextAside=.55f;return;
            }
            int id=Studio.RoomId;
            phrase=id*2+exchanges[id]++%2;
            nextAside=Random.Range(45f,68f);asideTime=0;
            SayAside(0);
        }
    }
}
