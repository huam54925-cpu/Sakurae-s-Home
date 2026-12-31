#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PinkCompanion.EditorTools {
    public static partial class HouseChecks {
        static void CheckPhone(CompanionUI ui,Action<int> step,Action<string> click){
            Need(ui.DiaryCount>=8&&ui.DiaryTitle(0).Contains("我的照片"),"five arrivals, two prints and one import");
            Need(ui.RoundTripDiaryForTest(),"diary save round trip");
            int total=ui.DiaryCount;
            ui.Tools(4);click("Topic index/Visits/手机");step(5);
            Need(ui.PhoneOpen,"open from topics");SaveGameView(ui,"Phone",true);
            click("Pastimes/Phone/日记");step(5);
            Need(ui.DiaryOpen&&ui.DiaryIndex==0,"latest phone diary");
            SaveGameView(ui,"Diary",true);
            click("Pastimes/Diary/下一则");
            Need(ui.DiaryIndex==1,"diary older");
            click("Pastimes/Diary/上一则");
            Need(ui.DiaryIndex==0,"diary newer");
            click("Pastimes/Diary/返回");click("Pastimes/Phone/旅行相册");
            Need(ui.TripAlbumOpen&&ui.PhoneOpen,"open phone album");
            click("Travel album/Album header/设为小粉壁纸");ui.CloseOverlay();step(5);
            Need(!ui.TripAlbumOpen&&ui.HasTripWallpaper&&ui.PhoneOpen,"back to wallpaper");
            SaveGameView(ui,"Wallpaper",true);
            click("Pastimes/Phone/恢复默认壁纸");Need(!ui.HasTripWallpaper,"clear wallpaper");
            click("Pastimes/Phone/收起");Need(!ui.ActivityOverlay,"close phone");
            ui.OpenBook();click("Pastimes/Reading/日记");step(3);
            Need(ui.DiaryOpen&&!ui.PhoneOpen&&ui.DiaryIndex==0,"book diary");
            ui.CloseOverlay();Need(!ui.DiaryOpen&&ui.ActivityOverlay,"book back");
            ui.CloseOverlay();Need(ui.DiaryCount==total,"viewing adds no diary entries");
            Debug.Log("PHONE PASS topics, book, diary paging, album, wallpaper, back, round trip");
        }

        static void CheckSofa(CompanionUI ui,Action<int> step,Action<string> click){
            ui.SetSeasonTimeForTest(0);ui.ResetHealthForTest();ui.EnterRoom(2);
            ui.GoPage(0);step(8);
            var studio=ui.controller.studio;
            var cam=studio.lens;
            void Drag(){
                var area=ui.canvas.transform.Find("Touch and drag").GetComponent<CompanionTouch>();
                var e=new PointerEventData(EventSystem.current){pointerId=15,position=new Vector2(276,401)};
                area.OnPointerDown(e);e.delta=new Vector2(Screen.width*.08f,Screen.width*.04f);
                e.position+=e.delta;area.OnDrag(e);area.OnPointerUp(e);
                studio.Move(new Vector2(.016f,-.04f),true);studio.Dolly(.83f);step(4);
            }
            int count=ui.DiaryCount;
            click("Conversation/休息");click("Rest/坐沙发");step(500);
            Need(ui.controller.Sitting>.99f&&studio.Free,"rest camera on sofa");
            click("Rest/Sofa/抱抱枕");step(105);
            Need(ui.SofaHugging&&ui.SofaPillowVisible&&ui.controller.CarePoseActive,"hold pillow seated");
            SaveGameView(ui,"SeatPillow",true);
            click("Rest/Sofa/披毯子");step(130);
            Need(ui.ShawlVisible&&ui.SofaPillowVisible&&ui.controller.Sitting>.99f,"shawl and pillow at once");
            SaveGameView(ui,"SeatBoth",true);
            var start=cam.transform.position;
            Drag();
            Need(Vector3.Distance(start,cam.transform.position)>.12f&&ui.SofaHugging,"rest orbit zoom pan");
            SaveGameView(ui,"SeatOrbit",true);
            click("View mode/复位镜头");step(3);
            Need(Vector3.Distance(start,cam.transform.position)<.05f,"rest view reset");
            click("Rest/Sofa/抱抱枕");step(85);Need(!ui.SofaPillowVisible&&ui.ShawlVisible,"release pillow only");
            SaveGameView(ui,"SeatWrap",true);
            click("View mode/自由移动");step(2);var pos=cam.transform.position;
            studio.Travel(new Vector3(.29f,.19f,.54f));step(4);
            Need(studio.Flying&&Vector3.Distance(pos,cam.transform.position)>.13f&&ui.ShawlVisible,"rest free flight");
            SaveGameView(ui,"SeatFlight",true);
            click("Rest/Sofa/披毯子");step(4);
            Need(!ui.ShawlVisible&&ui.DiaryCount==count+2,"one record for each seated action");
            click("View mode/跟随小粉");click("Rest/平躺");step(585);
            Need(!studio.Flying&&studio.Free&&ui.controller.Lying>.99f,"bed after sofa");
            click("盖被子");step(65);pos=cam.transform.position;Drag();
            Need(Vector3.Distance(pos,cam.transform.position)>.15f&&ui.QuiltAmount>.99f,"orbit in bed");
            SaveGameView(ui,"BedOrbit",true);
            click("View mode/自由移动");step(2);Need(studio.Flying,"flight from bed");
            click("Rest/完成");step(250);
            Need(!ui.RestMode&&!studio.Free&&!studio.Flying&&!ui.SofaPillowVisible&&!ui.ShawlVisible,"clean exit");
            Debug.Log("CARE SOFA PASS pillow, shawl, both, drag, zoom, free flight, reset and bed");
        }

        static void CheckHealthPriority(CompanionUI ui,Action<int> step,Action<string> click){
            const double season=CompanionUI.SeasonDuration;
            Need(season==1200&&Math.Abs(CompanionUI.UpgradeSeasonClock(2250)-3000)<.001,"quarter length and save upgrade");
            ui.EnterRoom(0);
            ui.SetSeasonTimeForTest(season*3-5);ui.ResetHealthForTest();ui.ResetDiaryForTest();step(100);
            Need(ui.Period&&ui.CareSeconds>298&&ui.CarePromptVisible,"late period starts with full time");
            Need(ui.DiaryCount==1&&ui.DiaryTitle(0).Contains("生理期")&&ui.controller.CarePoseWeight>.95f,"one period note and gesture");
            SaveGameView(ui,"CareNotice",true);
            var badge=(RectTransform)ui.canvas.transform.Find("Safe area/Care prompt");
            var shortcut=(RectTransform)ui.canvas.transform.Find("Safe area/Conversation/休息");
            Need(badge.TransformPoint(new Vector3(0,badge.rect.yMin,0)).y>
                 shortcut.TransformPoint(new Vector3(0,shortcut.rect.yMax,0)).y,"chat shortcuts remain clear");
            ui.GoPage(1);ui.Choose(0);step(19);
            Need(ui.controller.IsSpeaking&&ui.controller.CarePoseWeight>.95f&&ui.Period,"speaking with hands on abdomen");
            SaveGameView(ui,"Talking",true);
            ui.controller.React(CompanionAction.Heart,CompanionExpression.Smile,2.1f);step(45);
            Need(ui.controller.CarePoseWeight>.95f&&ui.Period,"no random heart during cramps");
            ui.GoPage(0);ui.OpenPhone();float before=ui.CareSeconds;
            ui.Advance(15);step(5);
            Need(ui.SeasonIndex==3&&ui.Period&&Mathf.Abs(ui.CareSeconds-before)<.01f,"reading preserves active care over season change");
            ui.CloseOverlay();ui.RoundTripHealthForTest();step(5);
            Need(ui.Period&&ui.DiaryCount==1&&ui.CarePromptVisible,"resume doesn't duplicate");
            click("Care prompt");step(8);
            click("Health/回去聊天");step(2);
            ui.ResetObservationTimeForTest();ui.Tools(2);ui.Observe();
            for(int i=0;i<360&&!ui.Comforted;i++)step(3);
            Need(ui.Comforted&&ui.Period&&ui.Activity==DayTask.Drink&&ui.DiaryCount==3,"self hydrate, relief and water recorded once");
            step(540);
            Need(ui.Roams==0&&ui.controller.CarePoseActive&&ui.CarePromptVisible,"care before idle gesture");
            SaveGameView(ui,"ObserveCare",true);
            click("Care prompt");click("Activities/活动0");step(4);
            ui.StopObservation();step(114);
            float rest=ui.CareSeconds;Need(rest>260&&rest<300,"five minutes minus active time");
            ui.Advance(rest-.45f);Need(ui.Period,"retain last second");ui.Advance(.55f);
            Need(!ui.Period&&ui.CareSeconds==0&&!ui.CarePromptVisible,"window expires on time");
            ui.ResetObservationTimeForTest();ui.SetSeasonTimeForTest(297);ui.ResetHealthForTest();
            ui.Advance(4);step(95);
            Need(ui.Allergic&&ui.CarePromptVisible,"pollen indoors");
            ui.Tools(2);ui.Observe();step(690);
            Need(!ui.Allergic&&ui.Comforted&&ui.Roams==0,"self tissue");
            ui.StopObservation();step(100);
            Need(ui.RoundTripDiaryForTest(),"save health notes");
            ui.SetSeasonTimeForTest(0);ui.ResetHealthForTest();ui.ResetObservationTimeForTest(56);ui.TestPlan(DayPlan.Home);
            ui.EnterRoom(0);ui.Tools(2);ui.Observe();
            for(int i=0;i<610&&ui.Activity!=DayTask.Eat;i++)step(3);
            Need(ui.controller.studio.Kitchen&&ui.Activity==DayTask.Eat,"go to lunch independently");
            step(775);Need(ui.DiaryTitle(0).Contains(ui.MealName),"auto lunch recorded");
            ui.StopObservation();step(155);ui.ResetObservationTimeForTest();
            Debug.Log("HEALTH PASS upgraded clock, protected 300s, across seasons, reload, speech, self-care, cues and single records");
        }
    }
}
#endif
