#if UNITY_EDITOR
using System;
using UnityEngine;

namespace PinkCompanion.EditorTools {
    public static partial class HouseChecks {
        // Select the same actions the player can select. Sample the actual
        // skinned mesh, including the seated correction and the spring bones.
        static void CheckSeasonClothes(CompanionUI ui,Action<int> step,Action<string> click){
            var cases=new (int room,DayTask job)[]{
                (0,DayTask.Window),(0,DayTask.Stretch),(0,DayTask.PlayPom),
                (1,DayTask.Computer),(1,DayTask.Nap),
                (2,DayTask.Television),(2,DayTask.Phone),
                (3,DayTask.Tea),(3,DayTask.Cook),(3,DayTask.Eat),(3,DayTask.Write),(3,DayTask.Chair),
                (4,DayTask.Toilet),(4,DayTask.Shower),(4,DayTask.Laundry),(4,DayTask.Wash),(4,DayTask.Mirror),
                (5,DayTask.LakeWatch),(5,DayTask.LakePhoto),(5,DayTask.WaterPlant),(5,DayTask.Swim),(5,DayTask.Wish)
            };
            ui.EnterRoom(0);ui.SetSeasonTimeForTest(0);ui.ResetWardrobeForTest();step(4);
            ui.GoPage(6);ui.Choose(0);step(5);
            Need(ui.Outfit==1,"pinned indoor style");
            ui.SetSeasonTimeForTest((CompanionUI.SeasonDuration+15));step(4);
            Need(ui.Outfit==1,"manual style takes precedence");
            ui.EnterRoom(5);step(4);
            Need(ui.Outfit==5,"summer lakeside default");
            ui.EnterRoom(0);step(4);
            Need(ui.Outfit==1,"indoor style retained");
            ui.GoPage(6);click("Conversation/跟随季节");step(4);
            Need(ui.Outfit==5,"automatic outfit restored");
            var mesh=new Mesh();
            var vertices=new System.Collections.Generic.List<Vector3>(16384);
            try{
                foreach(int suit in new[]{5,6}){
                    ui.SetSeasonTimeForTest(suit==5?(CompanionUI.SeasonDuration+15):(3*CompanionUI.SeasonDuration+15));step(4);
                    // A health comment may still be playing at this boundary.
                    // The wardrobe waits for its actual safe point, even in this test.
                    if(ui.WardrobePending&&ui.controller.IsSpeaking){
                        Need(ui.Outfit!=suit,"costume deferred during speech");
                        for(int k=0;k<180&&ui.controller.IsSpeaking;k++)step(1);
                        step(2);
                    }
                    Need(ui.Outfit==suit&&!ui.WardrobePending,"seasonal outfit "+suit+" actual "+ui.Outfit);
                    foreach(var pair in cases){
                        var job=pair.job;
                        ui.EnterRoom(pair.room);ui.ResetObservationTimeForTest();step(3);
                        Need(ui.Outfit==suit,"before "+job);
                        ui.Tools(2);ui.ObserveActivity(job);
                        float sample=job==DayTask.Swim?6.2f:job==DayTask.Wish?5.4f:
                            job==DayTask.Chair||job==DayTask.Eat||job==DayTask.Computer?4.6f:2.9f;
                        int frames=0;
                        while((ui.Activity!=job||ui.controller.activityTime<sample)&&frames<1500){
                            step(6);frames+=6;
                        }
                        Need(frames<1500,"seasonal activity did not start "+suit+" "+job);
                        var actor=ui.controller;
                        bool water=job==DayTask.Swim||job==DayTask.Shower;
                        Need(ui.Outfit==(water?4:suit),"temporary swimsuit "+job);
                        if(job==DayTask.Swim)Need(actor.InWater&&ui.Swimming,"swimming "+suit);
                        if(job==DayTask.Shower)Need(actor.OnShowerTray&&ui.ShowerRunning,"shower "+suit);
                        if(job==DayTask.Nap){
                            ui.ToggleQuilt();step(56);Need(ui.QuiltAmount>.98f,"seasonal quilt "+suit);
                        }
                        if(job==DayTask.Chair||job==DayTask.Computer||job==DayTask.Eat||
                           job==DayTask.Television||job==DayTask.Phone||job==DayTask.Toilet){
                            int hem=actor.dress.sharedMesh.GetBlendShapeIndex("Rest_Hem");
                            Need(hem>=0&&actor.dress.GetBlendShapeWeight(hem)>97,"seat correction "+suit+" "+job);
                        }
                        actor.dress.BakeMesh(mesh);mesh.GetVertices(vertices);
                        Need(vertices.Count==actor.dress.sharedMesh.vertexCount&&vertices.Count>0,"skin bake "+job);
                        foreach(var p in vertices){
                            if(!float.IsFinite(p.sqrMagnitude)||p.sqrMagnitude>25f)
                                throw new InvalidOperationException("Invalid clothing deformation "+suit+" "+job+" "+p);
                        }
                        // An automatic wardrobe change must wait while the chair
                        // or the temporary swimsuit owns the current body.
                        bool crossing=job==DayTask.Computer||job==DayTask.Shower;
                        if(crossing){
                            ui.SetSeasonTimeForTest(suit==5?(3*CompanionUI.SeasonDuration+15):(CompanionUI.SeasonDuration+15));step(4);
                            Need(ui.controller==actor&&ui.Activity==job&&ui.WardrobePending,"deferred change "+job);
                        }
                        ui.StopObservation();step(118);
                        Need(!ui.Observing&&ui.Outfit==ui.SeasonOutfit&&!ui.WardrobePending&&
                             !ui.controller.Moving&&!ui.controller.Resting&&
                             !ui.Swimming&&!ui.ShowerRunning&&!ui.controller.pom.Active,"outfit recovery "+suit+" "+job);
                        if(crossing){ui.SetSeasonTimeForTest(suit==5?(CompanionUI.SeasonDuration+15):(3*CompanionUI.SeasonDuration+15));step(4);}
                    }
                    Debug.Log($"WARDROBE seasonal {suit} {cases.Length} actions, mesh, seated hem, quilt and swimsuit recovery PASS");
                }
            }finally{
                UnityEngine.Object.DestroyImmediate(mesh);
            }
            ui.EnterRoom(0);ui.SetSeasonTimeForTest(0);ui.ResetWardrobeForTest();ui.ResetObservationTimeForTest();step(4);
        }
    }
}
#endif
