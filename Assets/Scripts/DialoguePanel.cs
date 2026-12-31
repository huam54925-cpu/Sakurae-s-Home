using UnityEngine;
using UnityEngine.UI;
using System.Text;

namespace PinkCompanion {
    public partial class CompanionUI {
        RectTransform paper,shadow;
        static readonly string[] petLines={
            "嗯？我在听呢。","这里，这里！","刚才我正想问，你要不要来杯{饮料}？","你抓到我走神啦。我在想晚饭吃什么。",
            "怎么啦？我把手里的事放下了。","我猜你是来讨一个笑脸的。","陪我一起伸个懒腰吧。","好啦好啦，给你一个特大号的加油！"
        };
        static readonly CompanionAction[] petActions={
            CompanionAction.TiltHead,CompanionAction.Wave,CompanionAction.Bow,CompanionAction.Think,
            CompanionAction.Nod,CompanionAction.Peace,CompanionAction.Stretch,CompanionAction.Cheer
        };
        string PageIntro(){
            if(Studio.Lake&&page>=16)return lakeIntros[page-16];
            switch(page){
                case 0:return Studio.Level?"想看电视，还是陪我玩一局手机游戏？":Studio.Kitchen?"吐司烤好啦。趁热尝一口吧。":Studio.Lake?"风吹过来了。你先听见了什么？":Studio.Bath?"洗手台收拾好了，要挑一块香皂吗？":Studio.Bedroom?BedroomHello():data.greetingText;
                case 1:return "今天过得怎么样？我想听听你那边的事。";
                case 2:return "刚好碰见你，咱们一起玩一会儿吧。";
                case 3:return "让我猜猜，你又想逗我笑了？";
                case 4:return "桌上有杯子，天上有云，我还藏了道谜题。";
                case 5:return "开心的事、烦心的事，都可以跟我说。";
                case 6:return "七套衣服都挂好啦！点第一项换下一套，也可以让我跟着季节选。";
                case 7:return "从一句早安，到一声晚安。你想先说哪句？";
                case 8:return Studio.Level?"遥控器在茶几上。今天想看点什么？":Studio.Kitchen?"碗里的汤还热着，信纸也铺好了。":Studio.Lake?"栈桥那头，有几样东西想给你看。":Studio.Bath?"听，水滴落在瓷砖上，像在打节拍。":Studio.Bedroom?"枕头下面好像藏着什么。":"来窗边看看，今天多了个小客人。";
                case 9:return "小厨房开张啦。今天想吃什么？";
                case 10:return "轮到我出题了，你准备好了吗？";
                case 11:return "车票在这儿。咱们想象一趟小旅行吧。";
                case 12:return "小纸条和笔都在。给明天留点期待吧。";
                case 13:return VolumeIntro();
                case 15:return "今天有件小小的好事，想找你一起分享。";
                case 16:return "水温刚好。你喜欢花香，还是清清凉凉的味道？";
                case 17:return "给我一点建议吧，镜子里的我已经犹豫好久了。";
                case 18:return "洗衣篮里藏着几样小东西，要一起找找吗？";
                case 19:return "靠近一点点听。嗯，就是些不太好意思说出口的小事。";
                default:return "这次让我来做动作。你来选！";
            }
        }
        string LineFor(DialogueOption entry){
            times.TryGetValue(entry,out int n);
            times[entry]=n+1;
            string line;
            if(Studio.Bedroom&&entry.bedroomReplies!=null&&entry.bedroomReplies.Length!=0){
                line=entry.bedroomReplies[n%entry.bedroomReplies.Length];
            }else{
                int slot=n%((entry.alternatives?.Length??0)+1);
                line=slot==0?entry.replyText:entry.alternatives[slot-1];
            }
            if(entry.opens=="bear"&&bearName!="")line="{熊}又来值夜班啦。今天要换个名字吗？";
            return Personalize(line);
        }
        void BuildChat(){
            chat=Tray("Conversation",328);
            SwipePages(chat,delta=>{
                if(tool!=0||controller.Moving||ActivityOverlay)return;
                if(delta<0)PreviousPage();
                else if(PendingChoices==0)NextPage();
                else RevealLine();
            });
            paper=(RectTransform)chat.Find("Paper");
            shadow=(RectTransform)chat.Find("Shadow");
            // The two rows of actions stay anchored to the thumb. Only the top edge moves.
            Shape(RectOf(chat,"Blossom",-286,-44,38,38,.5f,1),"EB8396",0,"flower");
            var name=speakerLabel=Label(chat,data.characterName,-226,-44,75,49,28,"9C3958");
            name.rectTransform.anchorMin=name.rectTransform.anchorMax=new Vector2(.5f,1);
            previousIcon=IconButton(chat,"上一组",42,-44,50,"prev",PreviousPage);
            section=Pill(chat,"话题",166,-44,174,50,()=>Panel(4),SakuraSoft,"973956",22,"menu",true);
            section.resizeTextForBestFit=true;section.resizeTextMinSize=17;section.resizeTextMaxSize=22;
            IconButton(chat,"换一组",288,-44,50,"next",NextPage).color=C("FFF9FB66");
            strollButton=Pill(chat,"点地走",246,46,152,58,ToggleWalkMode,PillGlass,"AD4167",25,"pin",true);
            bookButton=Pill(chat,"换一辑",-246,46,152,58,NextVolume,PillGlass,InkMuted,21,null,true);
            Pill(chat,"言叶",-82,46,152,58,()=>OpenWords(),SakuraAccent,"FFFFFF",24,"flower",true);
            caption=Label(chat,"",0,226,600,62,26,InkMain,TextAnchor.UpperLeft);
            caption.name="Reply";caption.font=ReadingFont;name.font=ReadingFont;
            caption.rectTransform.anchorMin=caption.rectTransform.anchorMax=new Vector2(.5f,0);
            caption.supportRichText=false;caption.horizontalOverflow=HorizontalWrapMode.Overflow;
            caption.raycastTarget=true;
            caption.gameObject.AddComponent<VerseHold>().collect=CollectCaption;
            var read=caption.gameObject.AddComponent<Button>();
            read.targetGraphic=caption;read.transition=Selectable.Transition.None;
            read.navigation=new Navigation{mode=Navigation.Mode.None};read.onClick.AddListener(RevealLine);
            for(int i=0;i<4;i++){
                int k=i;
                var button=RectOf(chat,"Choice "+(i+1),i%2==0?-156:156,i<2?142:60,298,70,.5f,0);
                answers[i]=Click(Shape(button,fills[i],28,"box",1.5f),()=>Choose(k));
                icons[i]=Shape(RectOf(button,"Illustration",-102,0,45,45),inks[i],0,"wave");
                labels[i]=Label(button,"",24,0,218,62,26,texts[i],TextAnchor.MiddleCenter);
                labels[i].resizeTextForBestFit=true;labels[i].resizeTextMinSize=23;labels[i].resizeTextMaxSize=26;
                labels[i].verticalOverflow=VerticalWrapMode.Truncate;
            }
        }

        // Break once before typing. Keep paired punctuation together, avoid dangling
        // closing marks, and prefer a spoken pause over a mid-word break.
        const string Trailing="，。！？；、：）」』》】”’…";
        const string Opening="（「『《【“‘";
        public static string WrapReply(string text){
            const int limit=22;
            if(text.Length<=limit)return text;
            var sb=new StringBuilder(text.Length+4);
            int start=0;
            while(text.Length-start>limit){
                int count=text.Length-start;
                int rows=(count+limit-1)/limit;
                int min=Mathf.Max(9,count-limit*(rows-1));
                int end=start+limit,best=-10000;
                for(int size=limit;size>=8;size--){
                    int at=start+size;
                    char before=text[at-1],after=text[at];
                    if(Trailing.IndexOf(after)>=0||Opening.IndexOf(before)>=0)continue;
                    int score=-Mathf.Abs(rows*size-count);
                    if(size<min)score-=60;
                    if(Trailing.IndexOf(before)>=0)score+=20;
                    if(Opening.IndexOf(after)>=0)score+=10;
                    if(size>1&&text[at-2]=='…'&&before!='…')score-=10;
                    if(score>best){end=at;best=score;}
                }
                sb.Append(text,start,end-start).Append('\n');start=end;
            }
            return sb.Append(text,start,text.Length-start).ToString();
        }
        string FitLine(string text){
            string wrapped=WrapReply(text);
            int lines=1;
            foreach(char ch in wrapped)if(ch=='\n')lines++;
            float height=328+(lines-1)*44;
            var size=new Vector2(668,height);
            chat.sizeDelta=paper.sizeDelta=shadow.sizeDelta=size;
            chat.anchoredPosition=new Vector2(0,28+height*.5f);
            var box=caption.rectTransform;
            float room=height-258;
            box.sizeDelta=new Vector2(600,room);
            caption.text=wrapped;
            // Align the first character with its final baseline, even mid-animation.
            float margin=Mathf.Max(0,(room-caption.preferredHeight)*.5f);
            box.anchoredPosition=new Vector2(0,Mathf.Round(181+room*.5f-margin));
            return wrapped;
        }
        public void RevealLine(){
            if(!busy)return;
            caption.text=reply;busy=false;
        }
    }
}
