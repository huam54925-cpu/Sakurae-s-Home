using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    // Evening uses the same observation activities and camera controls as daytime.
    // Only the bedtime routine itself takes over the observation state machine.
    public partial class CompanionUI {
        const float SunsetMinute=18*60, SunriseMinute=30*60, EveningRate=4.5f;
        public bool AwakeEvening=>Observing&&!Night&&!Recovering&&phase!=Stage.Leaving&&daySeconds>=DayDuration;
        float lightsOut,quickBlend,quickStartShade;
        bool bedtimeRequested,stayLate;
        DayTask eveningScreen;
        Text tonightButton,bedtimeButton,laterButton,dawnButton;
        PetalGraphic clockIcon;

        void BuildEveningActions(){
            tonightButton=Pill(timePill,"去今晚",-239,-86,160,52,StartEvening,"FFF8F0F5","724B81",22,"star");
            bedtimeButton=Pill(timePill,"去睡觉",-239,-86,160,52,SleepTonight,"FFF8F0F5","724B81",22,"cloud");
            laterButton=Pill(timePill,"晚点睡",239,-86,160,52,StayUpLater,"FFF8F0F5","9C3A61",22,"star");
            dawnButton=Pill(timePill,"睡到清晨",-239,-86,175,52,SkipTonight,"FFF8F0F5","9C3A61",22,"sun");
        }
        void SyncEveningActions(){
            scheduleButton.transform.parent.GetComponent<Button>().interactable=!Night&&!Recovering&&!ChangingRoom&&!bedtimeRequested;
            bool visible=Observing&&phase!=Stage.Leaving&&!ChangingRoom&&task!=DayTask.Recover&&
                !(flightTip&&flightTip.transform.parent.gameObject.activeSelf)&&!jobList.gameObject.activeSelf;
            void ShowAction(Text control,bool show){
                var go=control.transform.parent.gameObject;
                if(go.activeSelf!=show)go.SetActive(show);
            }
            ShowAction(tonightButton,visible&&!Night&&daySeconds<DayDuration);
            ShowAction(bedtimeButton,visible&&AwakeEvening&&eveningMinute<SunriseMinute-30);
            ShowAction(laterButton,visible&&AwakeEvening&&!stayLate&&!interruptedNight&&!bedtimeRequested&&!InBed);
            ShowAction(dawnButton,visible&&phase==Stage.Asleep);
            bedtimeButton.text=bedtimeRequested?"先不睡":"去睡觉";
            var icon=daySeconds<DayDuration?"sun":"star";
            if(clockIcon.glyph!=icon){
                clockIcon.glyph=icon;
                clockIcon.color=C(icon=="star"?"946790":"D38B60");
                clockIcon.SetVerticesDirty();
            }
        }
        void ResetEvening(){
            lightsOut=quickBlend=0;
            bedtimeRequested=stayLate=false;
            eveningScreen=DayTask.None;
        }
        void PlanEvening(){
            // Leave room for one complete visit even when entering at 20:00.
            lightsOut=Mathf.Max(eveningMinute+225,Random.value<.24f?1410:1320);
        }
        public void StartEvening(){
            if(!Observing||Night||daySeconds>=DayDuration||ChangingRoom||phase==Stage.Leaving||
               ActivityOverlay||WordOpen||task==DayTask.Recover)return;
            CloseChoices();
            ResetEvening();
            daySeconds=DayDuration;
            eveningMinute=20*60;
            PlanEvening();
            quickStartShade=nightShade;quickBlend=1;
            ApplyTime(quickStartShade);
        }
        public void StayUpLater(){
            if(!AwakeEvening||interruptedNight||stayLate||bedtimeRequested)return;
            stayLate=true;
            lightsOut=Mathf.Min(27*60,Mathf.Max(lightsOut,eveningMinute)+180);
            activityText.text="那就再待一会儿。困了再和我说吧。";
            SyncEveningActions();
        }
        public void SleepTonight(){
            if(!AwakeEvening||ChangingRoom||ActivityOverlay||WordOpen||task==DayTask.Recover)return;
            CloseChoices();
            if(bedtimeRequested){
                bedtimeRequested=false;
                lightsOut=Mathf.Max(lightsOut,eveningMinute+115);
                activityText.text="好，那就再陪你一会儿。";
            }else{
                interruptedNight=false;
                ScheduleLocked=false;SyncLock();
                bedtimeRequested=true;
                activityText.text="等我收拾好就去睡。";
                if(phase==Stage.Activity&&(task==DayTask.Computer||task==DayTask.Television))WindDownSeat();
            }
            SyncEveningActions();
        }
        public void SkipTonight(){
            // Skip normal sleep only. Never fast-forward seasons or recovery.
            if(Observing&&phase==Stage.Asleep)elapsedDay=SleepDuration;
        }

        bool TickEvening(float dt){
            if(lightsOut==0)PlanEvening();
            bool choosing=ConfirmingChoice||ScheduleLocked&&!bedtimeRequested;
            if(!choosing&&eveningMinute<SunriseMinute-60)eveningMinute=Mathf.Min(SunriseMinute-60,eveningMinute+EveningRate*dt);
            quickBlend=Mathf.Max(0,quickBlend-dt/1.3f);
            ApplyTime(Mathf.SmoothStep(NightLight(),quickStartShade,quickBlend));

            // Count a session already under way at dusk instead of queuing a repeat.
            if(phase==Stage.Activity&&(task==DayTask.Computer||task==DayTask.Television)){
                eveningScreen=task;
                if(bedtimeRequested&&elapsedDay==0)WindDownSeat();
            }
            if(choosing)return false;
            bool safe=phase==Stage.Pause||phase==Stage.Wander&&!controller.Moving||
                phase==Stage.Start&&(!playerJob||bedtimeRequested);
            if(!safe)return false;
            if(bedtimeRequested||eveningMinute>=lightsOut&&!PlayerLeads&&!(phase==Stage.Start&&manualVisit)){
                bedtimeRequested=false;
                bedtimeMinute=eveningMinute;
                CloseChoices();requestedNext=DayTask.None;
                jobToggle.transform.parent.gameObject.SetActive(false);
                SetStage(Stage.Nightfall,"准备睡觉","我把最后一盏灯留给你。");
                fadeSheet.gameObject.SetActive(true);
                fadeSheet.color=new Color(.24f,.16f,.32f,0);
                SyncEveningActions();
                return true;
            }
            // Only an explicit destination reserves time here. Camera gestures
            // and browsing leave the schedule running.
            if(Cold||PlayerLeads||eveningStay>0||manualVisit&&phase==Stage.Start||eveningMode==2)return false;
            bool first=eveningScreen==DayTask.None;
            if(!first&&lightsOut-eveningMinute<170)return false;
            bool computer=first?!QuietCare&&(Studio.Bedroom||!Studio.Level&&Random.value<.55f):
                eveningScreen==DayTask.Television;
            if(computer&&QuietCare)return false;
            eveningScreen=computer?DayTask.Computer:DayTask.Television;
            int room=computer?1:2;
            CloseChoices();
            if(Studio.RoomId==room)Schedule(eveningScreen);
            else{TravelTo(room);arrivalJob=eveningScreen;}
            return true;
        }
    }
}
