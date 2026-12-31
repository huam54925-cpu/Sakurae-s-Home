using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;
namespace PinkCompanion {
    public partial class CompanionUI:MonoBehaviour {
        public CharacterCompanionController controller;
        public DialogueData data;
        public Font font;
        Font song;
        Font ReadingFont=>song?song:font;
        public Canvas canvas;
        RectTransform safe;
        Text caption,section;
        readonly Text[] labels=new Text[4];
        readonly PetalGraphic[] icons=new PetalGraphic[4];
        readonly Button[] answers=new Button[4];
        CompanionStudio Studio=>controller.studio;
        RectTransform chat, lights, cameraTray;
        Text roomName,motionName;
        readonly Text[] values=new Text[4];
        readonly Slider[] sliders=new Slider[4];
        readonly PetalGraphic[] swatches=new PetalGraphic[4];
        readonly List<DialogueOption> topics=new List<DialogueOption>();
        readonly List<DialogueOption> branch=new List<DialogueOption>();
        readonly DialogueOption[] selected=new DialogueOption[4];
        readonly List<DialogueOption> walks=new List<DialogueOption>();
        public int Pages=>Mathf.CeilToInt(topics.Count/3f);
        int tool;
        public bool WalkMode=>tool==3;
        public bool PomMode=>tool==6||(Observing&&controller.activity==DayTask.PlayPom&&controller.pom.Active);
        RectTransform pomTray;
        Text pomButton,pomHint;
        void BuildPom(){
            pomButton=Pill(chat,"毛球",-246,46,152,58,()=>Tools(6),PillGlass,InkMuted,25,"plush",true);
            pomTray=Tray("Play with pom",148);
            Shape(RectOf(pomTray,"Rose",-272,0,56,56),"BE4773",0,"plush");
            Label(pomTray,"毛球时间",-141,26,182,52,26,"A43460");
            Pill(pomTray,"聊毛球",70,29,124,48,()=>OpenWords("毛球"),"FBE0E7","973956",21);
            pomHint=Label(pomTray,"拖毛球，另一指横滑转身", -22,-23,426,50,23,"674952");
            Pill(pomTray,"完成",229,0,142,68,()=>Panel(0),"B5446B","FFFFFF",26);
        }
        void PomStatus(){
            var p=controller.pom;
            string hint=!p.Held?string.IsNullOrEmpty(Notebook.pomNickname)?"拖毛球，另一指横滑转身":"拖动"+Notebook.pomNickname+"，另一指横滑转身":
                p.Cheek>.2f?"脸颊有点痒，松手会弹回来哦":
                p.Zone==5?"头发被你拨乱啦。再梳一下？":
                p.Zone==1?"试试轻轻碰脸颊":
                p.Zone!=0&&p.HitKind==4?"轻轻拖一下，衣料也会跟着动":
                p.Zone!=0&&p.HitKind==7?"毯子软软的，毛球陷进去一点啦":
                p.Zone==2?"好软呀，像一小团云":
                p.Zone==3?"接住啦！换另一只手试试":
                p.Zone==4?"呀，差一点就跳起来了":"移到小粉身边试试";
            if(pomHint.text!=hint)pomHint.text=hint;
        }
        public bool Fast{get;private set;}
        public int Page=>page;
        public int PendingChoices=>branch.Count;
        readonly List<(DialogueOption node,string line)> history=new List<(DialogueOption,string)>();
        readonly Dictionary<DialogueOption,int> times=new Dictionary<DialogueOption,int>();
        readonly List<DialogueOption> stories=new List<DialogueOption>();
        int volume;
        public int StoryVolume=>volume+1;
        public bool IsStoryPage=>topics.Count>page*3 && topics[page*3].shelf==1;
        public string Reply {get;private set;}
        public string Answer(int i)=>labels[i].text;
        Text bookButton;
        RectTransform stroll,indexTray,topHint;
        Text strollButton,walkHint,normalSpeed,fastSpeed;
        Text[] indexLabels;
        string drink="热牛奶";
        bool customReturn;
        float hintTime;
        static readonly string[] titles={"","日常","互动","表情","小游戏","心情","穿搭","早晚","","小厨房","猜一猜","旅行闲聊","心愿","故事","动作","小确幸","沐浴","梳妆","洗衣","悄悄话"};
        public int DialogueRoom=>Studio.Kitchen?6:Studio.Level?5:Studio.Lake?4:Studio.Bath?3:Studio.Bedroom?2:1;
        static readonly string[] lakeTopics={"春信","消夏","秋游","初雪"};
        string Topic(int i)=>Studio.Lake&&i>=16?lakeTopics[i-16]:i==0?(Studio.Kitchen?"料理台":Studio.Level?"客厅":Studio.Lake?"湖畔":Studio.Bath?"浴室":Studio.Bedroom?"卧室":"小屋"):i==8?(Studio.Kitchen?"餐桌":Studio.Level?"茶几":Studio.Lake?"栈桥":Studio.Bath?"香皂":Studio.Bedroom?"枕边":"窗边"):i<titles.Length?titles[i]:"其他";
        const string WalkTip="轻点空地，让小粉走过去";
        void BuildWalk(){
            stroll=Tray("Choose destination",161);
            walkHint=Label(stroll,WalkTip,0,44,608,52,26,ink,TextAnchor.MiddleCenter);
            normalSpeed=Pill(stroll,"常速",-232,-26,139,66,()=>SetFast(false));
            fastSpeed=Pill(stroll,"轻快",-84,-26,139,66,()=>SetFast(true));
            Pill(stroll,"复位",78,-26,129,66,Studio.ResetPick);
            Pill(stroll,"完成",226,-26,145,66,ToggleWalkMode,"B34462","FFFFFF");
            topHint=RectOf(safe,"Orbit hint",0,-61,390,61,.5f,1);
            Shape(topHint,"FFF9EEF5",31).raycastTarget=true;
            Shape(RectOf(topHint,"Rotate",-151,0,40,40),"99546B",0,"swap");
            Label(topHint,"左右拖动可旋转视角",15,1,308,52,24,ink,TextAnchor.MiddleCenter);
            SetFast(false);
        }
        public void SetFast(bool fast){
            if(controller.Moving)return;
            Fast=fast;
            normalSpeed.color=C(Fast?"805757":"FFFFFF");
            normalSpeed.transform.parent.GetComponent<PetalGraphic>().color=C(Fast?"F7EAE3":"A43761");
            fastSpeed.color=C(Fast?"FFFFFF":"805757");
            fastSpeed.transform.parent.GetComponent<PetalGraphic>().color=C(Fast?"A43761":"F7EAE3");
        }
        public void ToggleWalkMode(){
            if(WalkMode){Panel(0);return;}
            if(controller.Moving)return;
            if(Studio.Free)Studio.SetFree(false);
            Studio.ResetPick();
            Hint(WalkTip);
            Panel(3);
        }
        void Hint(string line,bool error=false,float seconds=0){
            walkHint.color=C(error?"AD3754":ink);walkHint.text=line;
            hintTime=seconds;
        }
        static bool Over(Camera c,Vector2 pixel,Vector3 a,Vector3 b,float radius){
            Vector3 pa=c.WorldToScreenPoint(a),pb=c.WorldToScreenPoint(b);
            if(pa.z<=0 || pb.z<=0)return false;
            Vector2 axis=(Vector2)(pb-pa);
            float t=Mathf.Clamp01(Vector2.Dot(pixel-(Vector2)pa,axis)/Mathf.Max(.001f,axis.sqrMagnitude));
            Vector2 point=(Vector2)pa+t*axis;
            Vector3 q=Vector3.Lerp(a,b,t);
            float r=(c.WorldToScreenPoint(q+c.transform.right*radius)-c.WorldToScreenPoint(q)).magnitude;
            return (pixel-point).sqrMagnitude<r*r;
        }
        bool TouchingCharacter(Vector2 screen){
            var c=controller.mainCamera;
            Vector3 P(string k)=>controller.Bone(k).position;
            var head=P("頭")+controller.transform.up*.10f;
            return Over(c,screen,head,head,.175f)
                ||Over(c,screen,P("首"),P("腰")-controller.transform.up*.08f,.164f)
                ||Over(c,screen,P("足.R"),P("足首.R")-controller.transform.up*.04f,.084f)
                ||Over(c,screen,P("足.L"),P("足首.L")-controller.transform.up*.04f,.084f)
                ||Over(c,screen,P("腕.R"),P("ひじ.R"),.062f)||Over(c,screen,P("腕.L"),P("ひじ.L"),.062f)
                ||Over(c,screen,P("ひじ.R"),P("手首.R"),.06f)||Over(c,screen,P("ひじ.L"),P("手首.L"),.06f);
        }
        public bool TapGround(Vector2 screenPoint){
            if(ActivityOverlay||WordOpen||QuietTime)return false;
            if(Observing||tool==2||Studio.Free&&tool==0)return !TouchingCharacter(screenPoint)&&TapLifeItem(screenPoint);
            if(controller.Moving || controller.Resting || Studio.Free || (tool!=0&&!WalkMode))return false;
            if(TouchingCharacter(screenPoint)){
                if(WalkMode)Hint("脚下就是这里呀，再选一块空地吧。",false,2);
                else Pet();
                return false;
            }
            if(tool==0&&TapLifeItem(screenPoint))return true;
            if(TapMattress(screenPoint))return true;
            if(!controller.floor.Pick(controller.mainCamera,screenPoint,controller.transform.position,out var ground)
                || !controller.TryWalk(ground,Fast)){
                if(WalkMode)Hint("那里走不到，换一块没有遮挡的空地吧。",true,2.8f);
                else if(controller.CloseUp)Pet();
                else Show("这儿走不到。试试「点地走」，找块空地吧。",true);
                return false;
            }
            customReturn=false;
            ClearBranch();
            Hint(Fast?"好，我快点过去！":"好，我正往那边走。");
            Show(walkHint.text,true);Refresh();return true;
        }
        void ClearBranch(){history.Clear();branch.Clear();}
        string Personalize(string s)=>s.Replace("{饮料}",drink).Replace("{熊}",bearName==""?"小熊":bearName);
        void LoadBranch(DialogueOption node){
            branch.Clear();
            if(!string.IsNullOrEmpty(node.opens))
                foreach(var option in data.options)if(option.group==node.opens && option.room==node.room)branch.Add(option);
        }
        Text Pill(RectTransform parent,string label,float x,float y,float w,float h,UnityEngine.Events.UnityAction fn,
            string bg="F7EAE3",string fg="874D55",int size=24,string icon=null,bool high=false){
            var r=RectOf(parent,label,x,y,w,h,.5f,high?1:.5f);
            if(bg=="F7EAE3")bg=ChoicePink;
            if(bg=="B84965"||bg=="A83F69"||bg=="B5446B"||bg=="AC4267")bg=SakuraAccent;
            Click(Shape(r,bg,h*.5f,"box",1.5f),fn);
            if(icon!=null)Shape(RectOf(r,icon,30-w*.5f,0,41,42),fg,0,icon);
            return Label(r,label,icon==null?0:19,1,w-(icon==null?10:47),h-3,size,fg,TextAnchor.MiddleCenter);
        }
        RectTransform Tray(string name,float h){
            var panel=RectOf(safe,name,0,28+h*.5f,668,h,.5f,0);
            Shape(RectOf(panel,"Shadow",0,-10,668,h),GlassShadow,46);
            var surface=RectOf(panel,"Paper",0,0,668,h);
            Shape(surface,GlassPaper,44,"box",2,GlassBorder,.06f).raycastTarget=true;
            return panel;
        }
        void BuildTools(){
            lights=Tray("Lighting",392);
            Label(lights,"光线与发色",-173,149,248,56,28,"AB465D");
            Pill(lights,"重置光线",78,149,148,58,()=>{Studio.ResetLight();SyncLight();});
            Pill(lights,"完成",235,149,126,58,()=>Tools(1),"B84965","FFFFFF");
            string[] names={"亮度","冷暖","方向","高度"};
            float[] mins={.4f,-1,-180,0},maxs={1.6f,1,180,85};
            float[] initial={Studio.Brightness,Studio.Warmth,Studio.Direction,Studio.Elevation};
            for(int i=0;i<4;i++){
                int k=i;float y=83-i*56;
                Label(lights,names[i],-251,y,91,48,24,ink);
                var rt=RectOf(lights,"Light slider "+i,-11,y,379,54);
                var hit=rt.gameObject.AddComponent<Image>();hit.color=Color.clear;
                Shape(RectOf(rt,"Track",0,0,379,10),"F2C8DCAA",5);
                var thumb=RectOf(rt,"Thumb",0,0,34,-20);
                Shape(thumb,"CE5672",17);
                Shape(RectOf(thumb,"Center",0,0,14,14),"FFF9ED",7);
                var slider=rt.gameObject.AddComponent<Slider>();sliders[i]=slider;
                slider.handleRect=thumb;slider.minValue=mins[i];slider.maxValue=maxs[i];slider.transition=Selectable.Transition.None;
                slider.navigation=new Navigation{mode=Navigation.Mode.None};
                values[i]=Label(lights,"",241,y,111,49,22,"9E4755",TextAnchor.MiddleRight);
                slider.SetValueWithoutNotify(initial[i]);
                slider.onValueChanged.AddListener(v=>{if(tool!=1)return;Studio.SetLight(k,v);SyncLight();});
            }
            for(int i=0;i<4;i++){
                int k=i;
                Text t=Pill(lights,CompanionStudio.HairNames[i],(i-1.5f)*151,-151,140,60,
                    ()=>{Studio.SetHair(k);SyncLight();},"F7EAE3",ink,23);
                swatches[i]=t.transform.parent.GetComponent<PetalGraphic>();
                Shape(RectOf(swatches[i].transform,"Sample",-49,0,18,18),new[]{"F4E8DC","E490AC","875544","9A85C1"}[i],0,"dot").fixedTint=true;
                t.rectTransform.anchoredPosition=new Vector2(10,1);
            }
            cameraTray=Tray("Free camera",232);
            Label(cameraTray,"单指旋转  ·  双指平移或缩放",-69,74,462,49,22,ink);
            Pill(cameraTray,"收起",245,74,122,52,()=>Panel(0));
            motionName=Pill(cameraTray,"转动中",-232,4,144,59,()=>{Studio.PanMode=!Studio.PanMode;Refresh();},"FCE1E5","A54158");
            Pill(cameraTray,"拉近",-77,4,144,59,()=>Studio.Dolly(.8f));
            Pill(cameraTray,"拉远",77,4,144,59,()=>Studio.Dolly(1.25f));
            Pill(cameraTray,"复位",232,4,144,59,()=>{Studio.ResetCamera();Refresh();});
            BuildObservation();BuildWalk();BuildIndex();BuildMusic();BuildPom();BuildRestMenu();BuildInteractions();BuildCare();SyncLight();Panel(0);
        }
        void SyncLight(){
            sliders[0].SetValueWithoutNotify(Studio.Brightness);sliders[1].SetValueWithoutNotify(Studio.Warmth);
            sliders[2].SetValueWithoutNotify(Studio.Direction);sliders[3].SetValueWithoutNotify(Studio.Elevation);
            values[0].text=Mathf.RoundToInt(Studio.Brightness*100)+"%";
            values[1].text=Mathf.Abs(Studio.Warmth)<.01f?"自然":(Studio.Warmth>0?"暖 ":"冷 ")+Mathf.RoundToInt(Mathf.Abs(Studio.Warmth)*100);
            values[2].text=Mathf.RoundToInt(Studio.Direction)+"°";values[3].text=Mathf.RoundToInt(Studio.Elevation)+"°";
            for(int i=0;i<4;i++)swatches[i].color=C(i==Studio.Hair?"F6BBC9":"F6EDE4");
        }
        void Panel(int id){
            if(tool==11&&id!=11)ReleaseDecorCamera();
            if(Observing&&id!=8){StopObservation();return;}
            observation.gameObject.SetActive(id==8);
            if(id==6&&controller.Moving)return;
            if(tool==6&&id!=6)controller.pom.DisableToy();
            if(id==6)controller.pom.EnableToy();
            pomTray.gameObject.SetActive(id==6);
            if(id==6)PomStatus();
            if(tool==1)Studio.Save();
            if(tool==5)music.Save();
            tool=id;RestPanel(id);chat.gameObject.SetActive(id==0);
            lights.gameObject.SetActive(id==1);cameraTray.gameObject.SetActive(id==2);
            controller.Picking=id==3;
            stroll.gameObject.SetActive(WalkMode);
            topHint.gameObject.SetActive(WalkMode);
            indexTray.gameObject.SetActive(id==4);
            careTray.gameObject.SetActive(id==9);
            musicTray.gameObject.SetActive(id==5);
            if(togetherTray)togetherTray.gameObject.SetActive(id==11);
            bool top=!WalkMode&&!RestMode&&!Observing&&id!=10;
            roomName.transform.parent.gameObject.SetActive(top);
            foreach(var icon in new[]{prefButton,phoneIcon,lightIcon,cameraIcon,zoomIcon})icon.gameObject.SetActive(top);
            if(id==4)OpenTopics();
            if(id==1)SyncLight();
            Refresh();RefreshCarePrompt();
        }
        public void Tools(int id){
            if(id==2){
                if(tool==11)ReleaseDecorCamera();
                if(tool==2){Studio.SetFree(false);Panel(0);}
                else {if(!Studio.Free)Studio.SetFree(true);Panel(2);}
            }else Panel(tool==id?0:id);
        }
        void CollectTopics(){
            topics.Clear();walks.Clear();stories.Clear();ClearBranch();page=0;customReturn=false;
            foreach(var item in data.options){
                if(item.room!=0&&item.room!=DialogueRoom)continue;
                if(item.action==CompanionAction.Walk)walks.Add(item);
                else if(string.IsNullOrEmpty(item.group)){
                    if(item.shelf>0)stories.Add(item);
                    if(item.shelf<=1)topics.Add(item);
                }
            }
        }
        string BedroomHello()=>string.IsNullOrEmpty(bearName)?"你来啦！要不要给窗台的小熊起个名字？":"你来啦！我和"+bearName+"都在等你。";
        static readonly string[] rooms={"阳光房","粉色卧室","樱花客厅","粉糖厨房","蔷薇浴室","樱粉湖畔","樱风公园"};
        const int HomeRooms=6;
        public void SwitchRoom()=>EnterRoom((Studio.RoomId+1)%HomeRooms);
        public void EnterRoom(int id){
            if(controller.Moving||Observing)return;
            if(PomMode)controller.pom.DisableToy();
            VisitRoom(id);CollectTopics();Panel(0);
            Show(Studio.Lake?LakeGreeting():Studio.Bath?"浴室里暖烘烘的。点「话题」，最下面那一排是这里的小故事。":Studio.Level?"客厅的窗帘换成粉色了。陪我坐一会儿吧。":Studio.Kitchen?"来厨房啦！今天一起做点什么好吃的？":Studio.Bedroom?BedroomHello():"我们回到阳光房啦！",true);
        }

        readonly string[] fills={ChoicePink,ChoicePink,ChoicePink,ChoiceMint};
        readonly string[] inks={"C3637B","C3637B","C3637B","48846A"};
        readonly string[] texts={"72374C","72374C","72374C","2F6652"};
        string bearName="";
        int page,taps;
        float elapsed;
        string reply;
        bool busy;
        Rect area;
        const string ink="533D43";
        static Color C(string s){ColorUtility.TryParseHtmlString("#"+s,out var c);return c;}
        RectTransform RectOf(Transform parent,string name,float x,float y,float w,float h,float ax=.5f,float ay=.5f){
            GameObject obj=new GameObject(name,typeof(RectTransform));obj.layer=5;
            var rt=(RectTransform)obj.transform;rt.SetParent(parent,false);
            rt.anchorMin=rt.anchorMax=new Vector2(ax,ay);rt.sizeDelta=new Vector2(w,h);
            rt.anchoredPosition=new Vector2(x,y);return rt;
        }
        PetalGraphic Shape(RectTransform rt,string color,float radius=0,string glyph="box",float border=0,string edge=GlassBorder,float gloss=0){
            var g=rt.gameObject.AddComponent<PetalGraphic>();
            g.radius=radius;g.borderWidth=border;g.borderColor=C(edge);g.topGloss=gloss;g.glyph=glyph;g.color=C(color);g.raycastTarget=false;g.SetAllDirty();return g;
        }
        Text Label(RectTransform parent,string text,float x,float y,float width,float height,int size,string color,TextAnchor align=TextAnchor.MiddleLeft){
            var rt=RectOf(parent,"Text",x,y,width,height);
            var ui=rt.gameObject.AddComponent<SakuraLabel>();ui.font=size>=27&&!parent.GetComponent<Button>()?ReadingFont:font;ui.fontSize=size;
            ui.text=text;ui.color=C(color);ui.alignment=align;ui.raycastTarget=false;
            ui.verticalOverflow=VerticalWrapMode.Overflow;
            ui.horizontalOverflow=HorizontalWrapMode.Wrap;return ui;
        }
        Button Click(PetalGraphic face,UnityEngine.Events.UnityAction callback){
            face.raycastTarget=true;var b=face.gameObject.AddComponent<Button>();b.targetGraphic=face;
            b.navigation=new Navigation{mode=Navigation.Mode.None};var colors=b.colors;
            colors.pressedColor=C("EBC2D0FF");colors.fadeDuration=.09f;colors.highlightedColor=Color.white;
            b.colors=colors;b.onClick.AddListener(callback);return b;
        }
        void Start(){Init();}
        public void Init(){
            if(canvas)return;
            LoadAppearance();song=Resources.Load<Font>("Typography/SerifSC");
            WordPacks.Warmup();
            controller.Initialize();LoadSeasons();InitHouse();FurnishHome();FurnishBath();FurnishInteractive();FurnishWater();FurnishCare();InitLakeSeasons();RefreshSeasonSky(0);
            CollectTopics();
            if(Application.isPlaying){
                bearName=PlayerPrefs.GetString("bearName","");
                drink=PlayerPrefs.GetString("drink","热牛奶");
            }
            var root=new GameObject("Home interface",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));root.layer=5;
            canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(720,1280);scaler.matchWidthOrHeight=0;
            var surface=RectOf(root.transform,"Touch and drag",0,0,0,0);
            surface.anchorMin=Vector2.zero;surface.anchorMax=Vector2.one;
            var image=surface.gameObject.AddComponent<Image>();image.color=Color.clear;
            surface.gameObject.AddComponent<CompanionTouch>().ui=this;
            safe=RectOf(root.transform,"Safe area",0,0,0,0);
            safe.anchorMin=Vector2.zero;safe.anchorMax=Vector2.one;
            SafeArea();
            roomName=Pill(safe,"粉色卧室",-224,-60,220,64,SwitchRoom,PillGlass,InkMuted,25,null,true);
            Shape(RectOf(roomName.transform.parent,"Petal",-84,0,13,13),"D76486",0,"dot");
            Shape(RectOf(roomName.transform.parent,"Switch",80,0,36,36),InkMuted,0,"swap");
            roomName.rectTransform.sizeDelta=new Vector2(144,58);
            prefButton=IconButton(safe,"设置",4,-60,64,"settings",OpenPreferences);
            phoneIcon=IconButton(safe,"手机",80,-60,64,"phone",OpenPhone);
            lightIcon=IconButton(safe,"灯光",156,-60,64,"sun",()=>Tools(1));
            cameraIcon=IconButton(safe,"镜头",232,-60,64,"view",()=>Tools(2));
            zoomIcon=IconButton(safe,"看近点",308,-60,64,"zoom",Toggle);
            BuildChat();
            BuildTools();BuildTogether();
            controller.Arrived+=OnArrival;
            string welcome=Studio.Lake?LakeGreeting():Studio.Bath?"刚换了玫瑰香皂，你闻闻，是不是很像花园？":Studio.Kitchen?"厨房开张啦！今天想吃点什么？":Studio.Level?"坐一会儿吧。我把七套衣服都放进「穿搭」了。":Studio.Bedroom?BedroomHello():data.greetingText;
            if(Application.isPlaying&&!Application.isBatchMode&&PlayerPrefs.HasKey("nextHello")){
                welcome=PlayerPrefs.GetString("nextHello");PlayerPrefs.DeleteKey("nextHello");PlayerPrefs.Save();
            }
            Show(welcome,true);Refresh();
        }
        void OnDestroy(){if(lockPrint)Destroy(lockPrint);DisposeTrip();ClearCareProps(); if(canvas){SaveSeasons();DisposeLakeSeasons();} ReleaseExtras();if(cupMesh)Destroy(cupMesh);if(controller)controller.Arrived-=OnArrival; }
        void SafeArea(){
            if(!Application.isPlaying)return;
            var a=Screen.safeArea;
            if(area==a||a.width<1||a.height<1)return;
            area=a;
            var scaler=canvas.GetComponent<CanvasScaler>();
            if(scaler.enabled){
                scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;
                scaler.scaleFactor=Mathf.Min(a.width/720f,a.height/1220f);
            }
            safe.anchorMin=new Vector2(a.xMin/Screen.width,a.yMin/Screen.height);
            safe.anchorMax=new Vector2(a.xMax/Screen.width,a.yMax/Screen.height);
        }
        public void Refresh(){
            SyncCameraTray();
            bool inBranch=branch.Count>0;
            bool book=IsStoryPage;
            music.SetSceneMusic(Studio.RoomId,book,tool==7);
            if(tool==5)SyncMusic();
            var pool=inBranch?branch:book?stories:topics;
            int first=inBranch?0:(book?volume:page)*3;
            section.text=book&&history.Count>0?history[0].node.buttonLabel:Topic(page);
            bookButton.transform.parent.gameObject.SetActive(book&&!inBranch);
            pomButton.transform.parent.gameObject.SetActive(!book||inBranch);
            pomButton.transform.parent.GetComponent<Button>().interactable=!controller.Moving;
            bookButton.text="换一辑  "+(volume+1)+"/"+(stories.Count/3);
            bookButton.transform.parent.GetComponent<Button>().interactable=!controller.Moving;
            previousIcon.color=C(history.Count>0?SakuraSoft:"FFF9FB66");
            strollButton.transform.parent.GetComponent<Button>().interactable=!controller.Moving;
            fastSpeed.transform.parent.GetComponent<Button>().interactable=!controller.Moving;
            normalSpeed.transform.parent.GetComponent<Button>().interactable=!controller.Moving;
            for(int i=0;i<4;i++){
                bool walk=i==3;
                var entry=walk?walks[controller.AtWindow||controller.AtCustom?1:0]:pool[first+i];
                selected[i]=entry;
                labels[i].text=walk&&controller.AtCustom?"回到原位":walk&&Studio.Lake&&!controller.AtWindow?"去栈桥尽头":walk&&Studio.Bath&&!controller.AtWindow?"去洗手台":walk&&Studio.Kitchen&&!controller.AtWindow?"去料理台旁":walk&&Studio.Bedroom&&!controller.AtWindow?"去地毯那边":entry.buttonLabel;
                icons[i].glyph=walk&&Studio.Bedroom?"home":entry.icon;icons[i].SetVerticesDirty();
                answers[i].interactable=!controller.Moving;
            }
            HouseLabels();RefreshRest();startLife.interactable=!controller.Moving;
            phoneIcon.GetComponent<Button>().interactable=!controller.Moving;
            roomName.text=rooms[Studio.RoomId];
            roomName.transform.parent.GetComponent<Button>().interactable=!controller.Moving;
            StyleIcon(lightIcon,tool==1);StyleIcon(cameraIcon,tool==2);
            motionName.text=Studio.PanMode?"平移中":"转动中";
            StyleIcon(zoomIcon,controller.CloseUp||Studio.Free);
            if(controller.Moving)labels[3].text=controller.CustomWalk?"正在走动":controller.AtWindow?"走回来啦":Studio.Bedroom||Studio.Kitchen||Studio.Bath||Studio.Lake?"走过去啦":"去窗边啦";
        }
        public void NextVolume(){
            if(!IsStoryPage||branch.Count>0||controller.Moving)return;
            volume=(volume+1)%(stories.Count/3);
            ClearBranch();Show(VolumeIntro(),true);Refresh();
        }
        string VolumeIntro()=>volume==0?"今晚想听哪一篇？故事怎么走，由你来选。":volume==1?"下雨的夜里，街角多了三件奇妙的事。":"这一辑有楼梯、海边，还有多出来的一天。";
        public void GoPage(int n){
            ClearBranch();page=(n%Pages+Pages)%Pages;
            if(!controller.Moving)Show(PageIntro(),true);
            if(tool==4)Panel(0);else Refresh();
        }
        public void NextPage()=>GoPage(page+1);
        public void PreviousPage(){
            if(history.Count==0){GoPage(page-1);return;}
            history.RemoveAt(history.Count-1);
            if(history.Count==0){branch.Clear();Show(IsStoryPage?VolumeIntro():PageIntro(),true);}
            else{
                var parent=history[history.Count-1];LoadBranch(parent.node);
                Show(parent.line,true);
            }
            Refresh();
        }
        public void Toggle(){
            if(Studio.Free){Studio.SetFree(false);Panel(0);}
            else{controller.ToggleView();Refresh();}
        }
        public void Choose(int i){
            if(controller.Moving)return;
            var entry=selected[i];
            if(entry.opens=="style"&&petal)Wear(Suit((Outfit+1)%Names.Length),true);
            if(entry.group=="tea"){
                drink=entry.buttonLabel;
                if(Application.isPlaying){PlayerPrefs.SetString("drink",drink);PlayerPrefs.Save();}
            }
            if(entry.group=="bear"){
                bearName=i==0?"月饼":i==1?"小队长":"晚安";
                if(Application.isPlaying){PlayerPrefs.SetString("bearName",bearName);PlayerPrefs.Save();}
            }
            if(entry.group=="mirror"){
                Studio.SetHair(i==2?3:i);Studio.Save();
            }else if(entry.group=="moon"||entry.group=="sunlight"){
                Studio.ResetLight();
                if(i!=2){
                    bool moon=entry.group=="moon",warm=moon?i==0:i==1;
                    Studio.SetLight(0,moon?.59f:.93f);
                    Studio.SetLight(1,warm?.90f:-.74f);
                    Studio.SetLight(2,warm?-61:47);
                    Studio.SetLight(3,warm?17:38);
                }
                Studio.Save();
            }
            if(entry.action==CompanionAction.Present)controller.LookAtProp(entry.opens);
            customReturn=entry.action==CompanionAction.Walk&&controller.AtCustom;
            string line=Studio.Lake&&entry.action==CompanionAction.Walk&&!controller.AtWindow&&!controller.AtCustom?"沿着木板走，听听脚下的水声。":Studio.Bath&&entry.action==CompanionAction.Walk&&!controller.AtWindow&&!controller.AtCustom?"好呀，我去洗手台边看看。":customReturn?"好，我走回原来的地方。":Studio.Kitchen&&entry.action==CompanionAction.Walk&&!controller.AtWindow?"好，去料理台旁看看。":LineFor(entry);
            if(Application.isPlaying&&!Application.isBatchMode&&!string.IsNullOrEmpty(entry.nextGreeting)){
                PlayerPrefs.SetString("nextHello",entry.nextGreeting);PlayerPrefs.Save();
            }
            if(entry.opens=="style"&&petal)line=Outfit switch {
                6=>"毛衣暖乎乎的。我把手缩进袖口，连指尖都暖起来啦。",
                5=>"这一身好轻快。去湖边走走吧，风吹过来一定很凉快。",
                4=>"换上樱粉泳装啦！风把头发吹乱了，帮我看看？",
                3=>"这件衬衫的袖口好软呀。你也看到袜子上的光了吗？",
                2=>"换好啦！花瓣裙的裙摆会跟着脚步晃。你最喜欢哪儿？",
                1=>"瑜伽装换好啦！伸个懒腰，肩膀一下就松了。你喜欢哪里？",
                _=>"还是喜欢这条玫瑰裙。你第一眼注意到的是哪里？"
            };
            float duration=Mathf.Max(entry.speakDuration,Mathf.Min(4.8f,.32f+line.Length/14f));
            controller.React(entry.action,entry.expression,duration,page==14&&string.IsNullOrEmpty(entry.group)&&
                entry.action is CompanionAction.Peace or CompanionAction.Stretch or CompanionAction.Cheer);
            if(entry.action==CompanionAction.Walk&&!controller.Moving){
                Show("这条路被挡住了，先点「点地走」换个位置吧。",true);return;
            }
            if(branch.Count==0||entry.action==CompanionAction.Walk)ClearBranch();
            if(!string.IsNullOrEmpty(entry.opens)||branch.Count>0)history.Add((entry,line));
            LoadBranch(entry);
            if(entry.action!=CompanionAction.Walk)RememberTalk(entry.buttonLabel,line);
            Show(line,false);Refresh();
        }
        public void Pet(){
            if(controller.Moving||tool!=0||Studio.Free)return;
            if(branch.Count>0){RevealLine();return;}
            ClearBranch();Refresh();
            if(QuietCare){
                controller.React(CompanionAction.None,CompanionExpression.Smile,1.7f);
                Show(Comforted?ComfortLine(taps++%3):CareSeconds>0?CareRequest():"轻一点呀，毛毯边边都被你摸热了。",false);
                return;
            }
            int j=taps++%petLines.Length;
            if(taps%4==0&&RecallScene(out var echo)){
                controller.React(CompanionAction.None,CompanionExpression.Smile,2.2f);
                Show(echo,false);return;
            }
            controller.React(petActions[j],CompanionExpression.Smile,1.4f);
            Show(Personalize(petLines[j]),false);
        }
        void OnArrival(){
            if(Observing)return;
            if(RestMode){Refresh();return;}
            controller.React(CompanionAction.Nod,CompanionExpression.Smile,2.25f);
            if(controller.CustomWalk&&!customReturn){
                Hint("到啦！可以再点一处，或点「完成」继续聊天。",false,3f);
                Show("到啦！这里的风景和刚才有点不一样呢。",false);
                Refresh();return;
            }
            if(customReturn){
                customReturn=false;Show("好啦，我回到原位了。",false);Refresh();return;
            }
            Show(Studio.Lake?(controller.AtWindow?"站在这里，水里的云也在往前走。":"又回到岸边啦，木板还暖着呢。"):Studio.Bath?(controller.AtWindow?"镜子擦干净啦，连发梢都看得清。":"好啦，香皂又放回小碟子里了。"):Studio.Kitchen?(controller.AtWindow?"这里能闻到刚烤好的面包香。":"回来啦，我们接着聊。"):Studio.Level?(controller.AtWindow?"窗边的光好暖呀。":"这里坐着正舒服。"):Studio.Bedroom?(controller.AtWindow?"从这里正好能看见镜子里的小灯。":"回来啦！床边的位置留给你。"):controller.AtWindow?data.windowLine:data.homeLine,false);Refresh();
        }
        void Show(string text,bool immediate){
            elapsed=0;Reply=text;reply=FitLine(text);busy=!immediate;caption.text=immediate?reply:"";
        }
        void Update(){
            SafeArea();Advance(Time.deltaTime,Time.unscaledDeltaTime);
            if(Input.GetKeyDown(KeyCode.Escape)){
                if(GlassSettings){ClosePreferences();return;}
                if(cleanScreen){ClearView(false);return;}
                if(WordOpen){CloseWords();return;}
                if(QuietTime){EndQuiet();return;}
                if(Traveling){BackFromTrip();return;}
                if(ActivityOverlay)CloseOverlay();
                else if(RestMode)FinishRest();
                else if(tool!=0)Panel(0);
                else if(Studio.Free){Studio.SetFree(false);Refresh();}
                else if(history.Count>0)PreviousPage();
                else Application.Quit();
            }
        }
        public void Advance(float dt)=>Advance(dt,dt);
        void Advance(float dt,float realDt){
            if(GlassSettings)return;
            if(collectedHint&&collectedUntil>0&&Time.unscaledTime>=collectedUntil){
                collectedUntil=0;collectedHint.transform.parent.gameObject.SetActive(false);
            }
            if(WordOpen){WordTick(realDt);return;}
            if(QuietTime){QuietTick(dt,realDt);return;}
            if(Traveling){UpdateTrip(dt);return;}
            TickSeasons(realDt);
            TickFurnishings(dt);
            QuiltTick(dt);
            if(ActivityOverlay){TickOverlay(dt);return;}
            if(Observing){ObserveTick(dt);TickEveningLight(dt);UpdateDeviceActions();return;}
            TickEveningLight(0);
            RestTick(dt);
            if(PomMode)PomStatus();
            if(hintTime>0 && (hintTime-=dt)<=0)Hint(WalkTip);
            if(!busy)return;
            elapsed+=dt;int n=Mathf.Min(reply.Length,(int)(elapsed*22));
            if(n!=caption.text.Length)caption.text=reply.Substring(0,n);
            if(n>=reply.Length)busy=false;
        }
    }
}
