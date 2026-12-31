#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace PinkCompanion.EditorTools {
    public static partial class HouseChecks {
        static void Swipe(CompanionUI ui,string path,int direction,bool vertical=false){
            var root=ui.canvas.transform.Find("Safe area/"+path);
            Need(root&&root.gameObject.activeInHierarchy,"swipe target "+path);
            var handler=ExecuteEvents.GetEventHandler<IDragHandler>(root.gameObject);
            Need(handler&&handler.GetComponent<SwipePager>(),"swipe handler "+path);
            var e=new PointerEventData(EventSystem.current){
                pressPosition=new Vector2(310,390),pointerId=9,eligibleForClick=true
            };
            var drag=new Vector2(-direction*168,vertical?310:8)*ui.canvas.scaleFactor;
            e.position=e.pressPosition+drag;e.delta=drag;
            ExecuteEvents.Execute(handler,e,ExecuteEvents.beginDragHandler);
            ExecuteEvents.Execute(handler,e,ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(handler,e,ExecuteEvents.endDragHandler);
            Need(!e.eligibleForClick,"prevent accidental tap "+path);
        }
        static void CheckPages(CompanionUI ui,Action<int> step,Action<string> click){
            ui.SetSeasonTimeForTest(10);ui.ResetHealthForTest();ui.EnterRoom(4);
            ui.GoPage(0);step(5);
            string before=ui.Answer(0);
            Swipe(ui,"Conversation/Choice 1",1,true);Need(ui.Answer(0)==before,"ignore vertical swipe");
            Swipe(ui,"Conversation/Choice 1",1);Need(ui.Answer(0)!=before,"left advances");
            Swipe(ui,"Conversation/Reply",-1);Need(ui.Answer(0)==before,"right returns");
            SaveGameView(ui,"Home",true);
            click("Conversation/话题");step(2);
            Need(ui.TopicSection==0,"topic section 0");
            Swipe(ui,"Topic index/Paper",1);Need(ui.TopicSection==1,"topics forward");
            Swipe(ui,"Topic index/玩乐",-1);Need(ui.TopicSection==0,"topics reverse");
            Swipe(ui,"Topic index/Paper",-1);Need(ui.TopicSection==3,"fourth category");
            SaveGameView(ui,"Places",true);
            click("Topic index/音乐");if(ui.music.HasLibrary){
                int song=ui.music.Current,group=ui.SongPage;
                Swipe(ui,"Music/Paper",1);Need(ui.music.Current==song&&ui.SongPage!=group,"browse only");
                Swipe(ui,"Music/Paper",-1);Need(ui.SongPage==group,"music return");
            }
            click("Music/完成");click("Conversation/休息");Swipe(ui,"Rest/自然",1);
            click("Rest/委屈");Need(ui.controller.Mood==8,"second mood page");
            Swipe(ui,"Rest/Paper",-1);click("Rest/自然");click("Rest/完成");step(20);
            ui.EnterRoom(2);step(12);click("手机");Need(ui.PhoneOpen,"top phone button");
            click("Pastimes/Phone/日记");Swipe(ui,"Pastimes/Diary",1);Need(ui.DiaryIndex==1,"diary swipe");
            Swipe(ui,"Pastimes/Diary",-1);Need(ui.DiaryIndex==0,"reverse diary");ui.CloseOverlay();
            string PageText(string path)=>string.Join("|",ui.canvas.transform.Find("Safe area/"+path)
                .GetComponentsInChildren<Text>().Select(t=>t.text));
            click("Pastimes/Phone/旅行相册");
            string index=PageText("Travel album/Album controls");
            Swipe(ui,"Travel album/Print area",1);
            Need(PageText("Travel album/Album controls")!=index,"album swipe");
            ui.CloseOverlay();ui.CloseOverlay();
            ui.OpenBook();index=PageText("Pastimes/Reading");Swipe(ui,"Pastimes/Reading",1);
            Need(PageText("Pastimes/Reading")!=index,"book swipe");
            Swipe(ui,"Pastimes/Reading",-1);ui.CloseOverlay();
            var studio=ui.controller.studio;
            var cam=studio.lens;
            var phone=studio.level.transform.Find("Phone_01");
            Need(phone,"actual phone on table");
            var display=phone.GetComponentsInChildren<Renderer>().First(r=>r.name=="Screen");
            var center=display.bounds.center;
            cam.transform.position=center+new Vector3(.05f,.71f,.18f);
            cam.transform.LookAt(center);cam.ResetProjectionMatrix();
            // Use the near cutaway for an inspection shot as in RenderFlight.
            // The wide room camera hides geometry between the eye and the subject.
            float cutoff=Shader.GetGlobalFloat("_PinkClear");
            try{
                Shader.SetGlobalFloat("_PinkClear",.17f);
                var pixel=cam.WorldToScreenPoint(center);
                bool opened=ui.TapGround(pixel);
                Need(opened&&ui.PhoneOpen,"tap phone prop at "+center+" cutoff was "+cutoff);
            }finally{Shader.SetGlobalFloat("_PinkClear",cutoff);}
            ui.CloseOverlay();step(3);
            ui.Tools(4);click("Topic index/Visits/健康");Swipe(ui,"Health/关心0",1);
            Need(!ui.canvas.transform.Find("Safe area/Health/关心0").gameObject.activeInHierarchy,"care second page");
            Swipe(ui,"Health/关心6",-1);click("Health/关心4");
            for(int i=0;i<320&&(ui.Activity!=DayTask.Hug||ui.controller.activityTime<4);i++)step(5);
            Need(studio.Level&&ui.controller.Sitting>.99f&&ui.SofaPillowVisible,"observing hug on sofa");
            SaveGameView(ui,"ObservedHug",true);
            click("Observe/选活动");Swipe(ui,"Activities/活动0",1);
            Need(PageText("Activities").Contains("小粉手机"),"items tab");
            Swipe(ui,"Activities/Paper",1);Swipe(ui,"Activities/Paper",1);
            Need(PageText("Activities").Contains("披毯子"),"care tab");
            SaveGameView(ui,"ActivityMenu",true);
            click("Activities/活动5");
            for(int i=0;i<320&&(ui.Activity!=DayTask.Wrap||ui.controller.activityTime<4.8f);i++)step(5);
            Need(studio.Level&&ui.controller.Sitting>.99f&&ui.ShawlVisible&&!ui.SofaPillowVisible,"observing shawl on sofa");
            SaveGameView(ui,"ObservedWrap",true);
            ui.StopObservation();step(156);
            ui.Tools(4);click("Topic index/Visits/健康");click("Health/关心5");click("Health/回去聊天");
            Need(!ui.HasShawl&&!ui.SofaPillowVisible,"no leftover props");
            ui.ResetObservationTimeForTest();ui.EnterRoom(1);step(8);
            Debug.Log("PAGES PASS 9 panels, vertical rejection, click suppression, table phone, seated care, interruption");
        }
    }
}
#endif
