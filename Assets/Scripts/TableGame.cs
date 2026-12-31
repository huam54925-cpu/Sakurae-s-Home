using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    public partial class CharacterCompanionController {
        internal bool AtPastime,FacingTable;
        Vector3 tableEye,tableAim;
        internal void SitForGame(bool game){
            AtPastime=true;FacingTable=game;
            if(!game)return;
            var head=Bone("head");
            var forward=Vector3.ProjectOnPlane(head.rotation*Quaternion.Inverse(bindWorld[head])*Vector3.forward,Vector3.up).normalized;
            tableAim=head.position-Vector3.up*.225f;
            tableEye=tableAim+forward*.95f+Vector3.up*.14f;
            FrameTable();
        }
        void FrameTable(){
            mainCamera.transform.SetPositionAndRotation(tableEye,Quaternion.LookRotation(tableAim-tableEye));
            mainCamera.ResetProjectionMatrix();mainCamera.fieldOfView=60;
            Shader.SetGlobalFloat("_PinkClear",.685f);
        }
    }
    public sealed class ThreeInRow {
        public static readonly int[,] Lines={{0,1,2},{3,4,5},{6,7,8},{0,3,6},{1,4,7},{2,5,8},{0,4,8},{2,4,6}};
        readonly int[] cells=new int[9];
        public int this[int i]=>cells[i];
        public int Turn{get;private set;}=1;
        public int End{get;private set;}
        public int Line{get;private set;}=-1;
        public int Wins{get;private set;}
        public int Losses{get;private set;}
        public int Streak{get;private set;}
        public int Reaction=>Streak>=3?5:Streak<=-3?8:End==1?3:End==2?6:7;
        public void Reset(){
            System.Array.Clear(cells,0,cells.Length);
            Turn=1;End=0;Line=-1;
        }
        public bool Move(int index){
            if(End!=0||index<0||index>8||cells[index]!=0)return false;
            cells[index]=Turn;
            for(int n=0;n<8;n++){
                if(cells[Lines[n,0]]!=Turn||cells[Lines[n,1]]!=Turn||cells[Lines[n,2]]!=Turn)continue;
                End=Turn;Line=n;
                if(Turn==1){Wins++;Streak=Mathf.Max(0,Streak)+1;}
                else{Losses++;Streak=Mathf.Min(0,Streak)-1;}
                return true;
            }
            if(System.Array.IndexOf(cells,0)<0){End=3;Streak=0;}
            else Turn=3-Turn;
            return true;
        }
        int Completing(int symbol){
            for(int n=0;n<8;n++){
                int count=0,free=-1;
                for(int j=0;j<3;j++){
                    int i=Lines[n,j];
                    if(cells[i]==symbol)count++;else if(cells[i]==0)free=i;
                }
                if(count==2&&free>=0)return free;
            }
            return -1;
        }
        public int Choose(){
            if(End!=0||Turn!=2)return -1;
            int win=Completing(2);
            if(win>=0)return win;
            int block=Completing(1);
            if(block>=0&&Random.value<.74f)return block;
            if(cells[4]==0&&Random.value<.6f)return 4;
            int chosen=-1,n=0;
            for(int i=0;i<9;i++)if(cells[i]==0&&Random.Range(0,++n)==0)chosen=i;
            return chosen;
        }
    }

    public partial class CompanionUI {
        public readonly ThreeInRow Match=new ThreeInRow();
        RectTransform shade,boardTray,readingTray;
        Text scoreLine,turnLine,pageHead,pageBody,folio;
        readonly PetalGraphic[] tiles=new PetalGraphic[9];
        readonly GameObject[,] markObjects=new GameObject[9,2],tokens=new GameObject[9,2];
        int savedMood,leaf;
        float replyDelay,reactFor;
        bool playing;
        public bool ActivityOverlay=>shade&&shade.gameObject.activeSelf;
        static readonly string[] Chapters={"一封慢信","厨房的小偷","借来的晴天","留在书里的花","湖心的铃","两人份的春天","夏夜借光","雨的指纹","三明治的斜边","今日失物","雪落在袖口","等下一页"};
        static readonly string[] Leaves={
            "我在湖边写了一封信，托一只蜗牛送到家门口。\n\n它说路上有很多好看的叶子。我说，没关系，你慢慢来。等信到的时候，我一定已经忘了里面写了什么，正好再惊喜一次。",
            "今天少了一颗草莓。盘子边有两滴红色的果汁，从桌角一直滴到水池。\n\n我拿着放大镜查了半个下午。喝水时看了一眼镜子，终于在自己嘴角找到了证据。",
            "我把晴天借给了楼下晒被子的奶奶。傍晚，她提着篮子来还，里面装着六个橘子。\n\n剥开第一个，满屋子都是阳光的味道。剩下的五个，我们明天带去湖边吧。",
            "去年夹进书里的那朵花，今天从书缝里掉了出来。\n\n花瓣的颜色淡了，可是我一下子想起来，那天风很大，你一手按住我的帽子，另一只手替我翻开了这一页。",
            "站在栈桥上，我盯着鸟居下的小铃铛看了很久。风从左边来，它也往左边看。\n\n我在心里说了一个愿望。回家路上，你忽然问我，明天还来吗？",
            "早上把一枝花分进两只杯子。小的放在桌上，大的留在窗边。\n\n到了傍晚，桌上那朵也朝窗边歪了头。我把两只杯子挪到一块儿，给它们让了座。",
            "夜里停了电。窗纱上落着一点小小的绿光，明一会儿，暗一会儿。\n\n我没点蜡烛，摸黑给它开了窗。等我找到拖鞋，天上的星星全亮了。",
            "雨点在湖上按了许多指纹。我也把手伸出去，接到了一颗。\n\n它沿着掌纹绕了半圈，忽然钻进袖子里。好凉！旁边那个人笑得差点把伞丢了。",
            "切三明治的时候，刀往右边偏了偏。大的那半块留给你。\n\n你接过去，掰掉一个角放回我的盘子。现在它们看着都像被小老鼠啃过了。",
            "翻衣柜时，从叠好的毛巾里掉出一片红叶。叶尖还有个小小的圆孔。\n\n对着灯一看，又看见那天傍晚的太阳，正好落在孔中央。",
            "出门前我把袖口卷了两圈。回来时发现，毛线里藏了三粒亮晶晶的雪。\n\n想拿给你看。跑到厨房，只剩一颗水珠，和一双热乎乎的手。",
            "今天只写了一行，就听见你在门外叫我。\n\n我把笔横着夹进本子里。回来要是还记得刚才想说的话，就写在下一页。要是忘了，就写我们去了哪里。"
        };
        void BuildTableGame(){
            var table=new GameObject("Tea table | Three in a row").transform;
            table.position=new Vector3(2.86f,.694f,-.135f);
            table.SetParent(Studio.level.transform,true);
            Transform Part(Transform parent,string title,Vector3 pos,Vector3 size,string color,bool disc=false){
                return BathPart(parent,title,disc?PrimitiveType.Cylinder:PrimitiveType.Cube,pos,size,color);
            }
            Part(table,"Rosewood",new Vector3(0,.009f,0),new Vector3(.381f,.018f,.381f),"CA736D");
            Part(table,"Inlay",new Vector3(0,.019f,0),new Vector3(.369f,.004f,.369f),"FFECDC");
            for(int n=-1;n<=1;n+=2){
                Part(table,"Grid",new Vector3(n*.06f,.022f,0),new Vector3(.004f,.002f,.35f),"D68C86");
                Part(table,"Grid",new Vector3(0,.022f,n*.06f),new Vector3(.35f,.002f,.004f),"D68C86");
            }
            RegisterSpot(2,table.position+Vector3.up*.027f,new Vector3(.39f,.08f,.39f),"三子棋",OpenBoard);
            shade=RectOf(safe,"Pastimes",0,0,0,0);
            shade.anchorMin=Vector2.zero;shade.anchorMax=Vector2.one;
            Shape(shade,"3514292B").raycastTarget=true;
            boardTray=Tray("Tea table",630);readingTray=Tray("Reading",573);
            boardTray.SetParent(shade,false);readingTray.SetParent(shade,false);
            Label(boardTray,"三子棋",-204,259,185,54,33,"932F55");
            scoreLine=Label(boardTray,"",91,260,399,56,24,"775477",TextAnchor.MiddleRight);
            turnLine=Label(boardTray,"",0,202,631,60,25,"9D4D51",TextAnchor.MiddleCenter);
            for(int i=0;i<9;i++){
                int k=i;
                var cell=RectOf(boardTray,"Square "+i,(i%3-1)*128,107-i/3*128,119,119);
                tiles[i]=Shape(cell,"F8E8E1",23);Click(tiles[i],()=>PlaySquare(k));
                var at=new Vector3((i%3-1)*.12f,.028f,(1-i/3)*.12f);
                for(int sym=0;sym<2;sym++){
                    var token=new GameObject(sym==0?"Cherry":"Mulberry").transform;
                    token.SetParent(table,false);token.localPosition=at;tokens[i,sym]=token.gameObject;
                    var mark=RectOf(cell,"Mark",0,0,88,88);markObjects[i,sym]=mark.gameObject;
                    if(sym==0){
                        foreach(int side in new[]{-1,1}){
                            var stick=Part(token,"X",Vector3.zero,new Vector3(.017f,.011f,.087f),"D64669");
                            stick.localRotation=Quaternion.Euler(0,45*side,0);
                            var line=RectOf(mark,"Stroke",0,0,15,88);
                            line.localRotation=Quaternion.Euler(0,0,45*side);Shape(line,"CA4063",8);
                        }
                    }else{
                        Part(token,"O",Vector3.zero,new Vector3(.084f,.006f,.084f),"7961A4",true);
                        Part(token,"Inset",Vector3.up*.006f,new Vector3(.053f,.001f,.053f),"FFECDC",true);
                        Shape(mark,"7961A4",44);Shape(RectOf(mark,"Inset",0,0,58,58),"FFFCF5",29);
                    }
                }
            }
            Pill(boardTray,"收起",-151,-258,245,68,CloseOverlay);
            Pill(boardTray,"再来一局",131,-258,281,68,NewMatch,"BC4668","FFFFFF",26);
            pageHead=Label(readingTray,"",0,222,316,67,34,"943958",TextAnchor.MiddleCenter);
            Pill(readingTray,"日记",235,222,136,58,OpenDiary,"F8DCE6","973855",24,"book");
            pageBody=Label(readingTray,"",0,13,537,323,29,"643E49");pageBody.lineSpacing=1.29f;
            pageBody.resizeTextForBestFit=true;pageBody.resizeTextMinSize=23;pageBody.resizeTextMaxSize=29;
            folio=Label(readingTray,"",0,-153,248,47,22,"AA6370",TextAnchor.MiddleCenter);
            Pill(readingTray,"上一页",-206,-226,185,62,()=>ReadLeaf(-1));
            Pill(readingTray,"合上",0,-226,185,62,CloseOverlay,"B54365","FFFFFF");
            Pill(readingTray,"下一页",206,-226,185,62,()=>ReadLeaf(1));
            SwipePages(readingTray,ReadLeaf);
            RenderBoard();shade.gameObject.SetActive(false);
        }
        void ReadLeaf(int delta){
            leaf=(leaf+delta+Leaves.Length)%Leaves.Length;
            pageHead.text=Chapters[leaf];pageBody.text=Leaves[leaf];folio.text=$"小粉的随笔    {leaf+1} / {Leaves.Length}";
        }
        public void OpenBook(){ShowPastime(false);}
        public void OpenBoard(){if(Studio.Level)ShowPastime(true);}
        void ShowPastime(bool game,bool phone=false){
            if(ActivityOverlay||Night||ChangingRoom||Traveling||TripAlbumOpen)return;
            playing=game;savedMood=controller.Mood;reactFor=0;
            if(PomMode)controller.pom.DisableToy();
            // A phone visit only needs the walking pause. Leave a stationary
            // character's ongoing care pose and expression alone.
            if(!phone||controller.Moving)controller.SitForGame(game);
            boardTray.gameObject.SetActive(game);readingTray.gameObject.SetActive(!game&&!phone);
            if(phoneTray)phoneTray.gameObject.SetActive(phone);
            shade.GetComponent<PetalGraphic>().color=C(phone?"301728B5":"3514292B");
            shade.SetAsLastSibling();shade.gameObject.SetActive(true);
            if(phone)RefreshPhone();
            else if(game){if(Match.End!=0)NewMatch();else RenderBoard();}
            else{ReadLeaf(0);controller.SetMood(9);}
        }
        public void CloseOverlay(){
            if(!ActivityOverlay)return;
            if(PhoneOpen&&TripAlbumOpen){CloseTripAlbum();return;}
            if(DiaryOpen){CloseDiary();return;}
            controller.FacingTable=controller.AtPastime=false;
            if(!PhoneOpen){
                controller.SetMood(savedMood);
                controller.Frame(Studio.lens.aspect);
            }
            shade.gameObject.SetActive(false);
            if(Activity==DayTask.PlayPom)controller.pom.EnableToy();
        }
        public void NewMatch(){
            Match.Reset();replyDelay=reactFor=0;controller.SetMood(0);RenderBoard();
        }
        public void PlaySquare(int index){
            if(!ActivityOverlay||!playing||Match.Turn!=1||!Match.Move(index))return;
            replyDelay=.55f;RenderBoard();
        }
        void TickOverlay(float dt){
            if(DiaryOpen)KeepDiaryPage();
            else if(PhoneOpen&&!TripAlbumOpen)TickPhone(dt);
            if(!playing)return;
            if(Match.End==0&&Match.Turn==2&&(replyDelay-=dt)<=0){
                Match.Move(Match.Choose());RenderBoard();
            }
            if(reactFor>0&&(reactFor-=dt)<=0)controller.SetMood(0);
        }
        void RenderBoard(){
            for(int i=0;i<9;i++){
                bool win=false;
                if(Match.Line>=0)for(int j=0;j<3;j++)win|=ThreeInRow.Lines[Match.Line,j]==i;
                tiles[i].color=C(win?"FFD28B":"F8E8E1");
                for(int m=0;m<2;m++){
                    bool on=Match[i]==m+1;
                    markObjects[i,m].SetActive(on);tokens[i,m].SetActive(on);
                }
            }
            scoreLine.text=$"你  ×  {Match.Wins}     小粉  ○  {Match.Losses}";
            if(Match.End==0){
                turnLine.text=Match.Turn==1?"轮到你啦，选一格画叉。":"让我想一想……";
                if(ActivityOverlay)controller.SetMood(Match.Turn==2?9:0);
            }else{
                controller.SetMood(Match.Reaction);reactFor=4.8f;
                turnLine.text=Match.Streak>=3?"哼，又被你抢先了！这次我要认真啦。":
                    Match.Streak<=-3?"连输好几局了……别难过，我陪你再试试。":
                    Match.End==1?"你赢啦！我竟然漏看了这一格。":Match.End==2?"我连成一条线啦！":"平局！这局谁都没让步呢。";
            }
        }
    }
}
