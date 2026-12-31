#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.UI;
namespace PinkCompanion.EditorTools {
    public static partial class HouseChecks {
        static void CheckWords(CompanionUI ui,Action<int> step,Action<string> click){
            void W(string path){
                var b=ui.canvas.transform.Find("Words/Paper/"+path)?.GetComponent<Button>();
                Need(b&&b.isActiveAndEnabled&&b.interactable,"words button "+path);
                b.onClick.Invoke();
            }
            void Shot(string id){step(15);SaveGameView(ui,"Words"+id,true);}
            var font=Resources.Load<Font>("Typography/SerifSC");
            Need(font&&font!=ui.font&&font.HasCharacter('笺'),"serif");
            ui.SetSeasonTimeForTest(0);ui.ResetHealthForTest();ui.EnterRoom(0);step(24);
            Need(ui.canvas.transform.Find("Safe area/Conversation/Reply").GetComponent<Text>().font==font,"dialogue typography");
            Shot("Home");
            click("Conversation/言叶");Need(ui.WordOpen,"quick words");ui.CloseWords();
            ui.OpenWords("全篇");W("选项1");step(150);Shot("Branch");
            string firstAnswer=ui.CurrentVerse;
            W("回忆");W("选项3");
            Need(ui.OpenWordKey=="first/xf01"&&ui.CurrentVerse==firstAnswer,"resume exact choice");
            ui.CloseWords();
            for(int i=0;i<4;i++)ui.Pet();
            Need(ui.Reply.Contains("那滴雨"),"context recall");
            ui.OpenWords("全篇");
            var active=WordPacks.Active;
            for(int i=0;i<24;i++){
                var s=active[i];Need(ui.OpenWordKey==s.Key,"page "+i);
                for(int j=0;j<3;j++){
                    ui.ChooseWord(j);Need(ui.CurrentVerse==s.choices[j].Text,"reply "+s.Key);
                    W("选项1");Need(ui.OpenWordKey==s.Key&&ui.CurrentVerse!=s.choices[j].Text,"continuation "+s.Key);
                }
                ui.TurnWord(1);
            }
            W("对话包");Shot("Packs");
            ui.CloseWords();click("手机");click("Pastimes/Phone/言叶");Need(ui.WordOpen,"phone");
            W("拾遗册");W("分类");W("选项2");step(155);Shot("Poem");
            Need(ui.CurrentVerse.Split('\n').Length==3,"co-authored poem");
            W("选项3");W("选项3");Need(ui.Keepsakes==1,"deduplicate keepsake");
            W("拾遗册");W("选项1");Shot("Saved");
            W("言叶");
            ui.canvas.transform.Find("Words/Paper").GetComponentInChildren<VerseHold>().collect();
            Need(ui.Keepsakes==2,"hold opening");
            Need(ui.canvas.transform.Find("Words/Paper").GetComponentsInChildren<Text>().Length>9,"reading UI");
            ui.CloseWords();Need(ui.PhoneOpen,"return to phone");ui.CloseOverlay();
            ui.Tools(4);click("Topic index/Visits/一起");Shot("Together");
            click("Together/摆一摆");Shot("Decor");
            var prop=ui.controller.studio.sunroom.transform.Find("Furball_01");
            Need(prop,"sunroom pom");
            var origin=prop.position;
            var point=ui.controller.mainCamera.WorldToScreenPoint(prop.GetComponentInChildren<Renderer>().bounds.center);
            var touch=ui.canvas.GetComponentInChildren<CompanionTouch>();
            var e=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){position=point,pointerId=40};
            touch.OnPointerDown(e);e.position+=Vector2.right*27;touch.OnDrag(e);touch.OnPointerUp(e);
            Need((prop.position-origin).magnitude>.001f,"drag prop");
            click("Together/活动2");Need((prop.position-origin).magnitude<.001f,"restore prop");
            click("Together/光与声");click("Together/活动3");
            Need(ui.controller.studio.Brightness<.5f,"moon light");click("Together/活动4");
            click("Together/一起做");click("Together/活动0");
            Need(ui.QuietTime&&ui.controller.studio.Free,"quiet");
            var before=ui.PlaySeconds;step(60);Need(ui.PlaySeconds==before,"quiet freezes care window");
            Shot("Quiet");ui.EndQuiet();Need(!ui.QuietTime,"quiet exit");
            ui.OpenTrip();click("Travel/Destinations/Itinerary/Ticket 3/Go");step(20);
            click("Travel/Viewfinder/Controls/言叶");Need(ui.OpenWordKey=="first/xf04"||ui.OpenWordKey=="first/xf13","travel context");
            W("回忆");W("分类");Shot("Trip");W("选项2");ui.CloseWords();ui.CloseTrip();
            ui.canvas.transform.Find("Safe area/Conversation/Reply").GetComponent<VerseHold>().collect();
            Need(ui.Keepsakes==3,"hold standard dialogue");
            ui.EnterRoom(1);ui.SetSeasonTimeForTest(2*CompanionUI.SeasonDuration+160);step(65);
            Need(ui.Period&&ui.controller.CarePoseActive,"care active");
            ui.OpenWords();Need(ui.CurrentVerse.Contains("温水"),"current care guidance");
            ui.ChooseWord(1);W("选项1");Need(!ui.WordOpen&&ui.Period&&ui.controller.CarePoseActive,"care handoff");
            ui.Tools(0);step(5);
            float seconds=ui.CareSeconds;ui.OpenWords("健康");ui.ChooseWord(0);step(120);
            Need(Mathf.Abs(ui.CareSeconds-seconds)<.01f&&ui.controller.CarePoseActive,"care retained");ui.CloseWords();
            PomChecks.Check120(ui);
            Debug.Log("WORDS120 PLAY PASS 24 openings, 72 branches and continuations, phone, co-writing, album, activity, quiet and health");
        }
    }
}
#endif
