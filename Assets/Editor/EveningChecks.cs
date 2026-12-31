#if UNITY_EDITOR
using System;
using UnityEngine;
namespace PinkCompanion.EditorTools {
    public static partial class HouseChecks {
        static bool checkingTV;
        // Video playback needs real player updates. Advance the simulation
        // synchronously only up to seating, then sample the actual decoder.
        static void WatchFilms(CompanionUI ui,Action<string> click){
            checkingTV=true;
            var player=UnityEngine.Object.FindAnyObjectByType<UnityEngine.Video.VideoPlayer>();
            Need(player,"TV player");
            var names=new System.Collections.Generic.HashSet<string>(CompanionUI.EveningFilms);
            var deadline=UnityEditor.EditorApplication.timeSinceStartup+85;
            int loops=0;
            bool shot=false;
            void Wrapped(UnityEngine.Video.VideoPlayer p){loops++;}
            void Check(){
                try{
                    Need(UnityEditor.EditorApplication.timeSinceStartup<deadline,"TV timeout "+ui.TVTitle);
                    if(names.Count==0){
                        click("Rest/完成");
                        player.loopPointReached-=Wrapped;
                        UnityEditor.EditorApplication.update-=Check;
                        Debug.Log("WARDROBE TEST PASS");
                        UnityEditor.EditorApplication.Exit(0);return;
                    }
                    if(!player.clip||!names.Contains(player.clip.name)||ui.TVTitle=="夕阳帆船"){
                        click("Rest/Sofa/换节目");loops=0;shot=false;return;
                    }
                    if(!player.isPrepared||!player.texture||player.frame<1)return;
                    if(!shot&&player.time>3.7){
                        Need(player.isLooping&&player.audioOutputMode==UnityEngine.Video.VideoAudioOutputMode.None,"silent looping");
                        SaveGameView(ui,"140"+player.clip.name+"Tall",false);
                        Debug.Log("EveningTest playing "+ui.TVTitle+" "+player.clip.name+" at frame "+player.frame);
                        shot=true;
                    }
                    if(shot&&loops>0){
                        Debug.Log("EveningTest loop PASS "+player.clip.name);
                        names.Remove(player.clip.name);shot=false;loops=0;
                        if(names.Count>0)click("Rest/Sofa/换节目");
                    }
                }catch(Exception e){
                    UnityEditor.EditorApplication.update-=Check;
                    Debug.LogException(e);UnityEditor.EditorApplication.Exit(3);
                }
            }
            player.loopPointReached+=Wrapped;
            UnityEditor.EditorApplication.update+=Check;
        }
        static void CheckEvening(CompanionUI ui,Action<int> step,Action<string> click){
            var studio=ui.controller.studio;
            void WaitFor(Func<bool> done,string label,int frames=1800){
                while(!done()&&frames>0){step(3);frames-=3;}
                Need(done(),label+" "+ui.Activity+" "+ui.controller.transform.position+" "+ui.ClockText);
            }
            void Shot(string key,bool overlay=true)=>SaveGameView(ui,"140"+key,overlay);
            ui.SetSeasonTimeForTest(0);ui.ResetObservationTimeForTest();
            ui.ResetHealthForTest();
            ui.EnterRoom(2);ui.GoPage(0);step(10);
            click("Conversation/休息");click("Rest/坐沙发");step(500);
            click("Rest/Sofa/抱抱枕");click("Rest/Sofa/披毯子");step(90);
            Shot("Sofa");click("Rest/Sofa/聊聊天");step(90);
            Need(ui.WordOpen&&ui.SofaPillowVisible&&ui.ShawlVisible&&ui.controller.Sitting>.99f,"sofa preserved");
            Need(ui.OpenWordKey=="#ticket/0","ticket on sofa "+ui.OpenWordKey);
            ui.ChooseWord(1);step(90);ui.CloseWords();
            click("Rest/Sofa/看电视");step(10);Need(ui.TVOn,"sofa television");
            Shot("SofaTVTall");click("Rest/Sofa/换节目");step(10);
            click("Rest/完成");step(200);Need(!ui.TVOn,"sofa television off");
            ui.EnterRoom(1);step(15);
            var room=studio.bedroom.transform;
            var chair=room.Find("Part12");var glass=room.Find("Display surface").GetComponent<Renderer>();
            var start=chair.position;
            Need(!room.Find("Study corner/Writing desk")&&chair&&!glass.enabled,"single desk");
            ui.Tools(2);step(8);Shot("FreeTall");
            click("Free camera/去书桌");
            WaitFor(()=>ui.DesktopActive&&ui.controller.activityTime>5,"station reached");
            var a=ui.controller;
            void Dump(){
                var inverse=Quaternion.Inverse(DeskLayout.BedRotation);
                foreach(var part in new[]{"head","hips","leftHand","rightHand","leftFoot","rightFoot"}){
                    var world=a.Bone(part).position;
                    Debug.Log($"EveningTest {part} room={inverse*world:F3} view={studio.lens.WorldToViewportPoint(world):F3}");
                }
            }
            Need(glass.enabled&&a.DeskSit>.99f&&Vector3.Distance(start,chair.position)>.07f,"seated in original chair");
            Vector3 atMouse=Quaternion.Inverse(DeskLayout.BedRotation)*a.Bone("rightHand").position;
            Need(Vector3.Distance(atMouse,new Vector3(2.755f,.77f,1.59f))<.044f,"reach mouse");
            Shot("Computer");Dump();Shot("ComputerTall");
            click("Observe/净屏");step(6);Shot("ClearTall");
            ui.canvas.transform.Find("Clear view/显示界面").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();step(6);
            ui.CycleStationView();step(103);Shot("Profile",false);
            ui.CycleStationView();step(103);Shot("Screen",false);
            ui.CycleStationView();step(105);
            ui.StartEvening();step(160);
            Shot("Night");Dump();
            click("Observe/Seated/台灯");step(96);Shot("LampTall");
            click("Observe/Seated/换节目");step(75);Shot("Rabbit",false);
            click("Observe/Seated/聊聊天");step(60);Need(ui.WordOpen,"desk talk");
            Need(ui.OpenWordKey=="#ticket/1","ticket at desk "+ui.OpenWordKey);
            float time=a.activityTime;
            step(120);Shot("TicketTall");
            Need(Mathf.Abs(time-a.activityTime)<.01f&&a.DeskSit>.99f,"pause through dialogue");
            ui.ChooseWord(0);ui.CloseWords();step(8);Shot("TicketDeskTall");
            Need(ui.AwakeEvening&&Shader.GetGlobalVector("_PinkScreenPoint").w>0,"night lighting");
            ui.StopObservation();step(115);
            Need(!ui.Observing&&Vector3.Distance(start,chair.position)<.001f&&!glass.enabled,"station cleanup");
            ui.EnterRoom(2);ui.GoPage(0);step(18);
            ui.Tools(2);ui.ObserveActivity(DayTask.Television);
            WaitFor(()=>ui.TVOn&&ui.controller.Sitting>.99f,"TV on");
            ui.StartEvening();step(164);Shot("TVTall");
            click("Observe/Seated/换节目");step(70);
            click("Observe/Seated/换机位");step(105);Shot("FaceTV");
            click("Observe/Seated/聊聊天");step(100);
            Need(ui.OpenWordKey=="#ticket/2"&&ui.CurrentVerse.Contains("我们家")&&ui.CurrentVerse.Contains("一朵小花"),"ticket memory "+ui.CurrentVerse);
            int entries=ui.DiaryCount;
            ui.ChooseWord(0);ui.CloseWords();step(40);
            Need(ui.DiaryCount==entries+1,"one keepsake");
            ui.StopObservation();step(200);
            Need(!ui.Observing&&!ui.TVOn,"TV exit");
            Debug.Log("EveningTest station PASS");
            var pack=Environment.GetEnvironmentVariable("PINK_TEST_PACK");
            if(!string.IsNullOrEmpty(pack))WordPackChecks.CheckExternal(pack);
            if(Environment.GetEnvironmentVariable("PINK_TEST_TV")=="1"){
                ui.ResetObservationTimeForTest();
                ui.EnterRoom(2);ui.GoPage(0);step(10);
                click("Conversation/休息");click("Rest/坐沙发");step(500);
                click("Rest/Sofa/看电视");step(10);
                WatchFilms(ui,click);
            }
        }
    }
}
#endif
