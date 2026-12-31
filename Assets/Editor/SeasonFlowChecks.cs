#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace PinkCompanion.EditorTools {
    public static partial class HouseChecks {
        static void CheckSeasonFlow(CompanionUI ui, Action<int> step, Action<string> click){
            var studio=ui.controller.studio;
            ui.EnterRoom(0);ui.ResetObservationTimeForTest();ui.SetSeasonTimeForTest(0);ui.ResetWardrobeForTest();
            ui.EnterRoom(2);step(3);
            ui.Tools(2);ui.ObserveActivity(DayTask.Television);step(277);
            float elapsed=ui.DaySeconds;
            ui.OpenBook();double start=ui.PlaySeconds;
            for(int i=0;i<12;i++){click("Pastimes/Reading/下一页");step(5);}
            Need(Math.Abs(ui.PlaySeconds-start-1)<.01&&ui.DaySeconds==elapsed,"season time advances in book");
            ui.CloseOverlay();ui.StopObservation();step(120);
            Need(!ui.Observing,"exit after reading");
            ui.EnterRoom(3);step(3);ui.ObserveActivity(DayTask.Tea);
            Need(Math.Abs(elapsed-ui.DaySeconds)<.05f,"manual item preserves clock");
            click("Observe/选活动");click("Activities/地点");click("Activities/活动5");step(68);
            Need(studio.Lake&&ui.DaySeconds>elapsed&&ui.DaySeconds<elapsed+2,"travel clock");
            click("Observe/选活动");click("Activities/日常");click("Activities/活动4");step(550);
            Need(ui.Activity==DayTask.Wish&&ui.ClockText.Contains("春季")&&!ui.ClockText.Contains("第"),"wish and label "+ui.ClockText);
            ui.StopObservation();step(6);
            ui.EnterRoom(4);ui.ResetObservationTimeForTest(117);ui.Tools(2);ui.ObserveActivity(DayTask.Shower);
            step(900);Need(ui.ShowerRunning&&!ui.Night&&ui.DaySeconds>=120,"dusk protects shower");
            step(1100);Need(!ui.ShowerRunning&&ui.AwakeEvening,"shower finishes before evening at home");
            for(int i=0;i<360&&!ui.Night&&ui.Activity!=DayTask.Television&&ui.Activity!=DayTask.Computer;i++)step(5);
            Need(ui.AwakeEvening&&(ui.Activity==DayTask.Television||ui.Activity==DayTask.Computer),"automatic screen time");
            ui.SleepTonight();
            for(int i=0;i<360&&ui.Activity!=DayTask.Sleep;i++)step(5);
            Need(ui.Night&&ui.Activity==DayTask.Sleep,"sleep after late job");
            string atNight=ui.ClockText;
            ui.StopObservation();step(5);ui.Tools(2);ui.ObserveActivity(DayTask.Stretch);
            Need(ui.ClockText==atNight,"return at night "+atNight+" to "+ui.ClockText);
            ui.StopObservation();step(10);ui.EnterRoom(5);ui.Tools(2);ui.ObserveActivity(DayTask.Wish);
            step(625);Need(ui.Activity==DayTask.Wish&&!ui.ClockText.Contains("清晨"),"late night wish");
            if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null&&Environment.GetEnvironmentVariable("PINK_SEASON_PREVIEW")=="1"){
                var camera=studio.lens;
                ui.controller.Frame(camera.aspect);
                SaveSeasonView(camera,"NightWish");
            }
            step(1495);Need(!ui.Night&&ui.DaySeconds<32&&ui.DaySeconds>0,"interrupted night crosses dawn");
            ui.StopObservation();step(119);ui.EnterRoom(0);ui.ResetObservationTimeForTest();
            ui.SetSeasonTimeForTest(0);ui.ResetWardrobeForTest();
            ui.EnterRoom(5);ui.ResetObservationTimeForTest(118);
            ui.Tools(2);ui.ObserveActivity(DayTask.Swim);
            step(1350);Need(ui.Swimming&&ui.controller.InWater&&!ui.Night,"swim continues after sunset");
            step(1160);Need(!ui.Swimming&&ui.AwakeEvening,"swim to ladder before evening activity");
            ui.StopObservation();step(120);ui.ResetObservationTimeForTest();
            ui.EnterRoom(2);ui.Tools(2);ui.ObserveActivity(DayTask.Television);step(10);
            double beforeEvening=ui.PlaySeconds;
            click("Time/去今晚");step(2);
            Need(ui.AwakeEvening&&!ui.Night&&ui.ClockText.Contains("20:00")&&
                ui.PlaySeconds-beforeEvening<.1,"jump to evening without advancing the calendar");
            click("Time/晚点睡");
            for(int i=0;i<220&&ui.Activity!=DayTask.Television;i++)step(5);
            Need(ui.Activity==DayTask.Television&&studio.Level,"TV remains selected");
            click("Time/去睡觉");
            for(int i=0;i<360&&ui.Activity!=DayTask.Sleep;i++)step(5);
            Need(ui.Night&&ui.Activity==DayTask.Sleep,"bedtime from TV");
            step(10);click("Time/睡到清晨");step(245);
            Need(!ui.Night&&!ui.AwakeEvening&&ui.DaySeconds<5,"skip regular sleep to morning");
            Debug.Log("EVENING PASS shortcut, screen time, stay late, bed transfer, skip");
            ui.StopObservation();step(120);ui.EnterRoom(0);ui.ResetObservationTimeForTest();
            Debug.Log("SEASON observation exit, items, travel, reading, wish, shower and swim after dusk, sleep resume PASS");
        }
        static void SeasonalViews(CompanionUI ui,Action<int> step){
            var studio=ui.controller.studio;var cam=studio.lens;
            var gate=studio.lake.transform.Find("PetalGate");
            Need(gate&&gate.GetComponent<Renderer>().bounds.max.y>2.6,"gate beams");
            var weather=Resources.Load<Shader>("LakeDrift");
            Need(weather&&weather.isSupported&&!ShaderUtil.ShaderHasError(weather),"weather shader");
            ui.EnterRoom(5);
            foreach(int i in new[]{0,1,2,3}){
                ui.SetSeasonTimeForTest(CompanionUI.SeasonDuration*(i+1)-25);
                Need(Mathf.Abs(ui.SeasonBlend[i]-.5f)<.001f&&Mathf.Abs(ui.SeasonBlend[(i+1)%4]-.5f)<.001f,"season tween");
                ui.SetSeasonTimeForTest(CompanionUI.SeasonDuration*(i+1)-.2);step(20);
                Need(ui.SeasonIndex==(i+1)%4,"season boundary");
                // Sample within the first rain/snow front, including its fade in and out.
                float peak=0;
                for(int f=0;f<150;f+=5){
                    ui.SetSeasonTimeForTest(CompanionUI.SeasonDuration*i+f);
                    peak=Mathf.Max(peak,i==3?ui.SnowAmount:ui.RainAmount);
                }
                Need(peak>.2f,"precipitation "+i+" peak="+peak);
            }
            for(int i=0;i<4;i++){
                ui.SetSeasonTimeForTest(i*CompanionUI.SeasonDuration+(i==1||i==3?70:4));step(4);
                ui.ResetObservationTimeForTest(48);
                ui.Tools(2);ui.ObserveActivity(DayTask.Wish);
                step(635);Need(ui.Activity==DayTask.Wish,"lake view "+i+" "+ui.Activity);
                cam.pixelRect=new Rect(0,0,720,1280);cam.aspect=720f/1280;
                ui.controller.Frame(cam.aspect);
                var pos=cam.WorldToViewportPoint(gate.GetComponent<Renderer>().bounds.center);
                Need(pos.z>0&&pos.x>0&&pos.x<1&&pos.y>0&&pos.y<1,"gate in view "+pos);
                if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null){
                    CheckRoom(cam,"Lake season "+i);
                    if(Environment.GetEnvironmentVariable("PINK_SEASON_PREVIEW")=="1"){
                        SaveSeasonView(cam,"Gate"+i);
                        var actor=ui.controller;
                        var look=actor.transform.position+Vector3.up*.97f;
                        cam.transform.SetPositionAndRotation(look+actor.transform.forward*2.9f+Vector3.up*.18f,
                            Quaternion.LookRotation(-actor.transform.forward*2.9f-Vector3.up*.18f));
                        cam.ResetProjectionMatrix();cam.fieldOfView=41;
                        SaveSeasonView(cam,"Outfit"+i);
                        cam.transform.SetPositionAndRotation(new Vector3(-4,2,-7),Quaternion.LookRotation(new Vector3(5,-1,9)));
                        cam.ResetProjectionMatrix();cam.aspect=1.5f;cam.fieldOfView=50;
                        SaveSeasonView(cam,"Bank"+i,960,640);
                        var lakeEye=new Vector3(-5.1f,1.25f,-3.0f);
                        cam.transform.SetPositionAndRotation(lakeEye,Quaternion.LookRotation(new Vector3(2,.68f,-10.4f)-lakeEye));
                        cam.fieldOfView=42;
                        SaveSeasonView(cam,"Lake"+i,1080,720);
                        cam.aspect=720f/1280;
                    }
                }
                ui.StopObservation();step(5);ui.ResetObservationTimeForTest();
            }
            ui.EnterRoom(0);ui.SetSeasonTimeForTest(0);ui.ResetWardrobeForTest();step(5);
            Debug.Log("SEASON spring summer autumn winter, transitions, rain, snow, lake views and gate PASS");
        }
        static void SaveSeasonView(Camera cam,string name,int width=540,int height=960){
            var dst=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
            var tex=new Texture2D(width,height,TextureFormat.RGB24,false);
            var saved=RenderTexture.active;var rect=cam.pixelRect;
            try{
                cam.pixelRect=new Rect(0,0,width,height);
                RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=dst});
                RenderTexture.active=dst;
                tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();
                Directory.CreateDirectory("Audit/SeasonViews");
                File.WriteAllBytes("Audit/SeasonViews/"+name+".png",tex.EncodeToPNG());
            }finally{
                cam.pixelRect=rect;RenderTexture.active=saved;
                RenderTexture.ReleaseTemporary(dst);Object.DestroyImmediate(tex);
            }
        }
    }
}
#endif
