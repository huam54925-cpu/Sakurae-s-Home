using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    public partial class CompanionUI {
        RectTransform screenActions;
        Text deviceToggle,deviceView,restTV,deskLamp;
        bool SeatAtTV=>Observing&&!Night&&phase==Stage.Activity&&task==DayTask.Television&&controller.Sitting>.98f;
        bool SeatAtDesk=>DesktopActive&&controller.DeskSit>.985f;
        bool SeatedNow=>OnSofa||SeatAtTV||SeatAtDesk;
        bool SittingTogether=>OnSofa||SeatAtTV;
        bool ShowDeviceActions=>Observing&&!Night&&!ActivityOverlay&&!jobList.gameObject.activeSelf&&
            !Studio.Flying&&(SeatAtDesk||SeatAtTV);
        void BuildDeviceActions(){
            screenActions=RectOf(observation,"Seated",0,-56,615,62);
            Pill(screenActions,"聊聊天",-254,0,106,58,TalkInPlace,"A73B64","FFFFFF",23);
            deviceToggle=Pill(screenActions,"换节目",-147,0,95,58,ChangeProgramme,"F8E6EC","863957",22);
            deviceView=Pill(screenActions,"换机位",-46,0,95,58,ViewProgramme,"F8E6EC","863957",22);
            Pill(screenActions,"歇一歇",151,0,91,58,WindDownSeat,"F8E6EC","863957",22);
            deskLamp=Pill(screenActions,"台灯",54,0,93,58,ToggleSeatLight,"F8E6EC","863957",22);
            screenActions.gameObject.SetActive(false);
        }
        bool faceTV,cleanScreen;
        string lastProgramme;
        RectTransform restoreView;
        public void ClearView(bool clean){
            if(clean==cleanScreen||clean&&(!Observing||WordOpen||ActivityOverlay))return;
            if(clean){
                CloseChoices();
                if(!restoreView){
                    restoreView=RectOf(canvas.transform,"Clear view",0,0,0,0);
                    Pill(restoreView,"显示界面",0,0,148,60,()=>ClearView(false),"FFF8F1C9","7A4258",22);
                }
            }
            cleanScreen=clean;
            HideInterface(clean);
            restoreView.gameObject.SetActive(clean);
            if(clean)PinRestore();
        }
        void PinRestore(){
            restoreView.anchorMin=restoreView.anchorMax=new Vector2(.5f,safe.anchorMin.y);
            restoreView.anchoredPosition=new Vector2(0,60)+safe.anchoredPosition;
        }
        bool deviceLayout;
        void SeatLayout(bool seated){
            if(deviceLayout==seated)return;
            deviceLayout=seated;
            var key=(RectTransform)jobToggle.transform.parent;
            key.anchoredPosition=new Vector2(seated?255:0,-56);
            key.sizeDelta=new Vector2(seated?103:610,58);
            jobToggle.rectTransform.sizeDelta=new Vector2(key.sizeDelta.x-8,53);
            jobToggle.color=C(seated?"863957":"FFFFFF");
            key.GetComponent<PetalGraphic>().color=C(seated?"EFD3DE":"AC4267");
        }
        void UpdateDeviceActions(){
            if(!screenActions)return;
            bool visible=ShowDeviceActions;
            if(screenActions.gameObject.activeSelf!=visible)screenActions.gameObject.SetActive(visible);
            if(SeatAtTV&&TVTitle!=lastProgramme){
                lastProgramme=TVTitle;
                activityName.text="客厅  ·  "+lastProgramme;
            }else if(!SeatAtTV)lastProgramme=null;
            if(cleanScreen){
                if(!Observing||CarePromptVisible||jobList.gameObject.activeSelf)ClearView(false);
                else PinRestore();
            }
            SeatLayout(visible);
            if(!visible)return;
            deskLamp.text=SeatAtDesk?(LampOn?"关台灯":"开台灯"):(TVOn?"关电视":"看电视");
            deviceToggle.text=SeatAtDesk?(stationGame?"回画板":"玩一局"):"换节目";
            deviceView.text=SeatAtDesk?"换机位":faceTV?"看电视":"看小粉";
        }
        void ToggleSeatLight(){
            if(SeatAtDesk)ToggleLamp();
            else if(SeatAtTV){
                SetDayProps(!TVOn,false);
                activityText.text=TVOn?TVLine:"电视关了，安静坐一会儿吧。";
            }
            UpdateDeviceActions();
        }
        void TalkInPlace(){if(SeatedNow)OpenWords();}
        void ChangeProgramme(){
            if(SeatAtDesk){
                stationGame=!stationGame;
                activityText.text=stationGame?"看到那颗星星了吗？我想让小兔子够到它。":"我把刚才的画又翻出来啦。";
                controller.SetMood(stationGame?9:1);TickStation(elapsedDay);
            }else if(SeatAtTV){
                if(TVOn)TrainTV(true);else SetDayProps(true,false);
                activityText.text=TVLine;
            }
            UpdateDeviceActions();
        }
        void ViewProgramme(){
            if(SeatAtDesk)CycleStationView();
            else if(SeatAtTV){
                faceTV=!faceTV;
                if(faceTV)Studio.DayView(153,11,2.28f,.12f,.038f);
                else ResetDayView();
            }
            UpdateDeviceActions();
        }
        void ToggleRestTV(){
            if(!OnSofa)return;
            SetDayProps(!TVOn,false);
            if(Studio.Flying)ChooseCamera(false,false);
            Studio.WatchSofaScreen(TVOn);
            restTV.text=TVOn?"关电视":"看电视";
            if(TVOn)controller.SayFromSeat(TVLine,false);
        }
        void NextRestTV(){
            if(!OnSofa)return;
            if(TVOn)TrainTV(true);
            else ToggleRestTV();
            controller.SayFromSeat(TVLine,false);
        }
        void ResetRestTV(){
            Studio.WatchSofaScreen(false);
            if(TVOn&&!Observing)SetDayProps(false,false);
            if(restTV)restTV.text="看电视";
        }
    }
    public partial class CharacterCompanionController {
        float seatTalk;
        internal void SayFromSeat(string text,bool replying){
            talkAge=0;
            speak=Mathf.Clamp(.45f+text.Length*.104f,1.35f,4.6f);
            seatTalk=speak;
            emotion=replying?CompanionExpression.Smile:CompanionExpression.Curious;
            emoteTime=0;
        }
        internal void StopSeatTalk(){
            if(seatTalk>0)speak=0;
            seatTalk=0;
        }
        void SeatGlance(float dt){
            if(seatTalk<=0)return;
            seatTalk=Mathf.Max(0,seatTalk-dt);
            if(Sitting<.95f)return;
            float weight=Mathf.SmoothStep(0,1,Mathf.Min(talkAge/.42f,seatTalk/.38f));
            var head=Bone("head");
            var direction=transform.InverseTransformDirection(mainCamera.transform.position-head.position);
            float turn=Mathf.Clamp(Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg,-32,32);
            head.localRotation*=Quaternion.Euler(3*Mathf.Sin(talkAge*6)*weight,turn*weight,-4*weight);
        }
    }
}
