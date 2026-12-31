using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    public partial class CompanionUI {
        RectTransform wordOverlay,wordPaper;
        Text wordTitle,wordInfo,wordBody,wordStatus,wordCount,wordMode;
        VerseReveal verseReveal;
        Text collectedHint;
        float collectedUntil;
        bool resumeDrift;
        RawImage wordPrint;
        Text[] wordTabs=new Text[4],wordOptions=new Text[3];
        Action[] wordActions=new Action[3];
        List<WordScene> deck=new List<WordScene>();
        List<string> filters=new List<string>();
        int wordPage,wordTab,wordRevision,wordPart;
        string wordFilter,packFilter,deleteId;
        WordScene wordScene;
        Leaf displayed;
        bool travelLog;
        float wordSeconds;
        string wordFull;
        int wordCursor;
        const string RoseInk="913952";
        public bool WordOpen=>wordOverlay&&wordOverlay.gameObject.activeSelf;
        public string OpenWordKey=>wordScene?.Key;
        public int Keepsakes=>Notebook.favorites.Count;
        public string CurrentVerse=>displayed?.body;
        void BuildWords(){
            wordOverlay=RectOf(canvas.transform,"Words",0,0,0,0);
            var screen=wordOverlay;
            Shape(TripFill(screen,"Veil"),"33192637").raycastTarget=true;
            wordPaper=RectOf(screen,"Paper",0,338,668,620,.5f,0);
            var p=wordPaper;
            Shape(p,"FFFBF7FE",40).raycastTarget=true;
            Shape(RectOf(p,"Seal",-286,255,50,50),"FBDCE3",25);
            Shape(RectOf(p,"Bloom",-286,255,40,40),"BB456A",0,"flower");
            string[] tabs={"言叶","拾遗册","回忆","对话包"};
            for(int i=0;i<4;i++){
                int n=i;
                wordTabs[i]=Pill(p,tabs[i],-194+i*111,255,104,55,()=>BookTab(n),size:22);
            }
            Pill(p,"收起",254,255,111,55,CloseWords,"F4DFDF",RoseInk,22);
            wordTitle=Label(p,"",-104,182,396,67,33,"6D3147");
            wordMode=Pill(p,"分类",207,182,197,54,NextFilter,"F9E4EB",RoseInk,22,"menu");
            wordInfo=Label(p,"",0,126,584,42,21,"99596B",TextAnchor.MiddleCenter);
            wordBody=Label(p,"",0,25,578,157,29,"452939",TextAnchor.MiddleCenter);
            wordBody.lineSpacing=1.13f;
            wordBody.raycastTarget=true;
            var read=wordBody.gameObject.AddComponent<Button>();read.targetGraphic=wordBody;read.transition=Selectable.Transition.None;
            read.onClick.AddListener(RevealWord);
            verseReveal=wordBody.gameObject.AddComponent<VerseReveal>();
            wordBody.gameObject.AddComponent<VerseHold>().collect=()=>{
                if(wordTab!=0||wordScene==null)return;
                RevealWord();SaveLeaf();
            };
            wordPrint=RectOf(p,"Trip image",-194,26,201,121).gameObject.AddComponent<RawImage>();
            wordPrint.raycastTarget=false;
            Shape(RectOf(p,"Rule",0,-67,592,2),"F2D6D6");
            wordStatus=Label(p,"",0,-100,584,49,21,"98566B",TextAnchor.MiddleCenter);
            for(int i=0;i<3;i++){
                int n=i;
                wordOptions[i]=Pill(p,"选项"+(i+1),(i-1)*205,-161,195,67,()=>{RevealWord();wordActions[n]?.Invoke();},"FBE5E9","7C354B",23);
                FitWord(wordOptions[i],17,23);
            }
            Pill(p,"上一篇",-221,-247,161,59,()=>TurnWord(-1),"F8EDE9","844257",22,"prev");
            wordCount=Label(p,"",0,-247,229,59,23,"964866",TextAnchor.MiddleCenter);
            Pill(p,"下一篇",221,-247,161,59,()=>TurnWord(1),"F8EDE9","844257",22,"next");
            FitWord(wordTitle,20,33);FitWord(wordInfo,16,21);FitWord(wordBody,20,29);
            FitWord(wordStatus,16,21);FitWord(wordMode,17,22);FitWord(wordCount,17,23);
            SwipePages(p,TurnWord);
        }
        static void FitWord(Text t,int min,int max){
            t.supportRichText=false;t.resizeTextForBestFit=true;
            t.resizeTextMinSize=min;t.resizeTextMaxSize=max;t.verticalOverflow=VerticalWrapMode.Truncate;
        }
        void FrameWords(){
            wordOverlay.anchorMin=safe.anchorMin;wordOverlay.anchorMax=safe.anchorMax;
            wordOverlay.anchoredPosition=safe.anchoredPosition;
        }
        public void OpenWords(string filter="此刻"){
            if(WordOpen||QuietTime||TripAlbumOpen||(!PhoneOpen&&!DiaryOpen&&controller.Moving))return;
            if(PomMode)controller.pom.Cancel();
            if(!wordOverlay)BuildWords();
            resumeDrift=InTripStage&&photoDrift&&photoDrift.gameObject.activeSelf;
            if(resumeDrift)photoDrift.gameObject.SetActive(false);
            HideInterface(true);FrameWords();
            wordOverlay.SetAsLastSibling();wordOverlay.gameObject.SetActive(true);
            wordRevision=WordPacks.Revision;
            wordFilter=filter=="拾遗"?"此刻":filter;packFilter=null;travelLog=false;
            BookTab(filter=="拾遗"?1:0);
        }
        public void CloseWords(){
            if(!WordOpen)return;
            controller.StopSeatTalk();RevealWord();wordOverlay.gameObject.SetActive(false);
            if(resumeDrift&&InTripStage&&photoDrift)photoDrift.gameObject.SetActive(true);
            resumeDrift=false;
            HideInterface(false);
            wordScene=null;deck.Clear();displayed=null;
            wordPrint.texture=null;
            Array.Clear(wordActions,0,wordActions.Length);
            CommitLeaves();RefreshCarePrompt();
        }
        void WordTick(float dt){
            FrameWords();
            if(wordRevision!=WordPacks.Revision){
                wordRevision=WordPacks.Revision;
                if(wordTab!=3)BookTab(wordTab);
                else RenderWord();
            }
            if(wordFull==null||wordCursor>=wordFull.Length)return;
            wordSeconds+=dt;
            int old=wordCursor;
            while(wordCursor<wordFull.Length&&wordSeconds>=0){
                char c=wordFull[wordCursor++];
                if(char.IsHighSurrogate(c)&&wordCursor<wordFull.Length)wordCursor++;
                wordSeconds-=c=='\n'?.42f:"。？！，…".Contains(c)?.17f:
                    wordScene?.category=="健康"?.026f:wordScene?.category is "诗笺" or "共写"?.081f:.05f;
            }
            if(wordCursor!=old)verseReveal.Set(wordFull,wordCursor);
        }
        void RevealWord(){
            if(wordFull==null)return;
            wordCursor=wordFull.Length;verseReveal.Set(wordFull,wordCursor);
        }
        void DisplayLeaf(Leaf leaf,bool animate=false,bool withPicture=false){
            displayed=leaf;
            wordTitle.text=leaf.title;wordInfo.text=leaf.stamp;
            bool picture=withPicture&&leaf.route>=0&&leaf.route<tripKeys.Length;
            wordPrint.gameObject.SetActive(picture);
            wordPrint.texture=picture?Resources.Load<Texture2D>("Travel/"+tripKeys[leaf.route]+"_thumb"):null;
            wordBody.rectTransform.sizeDelta=new Vector2(picture?366:578,157);
            wordBody.rectTransform.anchoredPosition=new Vector2(picture?115:0,25);
            wordFull=leaf.body;wordCursor=0;wordSeconds=0;
            wordBody.text=wordFull;
            if(!animate)RevealWord();
            else WordTick(0);
        }
        void Option(int i,string label,Action action,bool selected=false){
            var item=wordOptions[i];item.text=label;
            wordActions[i]=action;
            item.transform.parent.GetComponent<Button>().interactable=action!=null;
            MarkTab(item,selected);
        }
        void BookTab(int tab){
            wordTab=tab;wordPage=0;deleteId=null;
            for(int i=0;i<4;i++)MarkTab(wordTabs[i],tab==i);
            if(tab==0)FillDeck();
            RenderWord();
        }
        void FillDeck(){
            deck.Clear();filters.Clear();
            filters.AddRange(new[]{"此刻","全篇","共写","诗笺","日常","心情","旅行","健康","毛球"});
            var known=new HashSet<string>(filters);
            var continuations=new HashSet<string>();
            if(wordFilter=="此刻"&&packFilter==null){
                foreach(var page in WordPacks.Active)
                    foreach(var choice in page.choices)
                        if(!string.IsNullOrEmpty(choice.NextKey)&&choice.NextKey!=Notebook.nextPage)continuations.Add(choice.NextKey);
            }
            foreach(var s in WordPacks.Active){
                if(known.Add(s.category))filters.Add(s.category);
                if(continuations.Contains(s.Key))continue;
                if(packFilter!=null?s.PackId==packFilter:wordFilter=="此刻"?FitsHere(s):wordFilter=="全篇"||s.category==wordFilter)deck.Add(s);
            }
            if(packFilter==null&&wordFilter=="共写"){
                for(int i=0;i<4;i++)deck.Add(ComposePoem((SeasonIndex+i)%4));
            }
            if(packFilter==null&&wordFilter=="此刻"){
                if(!Traveling&&CareSeconds>0&&!deck.Exists(s=>s.category=="健康"))deck.Add(CurrentCareScene());
                // Prefer the active care request and unseen lines without randomising game simulation.
                int best=-1,high=int.MinValue;
                var recent=Notebook.recent;
                var previous=recent.Count==0?null:WordPacks.Find(recent[0]);
                for(int i=0;i<deck.Count;i++){
                    int seen=recent.IndexOf(deck[i].Key);
                    int score=(deck[i].category=="健康"?1000:deck[i].Key==Notebook.nextPage?700:0)+(seen<0?160:seen)-Similarity(deck[i],previous);
                    if(seen<0){
                        var item=deck[i];
                        if(item.category=="电脑与电视"||item.category=="夜间清醒生活"||
                           item.place=="沙发"&&SittingTogether||item.place=="书桌"&&SeatAtDesk)score+=60;
                        if(item.category=="连续剧情")score+=20;
                    }
                    if(seen==0)score-=100;
                    if(score>high){high=score;best=i;}
                }
                if(best>0){var first=deck[best];deck.RemoveAt(best);deck.Insert(0,first);}
                if(deck.Count==0)deck.Add(ComposePoem(SeasonIndex));
                var story=SeatStory();
                if(story!=null)deck.Insert(0,story);
            }
        }
        void NextFilter(){
            if(wordTab==0){
                wordFilter=packFilter!=null?"此刻":filters[Cycle(filters.IndexOf(wordFilter),1,filters.Count)];
                packFilter=null;BookTab(0);
            }else if(wordTab==1){wordFilter="共写";packFilter=null;BookTab(0);}
            else if(wordTab==2){travelLog=!travelLog;BookTab(2);}
            else ImportWords();
        }
        List<Leaf> SavedList=>wordTab==1?Notebook.favorites:travelLog?Notebook.trips:Notebook.history;
        int LeafCount=>wordTab==0?deck.Count:wordTab==3?WordPacks.Packs.Count:SavedList.Count;
        public void TurnWord(int d){
            if(wordTab==0&&wordFilter=="此刻"&&packFilter==null&&deck.Count==1&&WordPacks.Active.Count>0){
                string first=deck[0].Key;wordFilter="全篇";FillDeck();
                wordPage=Mathf.Max(-1,deck.FindIndex(s=>s.Key==first));
            }
            wordPage=Cycle(wordPage,d,Mathf.Max(1,LeafCount));deleteId=null;RenderWord();
        }
        void RenderWord()=>RenderWord(false);
        void RenderWord(bool resume){
            wordPage=Mathf.Clamp(wordPage,0,Mathf.Max(0,LeafCount-1));
            wordCount.text=LeafCount==0?"暂无篇目":$"{wordPage+1}   /   {LeafCount}";
            wordStatus.text="";wordScene=null;wordPart=0;
            wordMode.text=wordTab==0?(packFilter!=null?"返回此刻":wordFilter+" · 切换"):wordTab==1?"共写一首":wordTab==2?(travelLog?"看对话":"看旅行"):"导入文件";
            if(wordTab==3){ShowPack();return;}
            if(LeafCount==0){
                string note=wordTab==0?"这组还没有启用的篇目。":wordTab==1?"喜欢的一句话，或一起写的诗，\n都可以收在这里。":travelLog?"下一次旅行，把沿途的事写在这里。":"选一句话接下去，\n我们就有了第一段回忆。";
                DisplayLeaf(new Leaf{title=wordTab==1?"拾遗册":wordTab==2?"小小回忆":"言叶",body=note,stamp="小粉的手账"});
                Option(0,"翻开全篇",()=>{wordFilter="全篇";packFilter=null;BookTab(0);});
                Option(1,"共写一首",()=>{wordFilter="共写";packFilter=null;BookTab(0);});
                Option(2,"对话包",()=>BookTab(3));return;
            }
            if(wordTab==0){if(resume)wordScene=deck[wordPage];else ReadOpening(deck[wordPage]);return;}
            var saved=SavedList[wordPage];
            DisplayLeaf(saved,false,true);
            wordStatus.text=!string.IsNullOrEmpty(saved.choice)?"那时你说  「"+saved.choice+"」":travelLog?"小粉的旅行手账":"留在这一页";
            if(wordTab==1){
                Option(0,"导出诗笺",()=>wordStatus.text=PrintPoem(saved.title,saved.body,saved.stamp,saved.route),true);
                Option(1,"移出收藏",()=>ConfirmErase(saved));
            }else{
                Option(0,"收入拾遗册",SaveLeaf,true);
                Option(1,"导出诗笺",()=>wordStatus.text=PrintPoem(saved.title,saved.body,saved.stamp,saved.route));
            }
            var found=WordPacks.Find(saved.key);
            if(found!=null){
                int index=Array.FindIndex(found.choices,x=>x.label==saved.choice&&x.Text==saved.body);
                Option(2,index>=0?"接着聊":"再聊一次",()=>ReadFromMemory(found,index));
            }
            else Option(2,"看言叶",()=>BookTab(0));
        }
        void ReadFromMemory(WordScene found,int index){
            wordFilter="全篇";packFilter=null;wordTab=0;FillDeck();wordPage=deck.IndexOf(found);
            for(int i=0;i<4;i++)MarkTab(wordTabs[i],i==0);
            RenderWord(index>=0);
            if(index>=0)ChooseWord(index,true);
        }
        void ConfirmErase(Leaf leaf){
            wordStatus.text="从拾遗册移走这张诗笺吗？";
            Option(0,"保留",RenderWord);Option(1,"确定移走",()=>{Notebook.favorites.Remove(leaf);CommitLeaves();RenderWord();},true);
            Option(2,"导出诗笺",()=>wordStatus.text=PrintPoem(leaf.title,leaf.body,leaf.stamp,leaf.route));
        }
        void SaveLeaf()=>wordStatus.text=Collect(displayed,wordTab==0);
        string Collect(Leaf leaf,bool now){
            var list=Notebook.favorites;
            if(list.Exists(x=>x.title==leaf.title&&x.body==leaf.body))return "这张诗笺已经收好了。";
            if(list.Count>=300)return "已收满 300 张，可先导出并移出几张。";
            list.Insert(0,new Leaf{key=leaf.key,route=leaf.route,title=leaf.title,body=leaf.body,choice=leaf.choice,
                stamp=now?LeafStamp(leaf.route>=0?tripTitles[leaf.route]:rooms[Studio.RoomId]):leaf.stamp});
            CommitLeaves();return "已收入拾遗册。";
        }
        void CollectCaption(){
            if(WordOpen||QuietTime||string.IsNullOrEmpty(Reply))return;
            RevealLine();
            if(!collectedHint){
                var chip=RectOf(safe,"Collected",0,-147,455,58,.5f,1);
                Shape(chip,"803553F2",29);
                collectedHint=Label(chip,"",0,0,424,53,23,"FFF9ED",TextAnchor.MiddleCenter);
                FitWord(collectedHint,17,23);
            }
            var record=Notebook.history.Count>0&&Notebook.history[0].body==Reply?Notebook.history[0]:
                new Leaf{title=rooms[Studio.RoomId]+"小记",body=Reply};
            collectedHint.text=Collect(record,true);
            collectedUntil=Time.unscaledTime+1.9f;
            collectedHint.transform.parent.gameObject.SetActive(true);
        }
        void ReadOpening(WordScene s){
            wordScene=s;wordPart=0;
            if(s.Key=="#ticket/1"&&SeatAtDesk){stationGame=false;TickStation(elapsedDay);}
            var place=s.place=="不限"?"":s.place+"  ·  ";
            string stamp=place+(s.season=="不限"?"":s.season+"  ·  ")+s.style;
            DisplayLeaf(new Leaf{key=s.Key,route=WordRoute(s),title=s.title,stamp=stamp,body=s.Text},true);
            bool here=FitsHere(s);
            if(wordFilter=="此刻"&&here)RecentlyRead(s);
            bool play=s.category=="共写";
            if(s.choices.Length==0){
                Option(0,"再读一句",()=>TurnWord(1));Option(1,"收藏",SaveLeaf);Option(2,"合上",CloseWords);
            }else for(int i=0;i<3;i++){
                int k=i;Option(i,s.choices[i].label,()=>ChooseWord(k));
            }
            wordStatus.text=play?"选一个意象，一起补完这首诗。":
                !here?"手账选读  ·  "+s.state+"  ·  长按台词收藏":"想怎么接话？  ·  长按台词收藏";
            if(here&&s.category=="健康")wordStatus.text="选一句回应，再到健康手记照顾小粉。";
            if(here)WordReact(s,false);
        }
        void WordReact(WordScene s,bool response){
            if(SeatedNow){controller.SayFromSeat(response?displayed.body:s.Text,response);return;}
            if(Observing||Traveling||ActivityOverlay||RestMode||PomMode||controller.Moving)return;
            CompanionExpression mood=QuietCare&&!Comforted?CompanionExpression.Concern:s.Mood;
            if(response&&!QuietCare&&s.category=="诗笺")mood=CompanionExpression.Smile;
            controller.React(s.KeepPose||QuietCare?CompanionAction.None:s.Action,mood,2.4f);
        }
        public void ChooseWord(int i,bool replay=false){
            var s=wordScene;
            if(s==null||i<0||i>=s.choices.Length)return;
            var answer=s.choices[i];wordPart=1;
            if(!replay&&s.Key.StartsWith("#ticket/",StringComparison.Ordinal)){AnswerTicket(s,i);return;}
            if(!replay&&wordFilter=="此刻"&&FitsHere(s)&&(!string.IsNullOrEmpty(answer.NextKey)||Notebook.nextPage==s.Key))
                Notebook.nextPage=answer.NextKey;
            FinishLine(s,answer.label,answer.Text,replay);
            WordScene next=WordPacks.Find(answer.NextKey);
            if(next!=null)Option(0,"接着聊",()=>ReadOpening(next),true);
            else if(ExtraTurn(s,i,out var label,out var line))Option(0,label,()=>{
                wordPart=2;
                FinishLine(s,label,line);
                OfferMore(s);
                Option(1,"上一句",()=>ChooseWord(i,true));
                Option(2,"收藏",SaveLeaf);
            },true);
            else OfferMore(s);
            Option(1,"换个回答",()=>ReadOpening(s));
            Option(2,"收藏",SaveLeaf);
        }
        void OfferMore(WordScene s){
            if(s.category=="健康"&&CareSeconds>0&&FitsHere(s)&&CanTend){
                Option(0,"健康手记",()=>{CloseWords();OpenPrompt();},true);
            }else Option(0,s.category=="共写"?"再写一首":"再聊一篇",()=>TurnWord(1));
        }
        void FinishLine(WordScene s,string choice,string text,bool replay=false){
            int route=WordRoute(s);
            string stamp="你选了  「"+choice+"」";
            DisplayLeaf(new Leaf{key=s.Key,title=s.title,body=text,stamp=stamp,choice=choice,route=route},!replay);
            if(replay){wordStatus.text="从上次的话接着聊吧。";return;}
            wordStatus.text=s.category=="共写"?"小粉与你  ·  "+s.season:
                wordPart==2?"这句话，留在回忆里了。":s.category=="健康"?"手账对话不会代替实际照顾。":"这句话也可以留下来。";
            if(FitsHere(s)||s.category=="共写")WordReact(s,true);
            RecentlyRead(s);RememberTalk(s.title,text,s.Key,choice,route);
        }
        void ShowPack(){
            var p=WordPacks.Packs[wordPage];
            DisplayLeaf(new Leaf{title=p.name,stamp=(p.builtin?"内置":"本机")+"   ·   "+p.version+"   ·   "+p.scenes.Length+" 篇",
                body=(p.enabled?"已启用":"已停用")+"\n"+p.scenes[0].title+"  ·  "+p.scenes[0].style});
            wordStatus.text=WordPacks.Busy?"正在整理言叶，请稍候。":"支持 JSON、JSONL、JSONL.GZ 和 TXT";
            Option(0,p.enabled?"停用":"启用",()=>{var msg=WordPacks.SetEnabled(p,!p.enabled);wordRevision=WordPacks.Revision;RenderWord();wordStatus.text=msg;});
            Option(1,"读这本",()=>{
                if(!p.enabled){wordStatus.text="启用后就可以阅读了。";return;}
                packFilter=p.id;wordFilter="全篇";BookTab(0);
            },p.enabled);
            if(p.builtin)Option(2,"导入新包",ImportWords);
            else Option(2,"移除",()=>{
                deleteId=p.id;
                wordStatus.text="从游戏里移除这个包？原文件和收藏会保留。";
                Option(1,"取消",()=>{deleteId=null;RenderWord();});
                Option(2,"确认移除",()=>{
                    if(deleteId!=p.id)return;
                    var msg=WordPacks.Remove(p);deleteId=null;wordRevision=WordPacks.Revision;RenderWord();wordStatus.text=msg;
                },true);
            });
        }
        void ImportWords(){
            wordStatus.text="请选择对话文件……";
            WordPacks.Pick(msg=>{
                if(!this||!WordOpen||wordTab!=3)return;
                if(wordRevision!=WordPacks.Revision)wordPage=WordPacks.Packs.Count-1;
                wordRevision=WordPacks.Revision;RenderWord();
                if(!string.IsNullOrEmpty(msg))wordStatus.text=msg;
            });
        }
    }
}
