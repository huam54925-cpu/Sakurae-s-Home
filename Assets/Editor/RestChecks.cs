#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.UI;
namespace PinkCompanion.EditorTools {
    static class RestChecks {
        public static void Run(CompanionUI ui,Action<int> step,Action<string> save,string prefix){
            void Click(string target){
                var btn=ui.canvas.transform.Find("Safe area/"+target).GetComponent<Button>();
                if(!btn.isActiveAndEnabled||!btn.interactable)throw new Exception("Rest UI unavailable "+target);
                btn.onClick.Invoke();
            }
            void Show(string label){
                save(prefix+"Rest"+label);
                var a=ui.controller;
                Debug.Log($"CHECK rest {prefix} {label} sit={a.Sitting} lie={a.Lying} hand={a.Bone("leftHand").position} foot={a.Bone("rightFoot").position} head={a.Bone("head").position}");
            }
            var c=ui.controller;
            int room=c.studio.RoomId;
            ui.GoPage(0);
            Click("Conversation/休息");step(16);
            Click("Rest/坐沙发");step(400);Show("Sit");
            if(c.Sitting<.99f||c.Lying>0||!c.studio.Level||c.Furniture!=1)throw new Exception("Sit "+c.transform.position);
            int hem=c.dress.sharedMesh.GetBlendShapeIndex("Rest_Hem");
            if(hem>=0&&c.dress.GetBlendShapeWeight(hem)<99)throw new Exception("Seated hem "+c.name);
            foreach(var mood in new[]{"开心","害羞","惊讶","困倦","生气","大笑","眨眼","委屈","好奇","自然"}){
                if(mood=="生气"||mood=="自然")Click("Rest/换表情");
                Click("Rest/"+mood);step(25);
                if(mood=="害羞"&&c.BlushAmount<.67f)throw new Exception("Rest blush");
                if(prefix=="")save("Mood"+mood);
            }
            Click("Rest/站起");step(102);Show("Stand");
            if(hem>=0&&c.dress.GetBlendShapeWeight(hem)>1)throw new Exception("Standing hem "+c.name);
            Click("Rest/上床侧躺");step(490);Show("Lie");
            if(ui.controller.Lying<.99f||!c.studio.Bedroom||ui.controller.Furniture!=2||ui.controller.FaceUp)throw new Exception("Lie");
            Click("Rest/站起");step(162);Show("Wake");
            Click("Rest/完成");step(62);
            if(c.Resting||ui.RestMode||c.Mood!=0||c.Furniture!=0)throw new Exception("Stand up");
            ui.Choose(3);step(440);
            if(c.AtCustom||c.Moving)throw new Exception("Bedside return");
            if(prefix==""){
                // Only click visible mattress points.
                bool reached=false;
                foreach(float offset in new[]{0f,.32f,-.32f,.5f,-.5f}){
                    var site=new Vector3(1.3463f,.46f,-2.0551f)+new Vector3(-.88f,0,-.475f)*offset;
                    var screen=c.mainCamera.WorldToScreenPoint(site);
                    if(c.mainCamera.WorldToViewportPoint(site).x<.02f)continue;
                    reached=ui.TapGround(screen)&&ui.RestMode;break;
                }
                if(!reached)throw new Exception("No exposed mattress touch point.");
                step(430);
                if(!c.studio.Bedroom||ui.controller.Furniture!=2||ui.controller.Lying<.99f||!ui.controller.FaceUp)throw new Exception("Bed from tap");
                Click("Rest/完成");step(200);
                if(c.Resting||ui.RestMode||c.Furniture!=0)throw new Exception("Finish from bed");
                Debug.Log("CHECK mattress tap and finish passed");
            }
            ui.EnterRoom(room);step(24);
        }
    }
}
#endif
