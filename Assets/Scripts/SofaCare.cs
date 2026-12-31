using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    public partial class CompanionUI {
        RectTransform sofaChoices;
        Text sofaHug,sofaWrap;
        Transform sofaPillow;
        float sofaWrapTime,sofaCareDuration;
        public bool SofaHugging=>controller.SofaHug;
        public bool SofaPillowVisible=>sofaPillow&&sofaPillow.gameObject.activeInHierarchy;
        bool OnSofa=>RestMode&&!leavingRest&&!swapping&&controller.Furniture==1&&
            controller.RestTarget==1&&controller.Sitting>.985f;
        void BuildSofaChoices(){
            sofaChoices=RectOf(restTray,"Sofa",0,169,654,69);
            Shape(RectOf(sofaChoices,"Rim",0,0,654,69),"FFFAF3F9",34);
            sofaHug=Pill(sofaChoices,"抱抱枕",-129,0,122,55,ToggleSofaPillow,"FBE6ED","8B3857",22);
            sofaWrap=Pill(sofaChoices,"披毯子",0,0,122,55,ToggleSofaShawl,"D9EEE5","31634F",22);
            Pill(sofaChoices,"聊聊天",-257,0,122,55,TalkInPlace,"A73B64","FFFFFF",23);
            restTV=Pill(sofaChoices,"看电视",129,0,122,55,ToggleRestTV,"E7E3F7","615185",22);
            Pill(sofaChoices,"换节目",257,0,122,55,NextRestTV,"E7E3F7","615185",22);
            sofaChoices.gameObject.SetActive(false);
        }
        void SetSofaPillow(bool hold){
            if(hold&&!sofaPillow)sofaPillow=PlaceItem("Pillow_01",careTools,Vector3.zero,Quaternion.identity);
            controller.SofaHug=hold;
            controller.SofaCareTime=0;
            if(sofaPillow)sofaPillow.gameObject.SetActive(hold);
            if(hold)FollowSofaPillow();
        }
        void ToggleSofaPillow(){
            if(!OnSofa)return;
            SetSofaPillow(!controller.SofaHug);
            if(controller.SofaHug)RecordActivity(DayTask.Hug);
            TickSofaCare(0);
        }
        void ToggleSofaShawl(){
            if(!OnSofa)return;
            if(!shawlSkin)MakeShawl();
            wrapped=!wrapped;controller.SofaWrap=wrapped;sofaWrapTime=0;
            if(wrapped)RecordActivity(DayTask.Wrap);
            ApplyCarePose();TickSofaCare(0);FollowShawl(0);
        }
        // Observation shares the actual pillow, shawl and pose with the rest
        // menu, but only TickCareAction commits the activity and diary entry.
        void BeginObservedSofaCare(){
            sofaCareDuration=Random.Range(10f,14f);
            if(task==DayTask.Hug){
                SetSofaPillow(true);
                return;
            }
            if(!shawlSkin)MakeShawl();
            controller.SofaWrap=true;
            controller.SofaCareTime=sofaWrapTime=0;
            FollowShawl(0);
        }
        void ClearSofaCare(){
            ResetRestTV();
            SetSofaPillow(false);
            if(controller.SofaWrap&&!wrapped&&shawlSkin)shawlSkin.enabled=false;
            controller.SofaWrap=false;
            sofaWrapTime=sofaCareDuration=0;
            sofaChoices.gameObject.SetActive(false);
        }
        void TickSofaCare(float dt){
            bool show=OnSofa;
            if(show!=sofaChoices.gameObject.activeSelf)sofaChoices.gameObject.SetActive(show);
            if(!show)return;
            sofaHug.text=controller.SofaHug?"放下抱枕":"抱抱枕";
            sofaWrap.text=wrapped?"收起毯子":"披毯子";
            sofaWrapTime+=dt;
            controller.SofaCareTime+=dt;
            FollowSofaPillow();
        }
        void FollowSofaPillow(){
            if(!SofaPillowVisible||!controller.SofaHug)return;
            float k=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.58f,controller.SofaCareTime));
            if(sofaCareDuration>0)k*=Mathf.SmoothStep(0,1,(sofaCareDuration-controller.SofaCareTime)/.45f);
            sofaPillow.localScale=Vector3.one*Mathf.Max(.0001f,k);
            var actor=controller.transform;
            sofaPillow.SetPositionAndRotation(actor.TransformPoint(controller.SofaPillowCenter),
                actor.rotation*controller.SofaPillowRotation);
        }
    }
}
