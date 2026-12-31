using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    public partial class CompanionUI {
        public bool RestMode=>tool==7;
        RectTransform restTray;
        Button restEntry;
        CanvasGroup restControls;
        Text restHint,restDone;
        readonly Text[] poseButtons=new Text[4],moodButtons=new Text[10];
        bool leavingRest,flatRequested;
        int pending;
        int approach;
        float curtain;
        Image fadeSheet;
        bool swapping;
        int swapAtBlack;
        string blocked;


        void BuildRestMenu(){
            var entry=Pill(chat,"休息",82,46,152,58,OpenRest,PillGlass,InkMuted,25,"cloud",true);
            restEntry=entry.transform.parent.GetComponent<Button>();
            restTray=Tray("Rest",250);
            restControls=restTray.gameObject.AddComponent<CanvasGroup>();
            Shape(RectOf(restTray,"Cloud",-282,78,42,42),"C85C86",0,"cloud");
            restHint=Label(restTray,"休息一下",-46,78,415,49,25,"A43460");
            restDone=Pill(restTray,"完成",239,78,132,56,FinishRest,"AC3865","FFFFFF",24);

            string[] poses={"坐沙发","上床侧躺","平躺","站起"};
            for(int i=0;i<poses.Length;i++){
                int mode=(i+1)%4;
                poseButtons[mode]=Pill(restTray,poses[i],(i-1.5f)*156,2,148,61,()=>{
                    RequestPose(mode);
                },"FBE6ED","8B3857",25);
            }
            string[] moods={"自然","开心","害羞","惊讶","困倦","生气","大笑","眨眼","委屈","好奇"};
            for(int i=0;i<moods.Length;i++){
                int id=i;
                moodButtons[id]=Pill(restTray,moods[i],(i%5-2.5f)*103,-73,94,58,()=>{
                    if(leavingRest)return;
                    controller.SetMood(id);RefreshRest();
                },"F8EDE7","754746",23);
            }
            moodNext=Pill(restTray,"换表情",257,-73,98,58,()=>MoodPage(1-moodSet),"F6DFE9","923D60",21,"next");
            SwipePages(restTray,d=>MoodPage(1-moodSet));
            MoodPage(0);
            BuildSofaChoices();
            Pill(restTray,"安静陪伴",83,79,146,55,StartQuiet,"F6DCE5","933856",22);
            restHint.rectTransform.anchoredPosition=new Vector2(-118,78);
            restHint.rectTransform.sizeDelta=new Vector2(249,60);
            restHint.resizeTextForBestFit=true;restHint.resizeTextMinSize=18;restHint.resizeTextMaxSize=23;
            var shade=RectOf(safe,"Room fade",0,0,0,0);
            shade.anchorMin=Vector2.zero;shade.anchorMax=Vector2.one;
            fadeSheet=shade.gameObject.AddComponent<Image>();
            fadeSheet.color=C("FFEEEFFF");fadeSheet.gameObject.SetActive(false);
            restTray.gameObject.SetActive(false);
        }

        // Only the mattress counts. Walk mode still rejects the bed as an obstacle.
        bool TapMattress(Vector2 screen){
            if(tool!=0||!Studio.Bedroom||controller.CloseUp||PendingChoices>0)return false;
            var ray=controller.mainCamera.ScreenPointToRay(screen);
            var local=Quaternion.Inverse(Quaternion.Euler(0,61.64065f,0));
            var origin=local*(ray.origin-new Vector3(1.3463f,.402f,-2.0551f));
            var mattress=new Bounds(Vector3.zero,new Vector3(1.99f,.20f,1.22f));
            if(!mattress.IntersectRay(new Ray(origin,local*ray.direction)))return false;
            if(Cold){CareJob(DayTask.Recover);return true;}
            OpenRest();
            RequestPose(3);
            return true;
        }

        Text moodNext;
        int moodSet;
        void MoodPage(int group){
            moodSet=group;
            for(int i=0;i<moodButtons.Length;i++)moodButtons[i].transform.parent.gameObject.SetActive(i/5==group);
            moodNext.text=group==0?"1/2":"2/2";
        }
        void OpenRest(){
            if(controller.Moving)return;
            Panel(7);
        }

        void RestPanel(int id){
            if(id==7){
                if(restTray.gameObject.activeSelf)return;
                Studio.RestCamera=true;Studio.SetFree(true);
                flightPanel.gameObject.SetActive(true);
                ChooseCamera(false,false);
                if(controller.CloseUp)controller.ToggleView();
                controller.FaceMe();
                RevealLine();
                leavingRest=false;pending=approach=0;blocked=null;
                MoodPage(0);restControls.interactable=true;
                restTray.gameObject.SetActive(true);
            }else if(restTray.gameObject.activeSelf){
                ClearSofaCare();
                StopFlight();Studio.RestCamera=false;Studio.SetFree(false);
                SetBed(0);
                controller.SetMood(0);
                restTray.gameObject.SetActive(false);
                leavingRest=false;
            }
        }

        void MarkRestChoice(Text[] choices,int active,string selected,string normal,string inkColor){
            for(int i=0;i<choices.Length;i++){
                var item=choices[i];
                item.color=C(i==active?"FFFFFF":inkColor);
                item.transform.parent.GetComponent<PetalGraphic>().color=C(i==active?selected:normal);
            }
        }
        void RefreshRest(){
            restEntry.gameObject.SetActive(!IsStoryPage||PendingChoices>0);
            restEntry.interactable=!controller.Moving;
            if(!RestMode)return;
            MarkRestChoice(poseButtons,controller.FaceUp&&controller.RestTarget==2?3:controller.RestTarget,"B53F6B","FBE6ED","8B3857");
            MarkRestChoice(moodButtons,controller.Mood,"925378","F8EDE7","754746");
            restDone.text=leavingRest?"起身中":"完成";
            RestStatus();
        }
        void RestStatus(){
            string line=blocked??(leavingRest?"等我站稳就好啦。":
                swapping&&swapAtBlack==2?"到床边啦。":approach==2?"去床边，准备休息。":approach==1?"去沙发那边坐坐。":
                controller.RestTarget==2?(controller.Lying<.99f?"靠好枕头，慢慢躺下。":"晚安，我眯一小会儿。"):
                controller.RestTarget==1?(controller.Sitting<.99f?"我先坐一会儿。":
                    SofaHugging?(HasShawl?"裹着毯子，抱紧小枕头。":"软软的，想再抱一会儿。"):HasShawl?"肩膀暖暖的，真舒服。":"沙发好软呀。"):
                controller.Resting?"这就起来。":"想去哪里休息？");
            if(restHint.text!=line)restHint.text=line;
        }
        void RequestPose(int mode){
            if(swapping||leavingRest||controller.Moving||approach!=0)return;
            blocked=null;
            bool flat=mode==3;
            if(flat)mode=2;
            if(mode==controller.RestTarget&&(mode!=2||controller.FaceUp==flat))return;
            if(mode!=1)ClearSofaCare();
            flatRequested=flat;
            pending=mode;
            if(controller.Resting){controller.Rest(0);RefreshRest();return;}
            NextFurniture();
        }
        void BeginSwap(int kind){
            swapping=true;curtain=0;swapAtBlack=kind;
            fadeSheet.color=new Color(1,.90f,.93f,0);fadeSheet.gameObject.SetActive(true);
        }
        void NextFurniture(){
            if(leavingRest){Panel(0);return;}
            if(pending==0){RefreshRest();return;}
            if(pending==1&&controller.Furniture==1){controller.Rest(1);pending=0;RefreshRest();return;}
            if(pending==2&&controller.Furniture==3){pending=0;BeginSwap(2);return;}
            int room=pending==1?2:1;
            if(Studio.RoomId!=room||controller.AtWindow||controller.AtCustom){BeginSwap(4);return;}
            WalkToFurniture();
        }
        void WalkToFurniture(){
            int stage=pending;pending=0;
            if(!controller.Approach(stage)){blocked="前面走不通，先回原位吧。";RefreshRest();return;}
            approach=stage;RefreshRest();
        }
        public void FinishRest(){
            if(!RestMode||leavingRest||swapping)return;
            ClearSofaCare();leavingRest=true;pending=0;restControls.interactable=false;
            if(controller.Resting)controller.Rest(0);
            if(!controller.Resting&&!controller.Moving&&!swapping&&approach==0){Panel(0);return;}
            RefreshRest();
        }
        void RestTick(float dt){
            if(!RestMode)return;
            DriveCamera(dt);
            TickSofaCare(dt);
            if(swapping){
                float prev=curtain;
                curtain+=dt;
                if(prev<.23f&&curtain>=.23f){
                    if(swapAtBlack==4){
                        SetBed(0);
                        VisitRoom(pending==1?2:1);Studio.SetFree(true);CollectTopics();
                        Show(Studio.Bedroom?BedroomHello():"到客厅啦，想聊点什么？",true);
                        WalkToFurniture();
                    }else {
                        if(swapAtBlack==2)controller.SetMood(0);
                        SetBed(swapAtBlack,flatRequested);
                    }
                    RefreshRest();
                }
                fadeSheet.color=new Color(1,.90f,.93f,Mathf.SmoothStep(0,1,Mathf.Min(curtain/.21f,(.56f-curtain)/.28f)));
                if(curtain>=.56f){swapping=false;fadeSheet.gameObject.SetActive(false);}
                return;
            }
            if(approach!=0&&!controller.Moving){
                int done=approach;approach=0;
                if(!leavingRest){
                    if(done==2)BeginSwap(2);else controller.UseFurniture(1);
                }
                RefreshRest();
            }
            if(controller.ReadyToLeaveBed){BeginSwap(3);return;}
            if(!controller.Resting&&!controller.Moving&&approach==0&&!swapping&&(leavingRest||pending!=0)){
                NextFurniture();return;
            }
            RestStatus();
        }
    }
}
