#if UNITY_EDITOR
using System;
using UnityEngine;

namespace PinkCompanion.EditorTools {
    public static class NewRoomChecks {
        static void Need(bool ok,string message){
            if(!ok)throw new InvalidOperationException("Room check failed: "+message);
        }

        public static void Run(CompanionUI ui,Action<int> step,Action<string> save){
            var actor=ui.controller;
            var studio=actor.studio;
            var floor=actor.floor;
            var cam=actor.mainCamera;
            bool previousSpeed=ui.Fast;

            void Room(int id,string label,Bounds walls,Vector3 preset){
                ui.EnterRoom(id);step(30);
                Need(studio.Level==(id==2)&&studio.Kitchen==(id==3)&&studio.Bath==(id==4)&&!studio.Bedroom,label+" room selection");
                Need(!studio.sunroom.activeSelf&&!studio.Free&&!ui.WalkMode&&!actor.Moving,label+" room state");
                Vector3 home=actor.transform.position;
                Need(new Vector2(home.x,home.z).magnitude<.01f&&floor.CanWalk(home,home,out _),label+" spawn");
                Need(floor.CanWalk(home,preset,out Vector3 goal)&&(goal-home).magnitude>.1f,label+" preset route");
                save(label+"Home");

                // Prefer the side with more camera clearance. Check against the
                // visible area between the upper buttons and the bottom controls.
                ui.Tools(2);
                float best=-1,bestAngle=45,bestScale=1;
                void Orbit(float angle,float scale){
                    studio.ResetCamera();
                    studio.Move(new Vector2(-angle/240f,0),false);
                    studio.Dolly(scale);
                    step(2);
                }
                foreach(float angle in new[]{45f,-45f}){
                    foreach(float size in new[]{1f,1.12f,1.23f}){
                        Orbit(angle,size);
                        var feet=cam.WorldToViewportPoint(home);
                        var crown=cam.WorldToViewportPoint(home+Vector3.up*1.71f);
                        if(feet.z<=0 || crown.z<=0 || feet.y<.19f || crown.y>.915f)continue;
                        float score=Mathf.Min(feet.z,crown.z)+2*(crown.y-feet.y);
                        if(score>best){best=score;bestAngle=angle;bestScale=size;}
                    }
                }
                Need(studio.Free&&best>0,label+" full-body camera framing");
                Orbit(bestAngle,bestScale);save(label+"Side");
                ui.Tools(2);step(5);

                // A point inside the wall clearance band and another past
                // each wall must both fail, even if a neighbouring room has a floor.
                foreach(var edge in new[]{Vector3.right*walls.max.x,Vector3.right*walls.min.x,
                                           Vector3.forward*walls.max.z,Vector3.forward*walls.min.z}){
                    Vector3 toward=edge.normalized;
                    Need(!actor.TryWalk(edge-toward*.04f)&&!actor.TryWalk(edge+toward*.7f)&&!actor.Moving,
                         label+" wall rejection "+edge);
                }

                ui.ToggleWalkMode();ui.SetFast(id==3);step(8);
                Need(ui.WalkMode&&cam.orthographic,label+" walk map");
                save(label+"Pick");
                // Use actual floor projection and the same tap path as gameplay.
                // The first candidate can be behind the avatar, a chair or a table.
                bool tapped=false;
                Vector3 destination=home;
                foreach(float radius in new[]{1.18f,.90f,1.48f,.63f,.42f}){
                    for(int j=0;j<32&&!tapped;j++){
                        float a=j*Mathf.PI/16;
                        var point=home+radius*new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                        point.y=floor.Height(point);
                        var viewport=cam.WorldToViewportPoint(point);
                        if(viewport.z<=0||viewport.x<.07f||viewport.x>.93f||viewport.y<.19f||viewport.y>.89f)continue;
                        Vector2 pixel=cam.WorldToScreenPoint(point);
                        if(!floor.Pick(cam,pixel,home,out var hit)||!ui.TapGround(pixel))continue;
                        Need(actor.Moving&&actor.FastWalking==(id==3)&&!ui.TapGround(pixel),label+" tap state");
                        destination=hit;tapped=true;
                    }
                    if(tapped)break;
                }
                Need(tapped,label+" visible floor tap");
                void Arrive(Vector3 target,string leg){
                    Need(actor.Moving,label+" did not start "+leg);
                    int frames=0,limit=360+Mathf.CeilToInt(Vector3.Distance(actor.transform.position,target)*130);
                    while(actor.Moving&&frames<limit){
                        step(1);frames++;
                        var here=actor.transform.position;
                        Need(floor.CanWalk(here,here,out var grounded)&&Mathf.Abs(grounded.y-here.y)<.004f,
                             label+" unsupported step "+leg+" at "+here);
                        if(leg=="custom"&&frames==39)save(label+"Route");
                    }
                    Need(!actor.Moving&&Vector3.Distance(actor.transform.position,target)<.025f,label+" missed "+leg);
                    step(15);
                }
                Arrive(destination,"custom");
                Need(actor.AtCustom&&!actor.AtWindow,label+" custom arrival");
                ui.ToggleWalkMode();step(8);save(label+"Arrived");
                Need(!ui.WalkMode&&!cam.orthographic,label+" map exit");
                ui.Choose(3);Arrive(home,"custom return");
                Need(!actor.AtCustom&&!actor.AtWindow,label+" custom return flags");
                ui.Choose(3);Arrive(goal,"preset");
                Need(actor.AtWindow&&!actor.AtCustom,label+" preset arrival");
                save(label+"Preset");
                ui.Choose(3);Arrive(home,"preset return");
                Need(!actor.AtWindow&&!actor.AtCustom,label+" preset return flags");
                Debug.Log($"CHECK {label} home={home} orbit={bestAngle} wall and outside rejected, tap={destination}, preset={goal}, both returns passed");
            }

            Room(2,"Level",studio.levelBounds,studio.levelSpot);
            Room(3,"Kitchen",studio.kitchenBounds,studio.kitchenSpot);
            Room(4,"Bath",studio.bathBounds,studio.bathSpot);
            ui.EnterRoom(0);ui.SetFast(previousSpeed);step(20);
            Need(studio.sunroom.activeSelf&&!studio.Level&&!studio.Kitchen&&!studio.Bedroom,"sunroom restore");
        }
    }
}
#endif
