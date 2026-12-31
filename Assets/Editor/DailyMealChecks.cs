#if UNITY_EDITOR
using System;
using UnityEngine;
using Random=UnityEngine.Random;

namespace PinkCompanion.EditorTools {
    public static partial class HouseChecks {
        static void CheckMeals(CompanionUI ui,Action<int> step,Action<string> click){
            var random=Random.state;
            var studio=ui.controller.studio;
            var wardrobe=studio.bedroom.transform.Find("Study corner/Rose wardrobe");
            Need(wardrobe&&wardrobe.Find("Folded cotton").childCount==4,"cotton stack");
            foreach(var t in wardrobe.GetComponentsInChildren<Transform>(true))
                Need(!t.name.StartsWith("Book_"),"wardrobe free of notebooks");
            foreach(var (kind,name,item) in new[]{
                (MealKind.Sandwich,"三明治","ButterToast_01/Tomato sandwich"),
                (MealKind.Pudding,"布丁","Pudding_01"),
                (MealKind.Noodles,"汤面","SoupNoodles_01")
            }){
                ui.ResetObservationTimeForTest();
                ui.EnterRoom(3);step(4);
                ui.Tools(2);ui.ObserveActivity(DayTask.Tea);
                click("Observe/选活动");click("Activities/物品");click("Activities/活动5");
                click("Activities/活动"+(int)kind);
                // Exercise both branches deterministically without a permanent
                // override of the choice made by the live activity.
                bool linger=kind!=MealKind.Noodles;
                for(int i=0;i<128;i++){
                    var state=Random.state;
                    if((Random.value<.66f)==linger){Random.state=state;break;}
                }
                for(int i=0;ui.Activity!=DayTask.Eat&&i<180;i++)step(4);
                Need(ui.Activity==DayTask.Eat&&ui.MealName==name&&ui.HomePropsActive,"meal selection "+name);
                Need((ui.DeskDuration>16)==linger,"meal duration "+name+" "+ui.DeskDuration);
                var actor=ui.controller;
                // Destroy is deferred during the batch runner's simulated frames.
                // Inactive sets from earlier meals may still be parented to this actor.
                Transform activeSet=null;
                foreach(Transform child in actor.transform)
                    if(child.name=="Daily • Eat"&&child.gameObject.activeInHierarchy)activeSet=child;
                Need(activeSet,"active dining props");
                var plate=activeSet.Find(item);
                Need(plate&&plate.gameObject.activeInHierarchy,"meal prop "+name);
                step(220);
                Need(actor.DeskSit>.999f,"meal seated "+name);
                var bite=kind==MealKind.Sandwich?plate:activeSet.Find("Porcelain spoon");
                float y=bite.position.y;
                step(122);
                if(Environment.GetEnvironmentVariable("PINK_SEASON_PREVIEW")=="1"){
                    // Reuse of a skin across many simulated actions occurs within one editor frame.
                    // Force a fresh skinning pass when rendering each meal.
                    foreach(var r in actor.GetComponentsInChildren<SkinnedMeshRenderer>()){
                        if(r.enabled){r.enabled=false;r.enabled=true;}
                    }
                    actor.Frame(studio.lens.aspect);
                    SaveSeasonView(studio.lens,"Meal"+kind);
                }
                Need(bite.position.y>y+.14f&&Vector3.Distance(bite.position,actor.Bone("head").position)<.24f,
                    "bite at mouth "+name);
                if(kind==MealKind.Sandwich){
                    foreach(var key in new[]{"rightHand","leftHand"})
                        Need(Vector3.Distance(bite.position,actor.Bone(key).position)<.22f,"sandwich grip "+key);
                }
                if(kind!=MealKind.Sandwich){
                    var hand=actor.Bone("rightHand");
                    Need(Vector3.Distance(hand.position,bite.position)<.21f&&
                        actor.Bone("leftHand").position.y<hand.position.y-.11f,"spoon grip and resting hand "+name);
                }
                step(554);
                Need(actor.Fullness>.95f,"full before standing "+name);
                if(linger)Need(actor.DeskSit>.999f,"rests after meal "+name);
                float peakStep=0;
                var hip=actor.Bone("hips");
                for(int i=0;i<500&&ui.Activity==DayTask.Eat;i++){
                    Vector3 from=hip.position;
                    step(1);
                    peakStep=Mathf.Max(peakStep,Vector3.Distance(from,hip.position));
                }
                Need(peakStep<.06f&&actor.DeskSit==0&&!ui.HomePropsActive,"smooth chair exit "+name+" "+peakStep);
                Need(Vector3.Distance(studio.kitchen.transform.Find("DiningChair").localPosition,DeskLayout.Dining)<.001f,
                    "chair tucked in "+name);
                Debug.Log($"LIFE meal {name} duration={ui.DeskDuration:F1}s maxHipStep={peakStep:F4}m");
                ui.StopObservation();step(12);
            }
            Random.state=random;
            ui.ResetObservationTimeForTest();ui.EnterRoom(0);step(6);
            Debug.Log("LIFE three meals, bite poses, rest, chair return and cotton shelf PASS");
        }
    }
}
#endif
