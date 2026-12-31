using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    public partial class CompanionUI {
        RectTransform prompt;
        Text careHint,careTimer,careLink;
        int hintState=-1,lastCareSecond=-1;
        public bool CarePromptVisible=>prompt&&prompt.gameObject.activeInHierarchy;
        string CareRequest(){
            if(Comforted)return ComfortLine(0);
            if(Cold)return care.rest>0?"还想把觉睡完，陪我回卧室继续休养吧。":"上岸后有点冷。陪我开暖气、休养一天好吗？";
            if(Allergic)return "阿嚏！花粉弄得鼻尖痒痒的。递张手帕给我好吗？";
            if(Period)return "生理期到了，肚子有点不舒服。想喝杯温水。";
            if(Heat>=60)return "扇出来的风也是热的。可以帮我开卧室的空调吗？";
            return "陪我慢慢歇一会儿吧。";
        }
        string ComfortLine(int n)=>care.episode switch {
            CareEvent.Cold=>n%3==0?"手心又暖起来了，睡醒时还听见你的声音。":n%3==1?"鼻音淡了些。再披一小会儿毯子吧。":"今天没那么冷啦。想和你说说刚才的梦。",
            CareEvent.Period=>n%3==0?"喝到温水了，肚子舒服些啦。想安静靠一会儿。":n%3==1?"我把手捂在肚子上。就这样，慢慢呼吸。":"刚才那杯水，连指尖也一起暖到了。",
            CareEvent.Heat=>n%3==0?"凉风过来了。听，空调轻轻地响。":n%3==1?"刘海不再贴着额头啦。一起乘会儿凉吧。":"凉快些了，想把手里的小扇子收起来。",
            _=>n%3==0?"鼻子舒服多啦。我把手帕叠好放在口袋里。":n%3==1?"今天想隔着玻璃看花。你挑一朵给我看吧。":"这回总算能一口气把话说完了。"
        };
        void BuildCarePrompt(){
            prompt=RectOf(safe,"Care prompt",0,0,638,63,.5f,0);
            Click(Shape(prompt,"FFFAF1FA",31),OpenPrompt);
            Shape(RectOf(prompt,"Mark",-283,0,38,38),"CD6680",0,"flower");
            careHint=Label(prompt,"",-87,1,346,53,23,"6C384C",TextAnchor.MiddleLeft);
            careTimer=Label(prompt,"",136,0,87,50,21,"915767",TextAnchor.MiddleCenter);
            Shape(RectOf(prompt,"Link",245,0,137,49),"A83F69",25);
            careLink=Label(prompt,"去照顾",245,0,133,47,22,"FFFFFF",TextAnchor.MiddleCenter);
            prompt.gameObject.SetActive(false);
        }
        void OpenPrompt(){
            if(CareSeconds<=0||!CanTend)return;
            if(Observing){ShowChoices(3);activityText.text=CareRequest();}
            else{
                OpenHealth();
                if(tool==9)careTalk.text=CareRequest();
            }
            RefreshCarePrompt();
        }
        void RefreshCarePrompt(){
            if(!prompt)return;
            bool show=CareSeconds>0&&CanTend&&(tool==0||tool==2||Observing);
            if(prompt.gameObject.activeSelf!=show)prompt.gameObject.SetActive(show);
            if(!show)return;
            var panel=Observing?observation:tool==2?cameraTray:chat;
            // The chat shortcut row sits above the adjustable paper surface.
            float edge=panel.anchoredPosition.y+panel.rect.height*.5f;
            prompt.anchoredPosition=new Vector2(0,edge+(panel==chat?126:44));
            int second=Mathf.CeilToInt(CareSeconds);
            if(lastCareSecond!=second){
                lastCareSecond=second;careTimer.text=$"{second/60:00}:{second%60:00}";
            }
            int state=(int)care.episode+(Comforted?8:0)+(care.rest>0?16:0);
            if(hintState==state)return;
            hintState=state;
            careLink.text=Comforted?"陪陪她":"去照顾";
            careHint.text=care.episode switch{
                CareEvent.Cold=>Comforted?"感冒好些了，想再暖一会儿":care.rest>0?"感冒了，想继续休养":"感冒了，想开暖气睡一天",
                CareEvent.Heat=>Comforted?"凉快了，陪我吹会儿风吧":"好热呀，能开空调吗？",
                CareEvent.Pollen=>Comforted?"鼻子好多了，谢谢你的手帕":"花粉过敏，想要一张手帕",
                _=>Comforted?"喝过温水了，想歇一会儿":"生理期，想喝一杯温水"
            };
        }
    }
}
