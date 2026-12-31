#if UNITY_EDITOR
using UnityEngine;
using System;
namespace PinkCompanion.EditorTools {
    public static partial class HouseChecks {
        static void CheckCare(CompanionUI ui,Action<int> step,Action<string> click){
            var cam=ui.controller.mainCamera;
            void View(string key){
                SaveGameView(ui,key);
            }
            ui.EnterRoom(1);step(10);
            var bedroom=ui.controller.studio.bedroom.transform;
            foreach(var old in new[]{"Part38","Part44","Part49","Part50","Part51","Part52","Part54"})
                Need(!bedroom.Find(old),"removed workbench piece "+old);
            Need(bedroom.Find("Part55")&&bedroom.Find("Part25")&&bedroom.Find("Part01")&&bedroom.Find("Part12")&&bedroom.Find("Display surface")&&!bedroom.Find("Study corner/Writing desk"),"original workstation, rolling chair and clear aisle");
            SaveGameView(ui,"WritingTable",table:true);
            var cabinet=ui.controller.studio.bedroom.transform.Find("Study corner/Rose wardrobe");
            Need(cabinet&&cabinet.Find("Blanket_01_Folded")&&cabinet.Find("ClothBag_01")&&!cabinet.Find("Linen box"),"free shelf");
            click("Conversation/休息");click("Rest/平躺");step(530);SaveGameView(ui,"RestMenu",true);
            var a=ui.controller;
            Need(a.FaceUp&&a.Lying>.99f&&ui.Outfit==1,"flat pose from rose");
            foreach(string bone in new[]{"hips","neck","head","rightHand","rightFoot","leftHand","leftFoot"})
                Debug.Log("CARE "+bone+" "+a.transform.InverseTransformPoint(a.Bone(bone).position).ToString("F4"));
            View("Flat");click("盖被子");step(75);View("Covered");
            Need(ui.QuiltAmount>.99f,"cover");
            click("Rest/上床侧躺");step(440);View("Side");
            Need(!ui.controller.FaceUp&&ui.controller.Lying>.99f,"side");
            click("Rest/完成");step(245);
            Need(!ui.RestMode&&ui.Outfit==0&&!ui.controller.Resting,"restore rose");
            var studio=a.studio;
            void WaitJob(DayTask job,float at=2.4f,int max=2400){
                for(int n=0;n<max&&(ui.Activity!=job||ui.controller.activityTime<at);n+=3)step(3);
                Need(ui.Activity==job&&ui.controller.activityTime>=at,"waiting for "+job+" got "+ui.Activity+" in "+studio.RoomId);
            }
            void Leave(){
                ui.StopObservation();step(117);
                Need(!ui.Observing&&!ui.controller.Resting,"stop care "+ui.Activity);
                ui.ResetObservationTimeForTest();
            }
            void Health(int choice){
                ui.Tools(4);click("Topic index/Visits/健康");step(5);
                if(choice>=6)click("Health/洗漱");
                click("Health/关心"+choice);
            }
            void TripButton(int i)=>click("Travel/Destinations/Itinerary/Ticket "+i+"/Go");
            ui.Tools(4);click("Topic index/音乐");click("Music/下一页");click("Music/下一页");SaveGameView(ui,"Music",true);click("Music/完成");
            var entry=ui.controller.transform.position;
            int mask=cam.cullingMask;
            ui.Tools(4);SaveGameView(ui,"Tabs",true);click("Topic index/Visits/旅行手账");step(5);SaveGameView(ui,"Tickets",true);
            Need(ui.Traveling&&!ui.InTripStage,"trip selector");
            double clock=ui.PlaySeconds;
            for(int i=0;i<5;i++){
                TripButton(i);step(15);
                Need(ui.music.Mode<0&&ui.music.Current>=12,"destination music "+i);
                Need(ui.InTripStage&&ui.TripRoute==i&&studio.RoomId==1&&cam.cullingMask==1<<27,"isolated trip "+i);
                View("Trip"+i);
                if(i==0){
                    SaveGameView(ui,"Camera",true);
                    ui.RotateTrip(-4);Need(ui.TripAngle==12,"orbit right");
                    click("Travel/Viewfinder/Controls/半身");step(4);View("Half");
                    ui.RotateTrip(4);Need(ui.TripAngle==-12,"orbit left");
                    click("Travel/Viewfinder/Controls/近景");step(4);View("Close");
                    click("Travel/Viewfinder/Controls/复位");step(3);
                    Need(ui.TripShot==0&&ui.TripAngle==0,"reset crop");
                    click("Travel/Viewfinder/Controls/拍照");step(2);Need(ui.TripAlbumOpen,"photo");
                    click("Travel album/Album header/返回");
                }
                if(i==3){
                    click("Travel/Viewfinder/Controls/无框");click("Travel/Viewfinder/Controls/换姿势");step(64);View("Wave");
                    using(new CameraPose(ui.controller))click("Travel/Viewfinder/Controls/拍照");step(2);Need(ui.TripAlbumOpen,"postcard");SaveGameView(ui,"Album",true);
                    click("Travel album/Album header/设为小粉壁纸");Need(ui.HasTripWallpaper,"phone print");
                    click("Travel album/Album header/设为小粉壁纸");Need(!ui.HasTripWallpaper,"original phone wallpaper");
                    click("Travel album/Album controls/下一张");click("Travel album/Album controls/上一张");ui.CloseTripAlbum();
                }
                click("Travel/Viewfinder/换地点");step(3);
                Need(ui.music.Current==1,"bedroom music restored");
                Need(!ui.InTripStage&&cam.cullingMask==mask&&ui.controller.studio.Bedroom,"left trip "+i);
            }
            ui.TryLocalPhoto("Source/Travel/sakura_gate.jpg");step(5);
            Need(ui.InTripStage&&ui.TripRoute==5,"local picture");View("Import");
            ui.CloseTrip();
            Need(!ui.Traveling&&ui.PlaySeconds==clock&&Vector3.Distance(entry,ui.controller.transform.position)<.001f,"home unchanged");
            Debug.Log("TRIP PASS 5 scenes, limit, 3 framings, normal photo, dated card, album, clock and camera restore");
            CheckPhone(ui,step,click);
            CheckPages(ui,step,click);
            CheckSofa(ui,step,click);
            CheckHealthPriority(ui,step,click);
            ui.EnterRoom(5);ui.SetSeasonTimeForTest(35);ui.ResetHealthForTest();step(7);ui.Advance(60.1f);step(85);
            Need(ui.Allergic&&ui.controller.BlushAmount>.5f,"pollen");View("Allergy");
            Health(4);WaitJob(DayTask.Tissue,1.8f);View("Tissue");step(142);Need(!ui.Allergic,"tissue");Leave();
            ui.EnterRoom(1);ui.SetSeasonTimeForTest(CompanionUI.SeasonDuration+10);ui.ResetHealthForTest();step(6);ui.Advance(181);step(152);
            Need(ui.Heat>=180&&ui.AirMode==0,"summer");View("Heat");
            ui.EnterRoom(2);ui.Tools(2);ui.Observe();WaitJob(DayTask.Air,1.12f);
            Need(studio.Bedroom&&ui.AirMode==0,"go to bedroom first");View("Remote");WaitJob(DayTask.Air,2.8f);
            Need(ui.AirOpening>.99f&&ui.AirMode==1,"autonomous cooling");View("Air");Leave();
            Health(2);WaitJob(DayTask.Air,2.8f);Need(ui.AirMode==0&&ui.AirOpening<.01f,"switch off");Leave();
            ui.SetSeasonTimeForTest(2*CompanionUI.SeasonDuration+152);ui.ResetHealthForTest();step(26);Need(ui.Period,"period");
            ui.Tools(4);click("Topic index/Visits/健康");step(7);SaveGameView(ui,"Health",true);click("Health/我陪你");step(15);click("Health/关心1");WaitJob(DayTask.Drink,2.63f);View("Drink");step(81);
            Need(ui.controller.Mood==1,"water smile");Leave();
            foreach(var job in new[]{DayTask.Hug,DayTask.Wrap,DayTask.Brush,DayTask.Dry,DayTask.Wipe}){
                ui.EnterRoom(job==DayTask.Hug||job==DayTask.Wrap?1:4);
                Health(job switch{DayTask.Hug=>4,DayTask.Wrap=>5,DayTask.Brush=>6,DayTask.Wipe=>7,_=>8});WaitJob(job);
                Need(ui.CarePropVisible,"prop "+job);View(job.ToString());
                if(job==DayTask.Wrap)step(122);
                Leave();
                if(job==DayTask.Wrap){
                    Need(ui.HasShawl&&ui.ShawlVisible,"shoulder blanket retained");View("Shawl");
                    click("Conversation/休息");click("Rest/坐沙发");step(74);
                    Need(ui.ShawlVisible&&ui.controller.Moving,"walking blanket");View("ShawlWalk");
                    step(424);
                    Need(ui.controller.Sitting>.99f&&ui.ShawlVisible,"shawl over sofa");View("ShawlSofa");
                    click("Rest/完成");step(244);
                    ui.EnterRoom(1);
                    for(int suit=0;suit<CompanionUI.OutfitCount;suit++){
                        int old=ui.Outfit;
                        ui.GoPage(6);ui.Choose(0);step(132);
                        Need(ui.ShawlVisible&&ui.Outfit==(old+1)%CompanionUI.OutfitCount,"rebind blanket "+suit);
                        View("ShawlSuit"+ui.Outfit);
                    }
                    ui.ResetWardrobeForTest();ui.GoPage(0);step(8);
                    Health(5);step(4);Need(!ui.HasShawl&&!ui.ShawlVisible,"remove blanket");click("Health/回去聊天");
                    Debug.Log("SHAWL PASS walking, sitting, seven outfits and removal");
                }
            }
            ui.Advance(301);step(6);Need(!ui.Period,"period end");
            ui.EnterRoom(3);
            void Eat(int id,bool cancel=false){
                ui.ObserveActivity(DayTask.Tea);click("Observe/选活动");click("Activities/物品");click("Activities/活动5");
                click("Activities/活动"+id);
                WaitJob(DayTask.Eat,cancel?2:12.75f);
            }
            Eat(0,true);Leave();Need(ui.RepeatedMeals==0,"cancel meal");
            foreach(int id in new[]{0,1}){
                for(int j=1;j<=3;j++){
                    Eat(id);Need(ui.RepeatedMeals==j,"meal count "+j);
                    if(j==3){Need(ui.controller.Mood==8&&ui.TiredOfFood,"food upset");step(21);View("Meal"+id);}
                    Leave();
                }
            }
            Eat(2);Need(!ui.TiredOfFood&&ui.controller.Mood==1,"change meal");Leave();
            string previousMeal=ui.MealName;
            foreach(int n in new[]{1,2,3,4}){
                Eat(3);
                Need(ui.MealName!=previousMeal&&ui.RepeatedMeals==0,"self choice avoids last meal "+n);
                previousMeal=ui.MealName;
                if(n==1)SaveGameView(ui,"OwnMeal",true);
                Leave();
            }
            Debug.Log("CARE MEAL PASS manual and auto selection, no automatic consecutive repeat");
            ui.EnterRoom(5);ui.SetSeasonTimeForTest(3*CompanionUI.SeasonDuration+12);step(6);
            ui.ObserveActivity(DayTask.Swim);step(51);Leave();Need(!ui.Cold,"no cold on dry land");
            ui.ObserveActivity(DayTask.LakeWatch);click("Observe/选活动");click("Activities/日常");click("Activities/活动3");
            click("Activities/活动0");WaitJob(DayTask.Swim,6);
            Need(ui.Swimming&&!ui.Cold,"in water");step(1110);Need(ui.Cold&&!ui.Swimming,"cold after swim");
            WaitJob(DayTask.Recover,2,2400);
            Need(studio.Bedroom&&ui.AirMode==2&&ui.QuiltAmount>.99f&&ui.controller.FaceUp,"autonomous recovery");
            View("Winter");SaveGameView(ui,"Recovery",true);float portion=ui.RestProgress;Leave();
            Need(ui.Cold&&ui.RestProgress>=portion,"partial rest");
            Health(3);WaitJob(DayTask.Recover,1.5f);
            Need(ui.RestProgress>portion&&ui.Cold,"resume");
            for(int i=0;i<454&&ui.Cold;i++){ui.controller.Tick(.03f);ui.Advance(.33f);}
            Need(!ui.Cold&&ui.RestProgress==0,"full day");
            step(170);Leave();
            ui.EnterRoom(5);ui.SetSeasonTimeForTest(3*CompanionUI.SeasonDuration+70);step(5);
            ui.ObserveActivity(DayTask.LakeWatch);click("Observe/选活动");click("Activities/日常");click("Activities/活动3");
            click("Activities/活动1");WaitJob(DayTask.LakeWatch,1.5f);Need(!ui.Cold,"decline winter swimming");Leave();
            ui.ObserveActivity(DayTask.Swim);WaitJob(DayTask.Swim,6);Leave();
            Need(ui.Cold,"leaving water early");
            Health(3);WaitJob(DayTask.Recover,1);click("睡到明天");step(160);
            Need(!ui.Cold&&ui.RestProgress==0,"sleep until tomorrow");Leave();
            Debug.Log("CARE full cycle PASS seasonal states, actions, meals, cold, cancel, resume, recovery");
            Debug.Log("CARE checks passed");
        }
    }
}
#endif
