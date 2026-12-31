using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    public partial class CompanionUI {
        int menuSection;
        Text[] menuTabs;
        Text detailTitle,detailBack;
        void ChoiceDetail(string title){
            foreach(var tab in menuTabs)tab.transform.parent.gameObject.SetActive(title==null);
            detailTitle.gameObject.SetActive(title!=null);
            detailBack.transform.parent.gameObject.SetActive(title!=null);
            if(title!=null)detailTitle.text=title;
        }
        static readonly string[][] itemNames={
            new[]{"窗边明信片","玩毛球"},
            new[]{"左柜门","右柜门","抽屉","翻书","玩毛球","躺下小睡"},
            new[]{"三子棋","翻书","遥控器","手机游戏","玩毛球","小粉手机"},
            new[]{"冰箱开关","橱柜开关","拉椅坐下","坐下吃饭","玩毛球","选餐食"},
            new[]{"洗手台","镜子","洗衣机","花洒","坐便器","玩毛球"},
            new[]{"下水游泳","浇花","拍湖景","栈桥看湖","玩毛球","对鸟居许愿"}
        };
        void ShowChoices(int section){
            menuSection=section;
            ChoiceDetail(null);
            LayoutParkMenu(section);
            for(int i=0;i<menuTabs.Length;i++)MarkTab(menuTabs[i],i==section);
            if(Studio.Park&&(section==0||section==1)){ParkMenu(section);return;}
            var pool=localJobs[Studio.RoomId];
            var names=section==3||section==4?CareOptions():section==2||Studio.Park?rooms:itemNames[Studio.RoomId];
            for(int i=0;i<jobLabels.Length;i++){
                var entry=jobLabels[i];
                bool show=section==0?i<=pool.Length:section==4?i<3:i<names.Length;
                entry.transform.parent.gameObject.SetActive(show);
                if(!show)continue;
                entry.text=section==0?(i==Mathf.Min(pool.Length,5)?"散步":JobName(pool[i])):names[section==4?i+6:i];
                bool help=section==3&&i==RecommendedCare;
                entry.color=C(help?"FFFFFF":"874D55");
                entry.transform.parent.GetComponent<PetalGraphic>().color=C(help?"33806D":"F7EAE3");
                entry.transform.parent.GetComponent<Button>().interactable=section!=2||i!=Studio.RoomId;
            }
            jobList.gameObject.SetActive(true);jobToggle.text="收起";
        }
        static readonly string[] meals={"三明治","布丁","汤面"};
        void ShowMealChoices(){
            ShowChoices(1);menuSection=6;ChoiceDetail("今天想吃哪一种？");
            for(int i=0;i<jobLabels.Length;i++){
                bool show=i<=meals.Length;
                jobLabels[i].transform.parent.gameObject.SetActive(show);
                if(show)jobLabels[i].text=i==meals.Length?"让小粉选":meals[i];
            }
        }
        void ChooseSlot(int i){
            if(Night||ChangingRoom||phase==Stage.Leaving||!Observing)return;
            if(Studio.Park&&(menuSection==0||menuSection==1)){SelectParkJob(menuSection,i);return;}
            if(menuSection==0){
                int size=localJobs[Studio.RoomId].Length;
                PickFromMenu(i==5&&size>5?size:i);return;
            }
            CloseChoices();
            if(menuSection==2){PlayerChoice();ChooseDestination(i);return;}
            if(menuSection==3){CareChoice(i);return;}
            if(menuSection==5){PlayerChoice();if(i==0)Schedule(DayTask.Swim);else Schedule(DayTask.LakeWatch);return;}
            if(menuSection==4){CareChoice(i+6);return;}
            if(menuSection==6){RequestMeal(i==meals.Length?null:(MealKind?)i);return;}
            switch(itemNames[Studio.RoomId][i]){
                case "下水游泳":RequestJob(DayTask.Swim);return;
                case "对鸟居许愿":RequestJob(DayTask.Wish);return;
                case "选餐食":ShowMealChoices();return;
                case "玩毛球":Schedule(DayTask.PlayPom);return;
                case "躺下小睡":CareJob(Cold?DayTask.Recover:DayTask.Nap);return;
                case "拍湖景":RequestJob(DayTask.LakePhoto);return;
                case "小粉手机":OpenPhone();return;
                case "手机游戏":RequestJob(DayTask.Phone);return;
                case "遥控器":RequestJob(DayTask.Television);return;
                case "窗边明信片":RequestJob(DayTask.Window);return;
                case "洗手台":RequestJob(DayTask.Wash);return;
                case "镜子":RequestJob(DayTask.Mirror);return;
                case "洗衣机":RequestJob(DayTask.Laundry);return;
                case "花洒":RequestJob(DayTask.Shower);return;
                case "坐便器":RequestJob(DayTask.Toilet);return;
            }
            string title=itemNames[Studio.RoomId][i];
            foreach(var item in objects){
                if(item.title!=title||!item.Current(Studio.RoomId,out var box))continue;
                item.trigger();
                if(!ActivityOverlay&&item.target&&doors.Exists(d=>d.piece==item.target)){
                    Studio.ShowDetail(title,box);
                    var part=doors.Find(d=>d.piece==item.target);
                    activityText.text=part.open?"打开啦。再点一次就可以关上。":"轻轻合上，收拾好啦。";
                }
                return;
            }
        }
    }
    public partial class CompanionStudio {
        float inspect;
        Vector3 detailEye,detailFocus;
        internal void ShowDetail(string label,Bounds box){
            if(Flying)return;
            Vector3 dir=Bedroom?DeskLayout.BedRotation*Vector3.back:label=="冰箱开关"?Vector3.left:Vector3.forward;
            detailFocus=box.center+Vector3.up*(label=="抽屉"?.05f:.02f);
            float range=Bedroom?1.78f:label=="冰箱开关"?2.32f:1.92f;
            detailEye=detailFocus+dir*range+Vector3.up*(label=="抽屉"?.94f:.37f);
            inspect=3.6f;
        }
        internal void CancelDetail(){inspect=0;}
        void DetailView(){
            lens.transform.SetPositionAndRotation(detailEye,Quaternion.LookRotation(detailFocus-detailEye));
            lens.ResetProjectionMatrix();lens.fieldOfView=61;
            Shader.SetGlobalFloat(Clear,.17f);
        }
    }
}