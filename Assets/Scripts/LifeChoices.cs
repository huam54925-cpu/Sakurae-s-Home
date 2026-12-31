using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    public partial class CompanionUI {
        static readonly DayTask[][] localJobs={
            new[]{DayTask.Window,DayTask.Stretch},
            new[]{DayTask.Stretch,DayTask.Computer},
            new[]{DayTask.Television,DayTask.Phone},
            new[]{DayTask.Tea,DayTask.Cook,DayTask.Eat,DayTask.Write,DayTask.Chair},
            new[]{DayTask.Wash,DayTask.Mirror,DayTask.Laundry,DayTask.Shower,DayTask.Toilet,DayTask.Brush},
            new[]{DayTask.LakeWatch,DayTask.LakePhoto,DayTask.WaterPlant,DayTask.Swim,DayTask.Wish},
            new[]{DayTask.ParkRun,DayTask.ParkDash,DayTask.ParkHop,DayTask.ParkJump,DayTask.ParkPuddle,DayTask.ParkShelter}
        };
        static string JobName(DayTask job)=>job switch {
            DayTask.Sweat=>"擦汗",DayTask.Drink=>"喝温水",DayTask.Air=>"按空调遥控器",DayTask.Brush=>"刷牙",DayTask.Dry=>"吹头发",DayTask.Wipe=>"擦头发",
            DayTask.Hug=>"抱抱枕",DayTask.Wrap=>"披毯子",DayTask.Tissue=>"用手帕",DayTask.Recover=>"休养一天",
            DayTask.Wish=>"对鸟居许愿",DayTask.Window=>"看窗外",DayTask.Stretch=>"伸展",DayTask.Computer=>"台式电脑",
            DayTask.Television=>"看电视",DayTask.Phone=>"手机游戏",DayTask.Tea=>"泡茶",
            DayTask.Cook=>"做饭",DayTask.Eat=>"吃饭",DayTask.Write=>"写信",DayTask.Wash=>"洗手",
            DayTask.Mirror=>"整理头发",DayTask.Shower=>"淋浴",DayTask.Laundry=>"洗衣服",
            DayTask.Toilet=>"上厕所",DayTask.LakePhoto=>"拍湖景",DayTask.WaterPlant=>"浇花",
            DayTask.Nap=>"躺下小睡",DayTask.PlayPom=>"玩毛球",DayTask.Chair=>"拉椅子坐",DayTask.Swim=>"下水游泳",DayTask.LakeWatch=>"栈桥看湖",_=>"散步"};
        static string JobNote(DayTask job)=>job switch {
            DayTask.Wish=>"双手合起来，先在心里悄悄说一遍。",DayTask.Computer=>"拉开椅子，今天在电脑上玩一会儿。",
            DayTask.Swim=>"从栈桥边下水，沿着波纹游一圈。",
            DayTask.Chair=>"拉开椅子，靠着椅背歇一会儿。",
            DayTask.Phone=>"小兔子，再跳一朵云就到啦！",
            DayTask.Cook=>"轻轻搅一搅，别让浓汤粘锅。",
            DayTask.Eat=>"今天想吃什么呢？坐下来慢慢吃吧。",
            DayTask.Write=>"亲爱的你，今天有件小事想告诉你……",
            DayTask.Shower=>"让温水带走一整天的疲惫。",
            DayTask.Laundry=>"把手巾放进去，选个轻柔的程序。",
            DayTask.Toilet=>"稍等我一下哦。",
            DayTask.LakePhoto=>"等云飘到树梢，就按快门。",
            DayTask.WaterPlant=>"给这盆小家伙也喝一点水。",
            DayTask.LakeWatch=>"快看，鸭子把湖里的云划开了。",
            _=>"在这里待一小会儿。"};
        readonly int[] played=new int[localJobs.Length],previousJob=new int[localJobs.Length];
        DayTask PickJob(DayTask requested){
            int room=Studio.RoomId;
            var pool=localJobs[room];
            int all=(1<<pool.Length)-1;
            if(Studio.Kitchen&&!LunchDue)all&=~(1<<System.Array.IndexOf(pool,DayTask.Eat));
            int swim=System.Array.IndexOf(pool,DayTask.Swim);
            if(swim>=0&&(SeasonIndex==3||Cold))all&=~(1<<swim);
            if((played[room]&all)==all)played[room]=0;
            int index=System.Array.IndexOf(pool,requested);
            if(index<0){
                int available=all&~played[room];
                if(played[room]==0&&(available&~previousJob[room])!=0)available&=~previousJob[room];
                int n=0;
                for(int i=0;i<pool.Length;i++)
                    if((available&(1<<i))!=0&&Random.Range(0,++n)==0)index=i;
            }
            if(Cold&&pool[index]==DayTask.Swim)index=0;
            previousJob[room]=1<<index;
            played[room]|=1<<index;
            return pool[index];
        }
        RectTransform jobList;
        Text[] jobLabels;
        Text jobToggle;
        DayTask requestedNext;
        void BuildChoices(){
            jobToggle=Pill(observation,"选活动",0,-56,610,58,ToggleChoices,"AC4267","FFFFFF",23);
            jobList=Tray("Activities",254);
            menuTabs=new Text[5];
            for(int i=0;i<menuTabs.Length;i++){
                int n=i;
                menuTabs[i]=Pill(jobList,new[]{"日常","物品","地点","健康","洗漱"}[i],(i-2)*125,79,118,54,()=>ShowChoices(n));
            }
            jobList.anchoredPosition+=Vector2.up*222;
            detailTitle=Label(jobList,"",-74,79,431,54,26,"923456");
            detailBack=Pill(jobList,"回物品",226,79,155,54,()=>ShowChoices(1),"F9E8E5","8F405A",22);
            SwipePages(jobList,d=>{
                if(menuSection<5)ShowChoices(Cycle(menuSection,d,menuTabs.Length));
            });
            jobLabels=new Text[6];
            for(int i=0;i<jobLabels.Length;i++){
                int n=i;
                jobLabels[i]=Pill(jobList,"活动"+i,(i%3-1)*212,4-i/3*74,198,61,()=>ChooseSlot(n));
            }
            parkPlace=Pill(jobList,"樱风公园",212,-70,198,61,()=>ChooseSlot(6));
            CloseChoices();
        }
        void CloseChoices(){
            jobList.gameObject.SetActive(false);
            jobToggle.text="选活动";
        }
        void ToggleChoices(){
            if(jobList.gameObject.activeSelf){CloseChoices();return;}
            if(phase==Stage.Transfer||phase==Stage.Leaving||Night)return;
            ShowChoices(0);
        }
        void PickFromMenu(int n){
            var pool=localJobs[Studio.RoomId];
            CloseChoices();
            if(n>pool.Length||!Observing||phase==Stage.Transfer||phase==Stage.Leaving)return;
            if(n<pool.Length&&pool[n]==DayTask.Swim&&SeasonIndex==3){ConfirmWinterSwim();return;}
            PlayerChoice();Schedule(n<pool.Length?pool[n]:DayTask.Roam);
        }
        void Schedule(DayTask next){
            Studio.CancelDetail();
            requestedNext=next;
            ReleaseActivity();
            if(controller.Resting){
                controller.Rest(0);SetStage(Stage.Stand,"起身","等我站稳就出发。");
            }else AfterStanding();
        }
        void AfterStanding(){
            if(controller.Furniture!=0)SetBed(0);
            if(requestedNext!=DayTask.None&&requestedNext!=DayTask.Roam){
                playerJob=true;
                task=DirectJob(requestedNext)?requestedNext:PickJob(requestedNext);
                requestedNext=DayTask.None;
                ApproachTask();
            }else{
                bool walk=requestedNext==DayTask.Roam;
                requestedNext=DayTask.None;playerJob=false;
                if(!walk&&ScheduleLocked)WaitForCommand();
                else if(!walk&&RestForCare)SettleDown();
                else if(!walk&&StopReady){
                    controller.EndDayTask();task=DayTask.None;
                    SetStage(Stage.Pause,"接下来","今天的安排还没结束呢。");
                }else BeginRoam();
            }
        }
        void ReleaseActivity(){
            if(Studio.Park)ClearParkActivity();
            if(controller.pom.Active)controller.pom.DisableToy();
            EndCareAction();SwimStop();DeskStop();HomeStop();BathStop();LakeStop();
            if(remotePhone)remotePhone.gameObject.SetActive(true);
            controller.EndDayTask();
            SetDayProps(false,false);BathProps(false,0);
            ShowerChange(false);
        }
    }
}