#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace PinkCompanion.EditorTools {
    public static partial class HouseChecks {
        static void CheckTable(CompanionUI ui,Action<int> step,Action<string> click){
            var game=new ThreeInRow();
            for(int i=0;i<3;i++){
                game.Reset();
                foreach(int pos in new[]{0,4,1,5,2})Need(game.Move(pos),"legal cell");
                Need(game.End==1&&!game.Move(8)&&game.Line==0,"finish");
            }
            Need(game.Reaction==5,"winning streak");
            for(int i=0;i<3;i++){
                game.Reset();
                foreach(int pos in new[]{0,4,1,3,8,5})Need(game.Move(pos),"reply");
                Need(game.End==2,"loss");
            }
            Need(game.Reaction==8,"losing streak");
            game.Reset();foreach(int pos in new[]{0,1,2,4,3,5,7,6,8})game.Move(pos);
            Need(game.End==3&&game.Streak==0,"draw");
            ui.EnterRoom(2);step(12);ui.Tools(2);
            click("Free camera/三子棋");Need(ui.ActivityOverlay,"table menu");
            var faceAt=ui.controller.mainCamera.WorldToViewportPoint(ui.controller.Bone("head").position);
            Need(faceAt.y>.57f&&faceAt.y<.9f&&faceAt.x>.3f&&faceAt.x<.7f,"board framing "+faceAt);
            ui.PlaySquare(4);ui.PlaySquare(5);Need(ui.Match[4]==1&&ui.Match[5]==0,"turn lock");
            step(43);Need(ui.Match.Turn==1&&ui.Match[4]==1,"computer reply");
            ui.CloseOverlay();ui.OpenBook();Need(ui.ActivityOverlay,"reading");ui.CloseOverlay();
            var lens=ui.controller.mainCamera;
            var savedViewport=lens.pixelRect;lens.pixelRect=ui.canvas.pixelRect;
            var center=new Vector3(2.86f,.71f,-.135f);
            var eye=center+new Vector3(0,.72f,.45f);
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(center-eye));
            lens.ResetProjectionMatrix();lens.fieldOfView=54;Shader.SetGlobalFloat("_PinkClear",.06f);
            Canvas.ForceUpdateCanvases();ui.UpdateHints();
            Debug.Log($"LIFE visible items={ui.VisibleItems} canvas={ui.canvas.pixelRect} screen={Screen.width}/{Screen.height}");
            Need(ui.VisibleItems>0,"visible buttons");
            Need(ui.TapGround(lens.WorldToScreenPoint(center))&&ui.ActivityOverlay,"table surface tap");ui.CloseOverlay();
            click("物品提示");ui.UpdateHints();Need(ui.VisibleItems==0,"hide item labels");click("物品提示");
            lens.pixelRect=savedViewport;lens.aspect=720f/1280;
            ui.Tools(2);ui.EnterRoom(0);step(8);
            Need(ui.ObjectCount>=30,"inventory");
            Debug.Log("LIFE 3x3 board, streaks, reading PASS");
        }
        static void CheckMenu(CompanionUI ui,Action<int> step,Action<string> click){
            var studio=ui.controller.studio;
            void Choose(string tab,int k){
                click("Observe/选活动");click("Activities/"+tab);click("Activities/活动"+k);
            }
            ui.EnterRoom(3);step(12);
            ui.Tools(2);ui.ObserveActivity(DayTask.Tea);
            var fridge=studio.kitchen.transform.Find("FridgeHinge");
            var cupboard=studio.kitchen.transform.Find("CupboardHinge");
            Choose("物品",0);step(51);Need(Quaternion.Angle(Quaternion.identity,fridge.localRotation)>90,"open fridge");
            Choose("物品",0);step(38);Need(Quaternion.Angle(Quaternion.identity,fridge.localRotation)<1,"close fridge");
            Choose("物品",1);step(46);Need(Quaternion.Angle(Quaternion.identity,cupboard.localRotation)>90,"open cabinet");
            Choose("物品",1);step(30);
            Choose("地点",2);step(59);Need(studio.Level&&ui.Observing,"visit lounge");
            Choose("物品",0);Need(ui.ActivityOverlay,"board in observation");ui.CloseOverlay();
            Choose("物品",1);Need(ui.ActivityOverlay,"book in observation");ui.CloseOverlay();
            Choose("物品",4);step(78);Need(ui.PomMode&&ui.controller.pom.Active,"observation pom");
            Choose("地点",1);step(67);Need(studio.Bedroom&&!ui.controller.pom.Active,"bedroom transfer");
            var closet=studio.bedroom.transform.Find("Study corner/Rose wardrobe");
            var drawer=closet.Find("Drawer");var left=closet.Find("Wardrobe left");
            Choose("物品",0);step(49);Need(Mathf.Abs(left.localPosition.x)<.04f,"wardrobe");
            Choose("物品",2);step(45);Need(drawer.localPosition.z<-.3f,"drawer");
            Choose("物品",5);int count=0;
            while(ui.Activity!=DayTask.Nap&&count++<210)step(5);
            Need(ui.Activity==DayTask.Nap&&ui.controller.Lying>.99f,"day nap");
            step(3);click("盖被子");step(57);Need(ui.QuiltAmount>.98f,"nap quilt");
            Choose("日常",1);step(130);Need(ui.QuiltAmount==0&&!ui.controller.Resting,"nap to work");
            ui.StopObservation();step(104);
            ui.EnterRoom(0);step(16);
            Debug.Log("LIFE items menu, doors, toy, travel, nap, quilt and interruption PASS");
        }
        static void CheckLife(CompanionUI ui,Action<int> step,Action<string> click){
            var studio=ui.controller.studio;
            var cam=studio.lens;
            ui.ResetHealthForTest();ui.SetSeasonTimeForTest(0);ui.ResetWardrobeForTest();ui.ResetObservationTimeForTest();
            UnityEngine.Random.InitState(6409);
            bool gpu=SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null;
            Need(ui.items.Length==45&&ui.items.All(x=>x)&&ui.trainClip&&ui.trainClip.length>7&&ui.trainClip.width==1280,"asset inventory");
            int indoor=ui.Outfit;
            CheckTable(ui,step,click);
            CheckMenu(ui,step,click);
            ui.EnterRoom(5);step(30);
            Need(studio.Lake&&ui.Outfit==ui.SeasonOutfit&&ui.Pages==20&&ui.Answer(3)=="去栈桥尽头","lake entry");
            Need(ui.controller.floor.CanWalk(Vector3.zero,CompanionStudio.LakeSpot,out _)&&
                !ui.controller.floor.CanWalk(Vector3.zero,new Vector3(1,0,-4),out _)&&
                !ui.controller.floor.CanWalk(Vector3.zero,new Vector3(-2.3f,0,-.85f),out _),"dock water and furniture");
            ui.GoPage(6);ui.Choose(0);step(20);Need(ui.Outfit==(ui.SeasonOutfit+1)%7,"lake manual choice");
            ui.EnterRoom(2);step(16);Need(ui.Outfit==indoor,"home closet");
            ui.EnterRoom(5);step(15);Need(ui.Outfit==(ui.SeasonOutfit+1)%7,"lake closet");
            for(int i=0;i<7&&ui.Outfit!=4;i++){ui.GoPage(6);ui.Choose(0);step(9);}
            ui.GoPage(0);Need(ui.Outfit==4,"lake cycle");
            ui.Choose(3);step(768);
            Need(ui.controller.AtWindow&&Vector3.Distance(ui.controller.transform.position,CompanionStudio.LakeSpot)<.02f,"lake walk");
            ui.Choose(3);step(770);
            Need(!ui.controller.AtWindow&&ui.controller.transform.position.magnitude<.01f,"lake return");
            Debug.Log("LIFE lake default, two wardrobes, dock and water PASS");
            ui.Tools(2);
            var spot=new Vector3(-4,-1.568f,-5.5f);
            cam.transform.SetPositionAndRotation(spot+new Vector3(0,1.94f,1.7f),Quaternion.LookRotation(new Vector3(0,-1.94f,-1.7f)));
            cam.ResetProjectionMatrix();int before=ui.RippleCount;
            Need(ui.TapGround(cam.WorldToScreenPoint(spot))&&ui.RippleCount>before,"tap ripple");
            ui.ObserveActivity(DayTask.LakeWatch);step(20);
            click("View mode/自由移动");step(1);
            var start=cam.transform.position;
            studio.Travel(new Vector3(1.3f,.26f,1.7f));
            studio.Move(new Vector2(.12f,-.075f),false);
            studio.Move(new Vector2(.03f,.07f),true);
            studio.Dolly(.87f);step(3);
            var detached=cam.transform.position;
            Need(studio.Flying&&Vector3.Distance(start,detached)>1,"free travel");
            step(500);
            Need(ui.controller.Moving&&Vector3.Distance(detached,cam.transform.position)<.001f,"camera independent of walking");
            click("View mode/跟随小粉");step(90);
            Need(!studio.Flying&&Vector3.Distance(detached,cam.transform.position)>1,"follow restore");
            ui.StopObservation();step(12);
            Debug.Log("LIFE free flight and follow PASS");
            ui.EnterRoom(4);step(10);ui.Tools(4);
            Need(ui.Pages==20,"bathroom topic count");
            click("Topic index/在这里");click("Topic index/悄悄话");ui.Choose(0);step(65);
            Need(ui.controller.BlushAmount>.8f&&ui.PendingChoices==3,"shy dialogue");
            ui.Choose(1);ui.Choose(2);step(75);
            Need(ui.PendingChoices==0&&ui.controller.BlushAmount>.8f,"shy ending");
            step(325);Need(ui.controller.BlushAmount<.01f,"blush released");
            Debug.Log("LIFE 20 bathroom topics, blush, branch and return PASS");
            var cases=new (int room,DayTask job)[]{
                (4,DayTask.Toilet),(4,DayTask.Shower),(4,DayTask.Laundry),(4,DayTask.Wash),(4,DayTask.Mirror),
                (2,DayTask.Television),(2,DayTask.Phone),(1,DayTask.Computer),(3,DayTask.Chair),(5,DayTask.Swim),
                (3,DayTask.Cook),(3,DayTask.Eat),(3,DayTask.Write),(3,DayTask.Tea),
                (5,DayTask.WaterPlant),(5,DayTask.LakePhoto),(5,DayTask.LakeWatch),(5,DayTask.Wish),
                (0,DayTask.Window),(1,DayTask.Stretch)
            };
            void CheckFloor(){
                var a=ui.controller;var p=a.transform.position;
                if(ui.Swimming){
                    Need(studio.Lake&&p.x>=-7.08f&&p.x<=-.40f&&p.y> -2.92f&&p.y<.02f&&p.z>=-6.98f&&p.z<=-4.42f,"ladder or course "+p);
                    if(a.activityTime>5&&a.activityTime<19)Need(a.InWater,"afloat "+a.activityTime);
                    return;
                }
                if(a.OnShowerTray){Need(Vector3.Distance(p,CharacterCompanionController.ShowerTray)<.008f,"shower placement");return;}
                if(a.Furniture==2){Need(Vector3.Distance(p,CharacterCompanionController.BedCentre)<.01f,"bed placement");return;}
                Need(float.IsFinite(p.x)&&a.floor.CanWalk(p,p,out _),"floor "+studio.RoomId+" "+ui.Activity+" "+p);
            }
            void Exit(){
                click("Observe/结束观察");step(115);
                var who=ui.controller;
                Need(!ui.Observing&&!who.Moving&&!who.Resting&&!studio.Free&&!who.OnShowerTray&&
                    !ui.Swimming&&!who.InWater&&who.DeskSit==0&&!ui.TVOn&&!ui.MakingTea&&!ui.WaterOn&&!ui.ShowerRunning&&!ui.WasherRunning&&!ui.HomePropsActive&&!ui.LakePropActive,"cleanup");
                Need(ui.Outfit==(studio.Lake?4:indoor),"restored outfit "+ui.Outfit);
                CheckFloor();
            }
            foreach(var entry in cases){
                var job=entry.job;
                ui.ResetObservationTimeForTest();ui.EnterRoom(entry.room);step(12);
                ui.Tools(2);ui.ObserveActivity(job);
                int frames=0;
                while((ui.Activity!=job||ui.controller.activityTime<(job==DayTask.Swim?6f:job==DayTask.Eat||job==DayTask.Chair||job==DayTask.Computer?4.5f:2.8f))&&frames<1500){
                    step(6);frames+=6;CheckFloor();
                }
                var a=ui.controller;
                Need(frames<1500,"timeout "+job+" saw "+ui.Activity);
                var p=cam.WorldToViewportPoint(a.Bone("head").position);
                Debug.Log($"LIFE activity {job} room={studio.RoomId} suit={ui.Outfit} at={a.transform.position:F3} head={p:F3}");
                Need(p.z>0&&p.x>.04f&&p.x<.96f&&p.y>.16f&&p.y<.974f,"camera "+job+" "+p);
                if(job==DayTask.Swim){
                    var head=a.Bone("head").position;
                    Need(ui.Swimming&&a.InWater&&head.y>-1.54f&&head.y<-1.07f&&head.x<-1.7f,"swim and water "+head+" ripples="+ui.RippleCount);
                }
                if(job==DayTask.Chair||job==DayTask.Computer||job==DayTask.Eat)
                    Need(a.DeskSit>.99f&&a.Sitting>.99f,"chair "+job);
                if(job==DayTask.Toilet)Need(a.ToiletSit>.98f&&a.NervousAmount>.6f&&ui.Outfit==indoor,"ordinary seated pose");
                if(job==DayTask.Shower)Need(a.OnShowerTray&&ui.ShowerRunning&&ui.Outfit==4,"shower");
                if(job==DayTask.Laundry){step(165);Need(ui.WasherRunning,"wash cycle");}
                if(job==DayTask.Television){
                    var tv=cam.WorldToViewportPoint(new Vector3(2.325f,1.355f,-2.06f));
                    Need(ui.TVOn&&a.Sitting>.98f&&tv.z>0&&tv.x>.03f&&tv.x<.97f&&tv.y>.14f&&tv.y<.96f,"TV "+tv);
                }
                if(job==DayTask.Wash){Need(!ui.WaterOn,"tap off during lather");step(81);Need(ui.WaterOn,"tap on during rinse");}
                if(job==DayTask.Tea)Need(ui.MakingTea,"tea");
                if(job==DayTask.Phone||job==DayTask.Computer||job==DayTask.Write||job==DayTask.Cook||job==DayTask.Eat)
                    Need(ui.HomePropsActive,"missing "+job);
                if(job==DayTask.WaterPlant||job==DayTask.LakePhoto)Need(ui.LakePropActive,"lake hand props");
                if(gpu)CheckRoom(cam,"Life "+job);
                if(job!=DayTask.Shower&&job!=DayTask.Toilet){
                    for(int j=0;j<600&&ui.Activity==job;j++){step(5);CheckFloor();}
                    Need(ui.Activity!=job,"completion "+job);
                    if(job==DayTask.Eat){step(90);Need(a.Fullness>.95f,"finished dinner");}
                }
                Exit();
            }
            ui.EnterRoom(5);step(12);ui.Tools(2);ui.ObserveActivity(DayTask.Swim);
            int guardSwim=0;
            while(!ui.controller.InWater&&guardSwim++<242)step(6);
            Need(ui.controller.InWater&&ui.Swimming,"in water before cancel");
            Exit();Need(ui.controller.transform.position.y>-.01f&&ui.controller.transform.position.x>-.56f,"swim cancel on pier");
            ui.EnterRoom(3);step(20);
            var bowl=new Vector3(.456f,.976f,-.805f);
            Need(ui.TapGround(cam.WorldToScreenPoint(bowl))&&ui.Observing,"tap bowl");
            step(340);Need(ui.Activity==DayTask.Cook,"cook from bowl "+ui.Activity);Exit();
            // Separate blush from sustained attention from spring allergy blush.
            ui.SetSeasonTimeForTest(0);ui.ResetHealthForTest();
            ui.EnterRoom(4);step(12);
            ui.Tools(2);click("Free camera/观察模式");
            // These are consecutive manual commands in one room. In auto
            // mode the next destination is allowed as soon as the shower ends.
            click("Observe/日程锁");Need(ui.ScheduleLocked,"manual bathroom sequence");
            click("Observe/选活动");click("Activities/活动3");
            step(345);Need(ui.ShowerRunning,"menu selection");
            step(585);Need(ui.ShowerRunning,"extended shower");step(920);Need(!ui.ShowerRunning&&ui.Outfit==indoor,"finished shower");
            click("Observe/选活动");click("Activities/活动4");
            int waited=0;
            while(ui.controller.ToiletSit<.98f&&waited++<240)step(5);
            Need(ui.controller.ToiletSit>.97f,"toilet approach "+ui.Activity);
            step(270);
            Debug.Log($"LIFE gaze t={ui.controller.GazeSeconds} blush={ui.controller.BlushAmount} eyes={ui.controller.EyeAngles}");
            Need(ui.controller.GazeShy>.45f&&ui.controller.BlushAmount>.3f&&ui.controller.EyeAngles.magnitude>.3f,"sustained attention");
            studio.Move(new Vector2(.34f,0),true);step(353);
            Need(ui.controller.GazeShy<.05f&&ui.controller.BlushAmount<.2f,"shy fades");
            waited=0;
            while(ui.controller.Furniture!=0&&waited++<280)step(5);
            Need(ui.controller.ToiletSit==0&&ui.controller.Furniture==0,"stood up "+ui.Activity+" "+ui.controller.activityTime);
            Exit();
            ui.ResetObservationTimeForTest();ui.EnterRoom(3);step(9);
            studio.SetLight(0,1.21f);studio.SetLight(1,-.29f);
            var prior=Shader.GetGlobalVector("_PinkLight");
            ui.Tools(2);click("Free camera/观察模式");
            var jobs=new HashSet<DayTask>();
            var locations=new HashSet<int>();
            int elapsed=0,sleep=0,night=-1,evening=-1;
            while(elapsed<20000&&(night<0||ui.Night)){
                step(4);elapsed+=4;CheckFloor();
                if(!ui.Night&&night<0){
                    if(ui.AwakeEvening&&evening<0)evening=elapsed;
                    locations.Add(studio.RoomId);
                    if(ui.Activity!=DayTask.None&&ui.Activity!=DayTask.Roam)jobs.Add(ui.Activity);
                }else if(night<0)night=elapsed;
                if(ui.Activity==DayTask.Sleep){
                    Need(studio.Bedroom&&ui.controller.Lying>.98f,"lie down on bed");
                    if(sleep==60&&gpu)CheckRoom(cam,"Night");
                    if(sleep==80||sleep==300)ui.ToggleQuilt();
                    if(sleep==196)Need(ui.QuiltAmount>.98f,"tuck in");
                    if(sleep==416)Need(ui.QuiltAmount<.01f,"uncover");
                    sleep+=4;
                }
            }
            Debug.Log($"LIFE cycle elapsed={elapsed/60f:F3}s bedtime={night/60f:F3}s sleep={sleep/60f:F3}s rooms={locations.Count} roams={ui.Roams} jobs={string.Join(",",jobs)}");
            Need(Math.Abs(evening-7200)<=5&&night>=evening+3180&&night<17000,"awake evening before bed");
            Need(Math.Abs(sleep-1800)<=5&&!ui.Night&&ui.DaySeconds<.1f,"clock");
            // Direct transitions to a scheduled activity no longer require a
            // detour around the room first. Count meaningful activities.
            Need(jobs.Count>=3&&locations.Count>=2&&ui.Visits>=2,"varied automatic day");
            step(100);Exit();
            Need(Vector4.Distance(prior,Shader.GetGlobalVector("_PinkLight"))<.0001f&&Math.Abs(studio.Warmth+.29f)<.001f,"light restore");
            step(240);Need(!ui.Night&&ui.Activity==DayTask.None,"normal mode");
            ui.EnterRoom(5);step(12);
            ui.Tools(2);ui.ObserveActivity(DayTask.LakePhoto);step(30);
            click("View mode/自由移动");
            int guard=0;
            while(ui.Activity!=DayTask.Sleep&&guard++<3000)step(6);
            Need(ui.Activity==DayTask.Sleep&&studio.Flying&&studio.Bedroom,"night preserves flight");
            step(60);ui.ToggleQuilt();step(57);Need(ui.QuiltAmount>.98f,"night quilt");Exit();Need(ui.QuiltAmount<.01f,"remove quilt");
            Need(!studio.Flying&&Vector4.Distance(prior,Shader.GetGlobalVector("_PinkLight"))<.0001f,"stop asleep");
            Debug.Log("LIFE tap prop, sleep interruption, camera retention and lighting PASS");
            studio.ResetLight();ui.EnterRoom(0);step(10);
            ui.SetSeasonTimeForTest(0);ui.ResetHealthForTest();
            CheckMeals(ui,step,click);
            CheckSeasonFlow(ui,step,click);
            Debug.Log("LIFE OBSERVATION PASS");
        }
    }
}
#endif