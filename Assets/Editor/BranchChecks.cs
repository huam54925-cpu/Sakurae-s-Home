#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace PinkCompanion.EditorTools {
    public static partial class HouseChecks {
        static void CheckBranch(CompanionUI ui,Action<int> step,Action<string> click){
            var studio=ui.controller.studio;
            void Wait(Func<bool> ok,string why,int seconds=35){
                for(int i=0;i<seconds*10&&!ok();i++)step(6);
                Need(ok(),why+" at "+ui.ClockText+" room "+studio.RoomId+" "+ui.Activity);
            }
            void End(){
                ui.StopObservation();Wait(()=>!ui.Observing,"exit");
                step(20);ui.SetSeasonTimeForTest(0);ui.ResetHealthForTest();ui.ResetObservationTimeForTest();
            }
            void Snap(string id){
                foreach(var label in ui.canvas.GetComponentsInChildren<UnityEngine.UI.Text>())label.SetAllDirty();
                SaveGameView(ui,"Sakura"+id,true);
            }
            void Pref(string label)=>click("Preferences/Options/"+label);
            void Room(int id){
                click("Observe/选活动");click("Activities/地点");
                click(id==6?"Activities/樱风公园":"Activities/活动"+id);
                Wait(()=>!ui.ChangingRoom&&studio.RoomId==id,"arrival");step(9);
            }
            ui.SetSeasonTimeForTest(0);ui.ResetHealthForTest();ui.ResetObservationTimeForTest();
            ui.EnterRoom(1);ui.GoPage(0);step(85);Snap("Main");Snap("MainTall");
            click("设置");Pref("夜间");step(2);Snap("Settings");Pref("完成");
            Need(ui.NightInterface,"manual night");step(2);Snap("DarkTall");
            click("设置");Pref("跟随昼夜");Pref("完成");Need(!ui.NightInterface,"auto day");
            click("灯光");step(10);Snap("Light");click("Lighting/完成");
            ui.Tools(2);ui.ObserveActivity(DayTask.Stretch);step(10);click("Time/去今晚");step(5);
            Need(ui.NightInterface,"auto evening");click("Time/晚点睡");
            Room(4);step(377);Need(studio.Bath,"bath held after late request");
            Snap("BathTall");
            click("Observe/选活动");click("Activities/日常");click("Activities/活动2");
            Wait(()=>ui.Activity==DayTask.Laundry,"laundry at night");step(135);Need(studio.Bath,"laundry protected");
            Room(3);step(200);Need(studio.Kitchen,"kitchen held");
            click("Observe/选活动");click("Activities/日常");click("Activities/活动0");
            Wait(()=>ui.Activity==DayTask.Tea,"tea at night");step(135);Snap("Tea");
            Wait(()=>ui.Activity!=DayTask.Tea,"tea complete");Need(studio.Kitchen,"tea finished here");
            click("Observe/选活动");click("Activities/地点");step(10);Snap("Places");
            for(int i=0;i<74&&!ui.ChangingRoom;i++){click("Observe/复位镜头");step(15);}
            Wait(()=>ui.Activity==DayTask.Computer||ui.Activity==DayTask.Television,"menu and camera allow the evening programme",18);
            Snap("AutoTall");
            Room(4);step(440);
            Need(studio.Bath&&!ui.TVOn&&!ui.DesktopActive,"player leaves an automatic screen");End();
            ui.EnterRoom(2);ui.Tools(2);ui.ObserveActivity(DayTask.Television);step(18);
            click("Time/去今晚");click("Time/晚点睡");click("Time/设置");Pref("留在原地");Pref("完成");
            Room(4);step(1500);
            Need(studio.Bath&&ui.AwakeEvening,"no automatic transfer");
            click("Time/设置");Pref("空闲 42 秒");Pref("完成");Room(3);
            step(2280);Need(studio.Kitchen&&ui.AwakeEvening,"long pause respects 42 seconds");
            Wait(()=>ui.Activity==DayTask.Computer||ui.Activity==DayTask.Television,"long pause resumes",16);
            click("Time/设置");Pref("空闲 22 秒");Pref("完成");End();
            Debug.Log("BRANCH night PASS manual location, work, menu, hold, idle resume");
            ui.TestPlan(DayPlan.Home);ui.EnterRoom(2);ui.Tools(2);ui.Observe();step(240);
            Room(6);Need(ui.Today==DayPlan.Sport,"morning park changes plan");
            Wait(()=>ui.Activity==DayTask.ParkRun||ui.Activity==DayTask.ParkDash||
                ui.Activity==DayTask.ParkHop||ui.Activity==DayTask.ParkJump,"clear morning sports");
            Wait(()=>ui.Activity==DayTask.Sweat,"workout without forced lunch",105);
            Need(!ui.AwakeEvening,"morning trip cleanup");step(135);Snap("Sweat");
            Wait(()=>ui.Activity==DayTask.Shower,"after sports");Wait(()=>ui.Activity==DayTask.Dry,"after shower",50);End();
            Debug.Log("BRANCH manual outdoor PASS");
            ui.TestPlan(DayPlan.Sport);ui.EnterRoom(2);ui.Tools(2);ui.Observe();step(4);
            Room(6);Need(!ui.ScheduleLocked,"default auto");
            bool Sport()=>ui.Activity>=DayTask.ParkRun&&ui.Activity<=DayTask.ParkPuddle;
            click("Observe/选活动");click("Activities/物品");step(8);
            Wait(Sport,"play while browsing",24);
            DayTask firstSport=ui.Activity;
            ui.SetSeasonTimeForTest(0);Wait(()=>!Sport(),"complete first sport",40);
            int gap=0;
            while(ui.BetweenActivities&&gap<120){
                if(gap%6==0)click("Observe/复位镜头");
                step(1);gap++;
            }
            Need(gap<=49,"camera cannot stall park "+gap);
            ui.SetSeasonTimeForTest(0);Wait(Sport,"automatic second sport",24);
            Need(ui.Activity!=firstSport,"consecutive sports should differ");
            Debug.Log($"BRANCH sport gap PASS {firstSport} to {ui.Activity}, stationary {gap/60f:F2}s");
            click("Activities/日常");click("Activities/活动3");click("Observe/日程锁");
            ui.SetSeasonTimeForTest(0);Wait(()=>ui.Activity==DayTask.ParkJump,"explicit jump",24);
            Wait(()=>ui.BetweenActivities,"hold after jump",30);
            float held=ui.DaySeconds;step(614);
            Need(ui.ScheduleLocked&&ui.BetweenActivities&&Mathf.Abs(ui.DaySeconds-held)<.03f,"locked park");Snap("Locked");
            Room(3);step(214);Need(ui.BetweenActivities&&ui.Activity==DayTask.None,"locked travel");
            click("Observe/选活动");click("Activities/活动0");
            Wait(()=>ui.Activity==DayTask.Tea,"manual tea");Wait(()=>ui.BetweenActivities,"hold after tea");
            step(131);Need(ui.ScheduleLocked&&ui.Activity==DayTask.None,"no follow-up under lock");
            click("Observe/日程锁");Wait(()=>!ui.BetweenActivities,"automatic restart",3);
            Need(!ui.ScheduleLocked,"unlock");End();
            Debug.Log("BRANCH manual lock PASS");
            ui.TestPlan(DayPlan.Sport);ui.EnterRoom(2);ui.Tools(2);ui.Observe();step(3);Room(6);
            ui.SetSeasonTimeForTest(38);step(3);
            Wait(()=>ui.Activity==DayTask.ParkShelter,"reach dry floor",28);
            Wait(()=>ui.Activity==DayTask.ParkJump,"shelter exercise",14);
            Vector3 atRoof=studio.ParkSite.Anchor("Shelter_Center").position;
            for(int i=0;i<36;i++){
                step(6);
                Need(!ui.UsingUmbrella&&Vector3.Distance(atRoof,ui.controller.transform.position)<.45f,"exercise stays under roof");
                if(i==5)Snap("Roof");
            }
            End();Debug.Log("BRANCH sheltered exercise PASS");
            foreach(var plan in new[]{DayPlan.Home,DayPlan.Laundry,DayPlan.Lakeside,DayPlan.Sport,DayPlan.Postcard,DayPlan.Cozy,DayPlan.Trail}){
                ui.TestPlan(plan);
                ui.EnterRoom(plan==DayPlan.Home?2:plan==DayPlan.Laundry||plan==DayPlan.Cozy?4:0);
                ui.Tools(2);ui.Observe();
                var jobs=new HashSet<DayTask>();var places=new HashSet<int>();
                DayTask was=DayTask.None;
                string path="";
                for(int frame=0;frame<9600&&!ui.Night;frame+=6){
                    step(6);places.Add(studio.RoomId);
                    var job=ui.Activity;
                    if(job!=DayTask.None&&job!=DayTask.Roam&&was!=job){
                        path+=$" {ui.DaySeconds:F0}s/{studio.RoomId}/{job}";jobs.Add(job);
                        if(plan==DayPlan.Lakeside&&(job==DayTask.WaterPlant||job==DayTask.Swim))
                            ui.SetSeasonTimeForTest(299);
                    }
                    was=job;
                    if(ui.AwakeEvening&&(job==DayTask.Computer||job==DayTask.Television))break;
                }
                Debug.Log("BRANCH "+plan+path);
                Need(jobs.Contains(DayTask.Eat)==(plan==DayPlan.Home),"themed meal "+path);
                if(plan==DayPlan.Laundry)Need(jobs.Contains(DayTask.Toilet)&&jobs.Contains(DayTask.Laundry)&&jobs.Contains(DayTask.Wash),"chores "+path);
                if(plan==DayPlan.Lakeside)Need(places.Contains(5)&&places.Contains(0)&&jobs.Contains(DayTask.Tissue)&&ui.Comforted,"lake pollen "+path);
                if(plan==DayPlan.Postcard)Need(jobs.Contains(DayTask.LakePhoto)&&jobs.Contains(DayTask.Tea)&&jobs.Contains(DayTask.Write)&&jobs.Contains(DayTask.Computer),"postcard "+path);
                if(plan==DayPlan.Cozy)Need(jobs.Contains(DayTask.Laundry)&&jobs.Contains(DayTask.Tea)&&jobs.Contains(DayTask.Hug),"cozy "+path);
                if(plan==DayPlan.Trail)Need(places.Contains(6)&&places.Contains(5),"trail "+path);
                if(plan==DayPlan.Sport||plan==DayPlan.Trail){
                    bool exercised=jobs.Overlaps(new[]{DayTask.ParkRun,DayTask.ParkDash,DayTask.ParkHop,DayTask.ParkJump,DayTask.ParkPuddle});
                    Need(places.Contains(6)&&jobs.Contains(exercised?DayTask.Sweat:DayTask.Wipe),"weather cleanup "+path);
                }
                if(plan!=DayPlan.Home&&plan!=DayPlan.Postcard&&plan!=DayPlan.Cozy)Need(jobs.Contains(DayTask.Shower)&&jobs.Contains(DayTask.Dry),"cleanup "+path);
                End();
            }
            Debug.Log("BRANCH themes PASS");
        }
    }
}
#endif
