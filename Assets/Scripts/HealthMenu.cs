using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    public partial class CompanionUI {
        RectTransform careTray,careLinks;
        Text careTalk,skipRest;
        int careButtonsState=-1;
        void RefreshCareButtons(){
            int now=(Cold?1:0)+(Allergic?2:0)+AirMode*4+(care.rest>0?16:0)+SeasonIndex*32+(wrapped?128:0)+(Period?256:0)+(Heat>=180?1536:Heat>=120?1024:Heat>=60?512:0);
            if(Comforted)now+=2048;
            if(now==careButtonsState)return;
            careButtonsState=now;
            if(tool==9)AskCare();
            if(Observing&&menuSection==3&&jobList.gameObject.activeSelf)ShowChoices(3);
        }
        readonly Text[] careButtons=new Text[9];
        int healthQuestion;
        void BuildCare(){
            skipRest=Pill(safe,"睡到明天",-229,-148,189,58,()=>{
                if(Recovering){care.rest=RecoveryLength;SaveCare();}
            },"FCF3E8","9C3A61",23,"cloud",true);
            skipRest.transform.parent.gameObject.SetActive(false);
            careLinks=RectOf(indexTray,"Visits",0,-153,630,61);
            Pill(careLinks,"一起",-234,0,146,59,OpenTogether,"F8DFE8","8F355F",24,"flower");
            Pill(careLinks,"健康",-78,0,146,59,OpenHealth,"D9EEE5","31634F",25,"cloud");
            Pill(careLinks,"手机",78,0,146,59,OpenPhone,"FBE0E7","9E375F",25,"phone");
            Pill(careLinks,"旅行手账",234,0,148,59,OpenTrip,"FAE2CB","8C4A32",23,"pin");
            BuildCarePrompt();
            careTray=Tray("Health",434);
            Label(careTray,"小粉的健康手记",-167,169,260,54,27,"A43460");
            Pill(careTray,"我陪你",52,169,139,55,KeepCompany,"FAE2CB","8C4A32",23);
            Pill(careTray,"回去聊天",218,169,160,55,()=>Panel(0),"A83F69","FFFFFF",23);
            careTalk=Label(careTray,"",0,90,592,76,24,ink);careTalk.font=ReadingFont;
            careTabs[0]=Pill(careTray,"照顾",-153,15,294,54,()=>CarePage(0),size:23);
            careTabs[1]=Pill(careTray,"洗漱",153,15,294,54,()=>CarePage(1),size:23);
            SwipePages(careTray,d=>CarePage(1-careSet));
            for(int i=0;i<careButtons.Length;i++){
                int n=i;
                careButtons[i]=Pill(careTray,"关心"+i,(i%3-1)*203,i>=6?-94:-60-i/3*79,191,68,()=>CareChoice(n),
                    i==1?"D5EEE4":i==2?"E0EBFC":"F9E5E9",i==1?"326555":i==2?"415D8C":"923654",24);
            }
        }
        readonly Text[] careTabs=new Text[2];
        int careSet;
        int RecommendedCare=>Comforted?-1:Cold?3:Allergic?4:Period?1:Heat>=60&&AirMode==0?2:-1;
        void CarePage(int group){
            careSet=group;
            for(int i=0;i<2;i++)MarkTab(careTabs[i],i==group);
            for(int i=0;i<careButtons.Length;i++)
                careButtons[i].transform.parent.gameObject.SetActive(i/6==group);
        }
        string[] CareOptions()=>new[]{"还好吗", "喝温水",AirLabel,
            Cold?(care.rest>0?"继续休养":"休养一天"):"躺下小睡",Allergic?"递手帕":"抱抱枕",wrapped?"收起毯子":"披毯子","刷牙","擦头发","吹头发"};
        void OpenHealth(){
            if(controller.Moving)return;
            Panel(9);CarePage(0);healthQuestion=0;AskCare();
        }
        string HealthLine(int n){
            if(Comforted)return ComfortLine(n);
            if(Cold)return n switch{
                0=>"说话有点鼻音呢。游完泳上岸，连脚趾头都是凉的。",
                1=>care.rest>0?"上回睡到一半醒了，能把剩下的觉补完吗？":"今天想在床上休息一天。帮我开暖气、关台灯，好吗？",
                2=>"我把手缩进袖子里啦……要是有杯温水捧着就好了。",
                _=>"听，窗外的雪很安静。你坐一会儿，我就能睡着了。"};
            if(Allergic)return n switch{
                0=>"阿嚏！鼻子好痒。这次脸红真的是花粉呀。",
                1=>"刚才想闻一下花香，结果打了两个喷嚏。",
                2=>"借我用一下手帕吧，我把鼻尖擦一擦。",
                _=>"下次想隔着客厅的窗户，跟你一起看落花。"};
            if(Heat>=60)return n switch{
                0=>Heat>=180?"我真的热得有点生气了。开空调，好不好？":"今天的风也热乎乎的，你看我的刘海。",
                1=>AirMode==1?"凉风到了，再等一会儿就不冒汗啦。":"遥控器就在卧室呀。我想吹一会儿凉风。",
                2=>"用手扇了好久，手都酸啦。你也热吗？",
                _=>"帮我擦一下额头吧……还有这里，耳朵旁边。"};
            if(Period)return n switch{
                0=>"今天是生理期。肚子有点不舒服，想慢慢来。",
                1=>"想把小毯子披上，听你讲讲今天的事。",
                2=>care.water==care.season?"杯底还留着一点温度呢。谢谢你记得。":"可以给我倒点温水吗？我喜欢双手捧着杯子。",
                _=>TiredOfFood?"今天想换个口味，吃一碗热汤面吧。":"不用一直问我啦，陪我坐一会儿就很好。"};
            if(TiredOfFood)return n%2==0?"我还是喜欢"+meals[care.meal]+"的，可是连吃好几次，有一点点委屈。":"下一顿让我挑吧。想吃一碗冒着热气的汤面！";
            if(n==2&&care.cared!=0)return (care.cared&4)!=0?"还记得那次感冒吗？醒来时被子盖得好好的。":
                (care.cared&2)!=0?"上次你把温水递给我，连杯子都是暖的。":"你给我的手帕，我叠好放进小袋子了。";
            return n switch{
                0=>"今天精神很好。你呢？也记得休息一会儿呀。",
                1=>SeasonIndex switch{0=>"出门之前，我想把手帕装进小布袋。",1=>"吹过凉风，想把头发轻轻梳一梳。",2=>"今天的阳光好软，像把毯子晒暖了。",_=>"冬天的湖水太凉了，今天就在栈桥上散步吧。"},
                2=>"有空陪我一起喝杯水吗？",
                _=>"伸个懒腰，再做个深呼吸。好啦，今天想去哪儿？"};
        }
        int companionReplies;
        void KeepCompany(){
            bool first=companionReplies++%2==0;
            careTalk.text=Comforted?(first?"不用担心啦，陪我再待一会儿就好。":"想听听你的声音。今天有什么新鲜事吗？"):
                Cold?(first?"那就坐在床边吧。我睡着的时候，你也休息一会儿。":"等我醒来，再给我讲讲窗外的雪下到哪儿了。"):
                Allergic?(first?"那我们快进屋吧。隔着玻璃看花，鼻子也能歇会儿。":"你连手帕都备好了呀。那就牵着我，慢慢走。"):
                Heat>=60?(first?"快来一起坐吧。这个位置能吹到一点风。":"等凉快了，我们去厨房分一颗冰镇草莓吧。"):
                Period?(first?"那我把毯子分你一半。今天就这样待一会儿吧。":"我想靠着你听歌。轻轻的，不用说话也行。"):
                TiredOfFood?(first?"那下顿一起做吧。我来切葱，你帮我看着面。":"今天的布丁给你留着。我想先换个口味。"):
                first?"好呀。你今天过得怎么样？我也想听你说说。":"你看，连窗边的影子都挨在一起啦。";
            controller.React(first?CompanionAction.Heart:CompanionAction.Nod,CompanionExpression.Smile,2.9f);
        }
        void AskCare(){
            string line=HealthLine(healthQuestion++%4);
            bool hurt=!Comforted&&(Cold||Allergic||TiredOfFood||Period);
            if(Observing){activityText.text=line;return;}
            careTalk.text=line;
            controller.React(hurt?CompanionAction.Clasp:Heat>=60?CompanionAction.ShadeEyes:CompanionAction.Nod,
                !Comforted&&Heat>=180?CompanionExpression.Angry:hurt?CompanionExpression.Concern:CompanionExpression.Smile,2.7f);
            var options=CareOptions();
            for(int i=0;i<careButtons.Length;i++){
                var choice=careButtons[i];choice.text=options[i];
                bool primary=RecommendedCare==i;
                choice.color=C(primary?"FFFFFF":i==1?"326555":i==2?"415D8C":"923654");
                choice.transform.parent.GetComponent<PetalGraphic>().color=C(primary?"33806D":i==1?"D5EEE4":i==2?"E0EBFC":"F9E5E9");
            }
        }
        void CareChoice(int i){
            if(i==0){AskCare();return;}
            CareJob(i switch{
                1=>DayTask.Drink,2=>DayTask.Air,3=>Cold?DayTask.Recover:DayTask.Nap,
                4=>Allergic?DayTask.Tissue:DayTask.Hug,5=>DayTask.Wrap,
                6=>DayTask.Brush,7=>DayTask.Wipe,_=>DayTask.Dry});
        }
        void ConfirmWinterSwim(){
            ShowChoices(1);menuSection=5;ChoiceDetail("冬天还要游泳吗？");
            activityText.text="湖面都飘雪了……今天下水会感冒，还去游泳吗？";
            for(int i=0;i<jobLabels.Length;i++){
                jobLabels[i].transform.parent.gameObject.SetActive(i<2);
                if(i<2)jobLabels[i].text=i==0?"还是去游泳":"留在岸边";
            }
        }
    }
}
