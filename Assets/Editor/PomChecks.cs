#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;

namespace PinkCompanion.EditorTools {
    public static class PomChecks {
        // Also usable as -batchmode -executeMethod PinkCompanion.EditorTools.PomChecks.Verify -quit
        public static void Verify(){
            if(!Application.isBatchMode||Application.isPlaying)throw new InvalidOperationException("Use edit-mode batch");
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/PinkCompanionMain.unity");
            var ui=UnityEngine.Object.FindAnyObjectByType<CompanionUI>();
            ui.Init();
            Check120(ui);
        }

        // Called from a batch Play Mode smoke test, after the main UI has
        // initialized. No button hierarchy assumptions or mouse emulation.
        public static void Check120(CompanionUI ui){
            void Need(bool ok,string detail){
                if(!ok)throw new InvalidOperationException("POM120 "+detail);
            }
            Need(Application.isBatchMode&&!ui.Observing&&!ui.Traveling,"fresh main scene required");
            int room=ui.controller.studio.RoomId;
            double elapsed=ui.PlaySeconds;
            var cam=ui.controller.mainCamera;
            Rect oldRect=cam.pixelRect;
            float aspect=cam.aspect;
            cam.pixelRect=new Rect(0,0,720,1280);cam.aspect=720f/1280;
            void Step(int count,int hz=60){
                for(int i=0;i<count;i++){ui.controller.Tick(1f/hz);ui.Advance(1f/hz);}
            }
            ui.SetSeasonTimeForTest(0);ui.ResetHealthForTest();ui.EnterRoom(0);
            if(ui.controller.CloseUp)ui.controller.ToggleView();
            Step(64);
            foreach(int hz in new[]{30,60}){
                var c=ui.controller;var p=c.pom;
                ui.Tools(6);Step(hz/2,hz);
                Need(p.Active&&p.Ball&&!p.Ball.IsChildOf(c.transform),"independent world toy");
                float radius=p.WorldRadius;
                Vector2 Point(float x)=>cam.WorldToScreenPoint(c.Bone("chest").position+cam.transform.right*x);
                p.Begin(7,Point(0));Step(hz,hz);
                Need(p.Zone==2&&p.LoadNewtons>.25f&&p.Push>.4f,"press "+hz+" zone="+p.Zone+" push="+p.Push);
                Need(p.WorldRadius<radius*.98f&&p.WorldRadius>radius*.60f&&p.MaxOverlap<.013f,"shell "+hz);
                float stroke=0;
                for(int i=0;i<hz;i++){
                    p.Move(7,Point(.077f*Mathf.Sin(2*Mathf.PI*i/hz)));
                    Step(1,hz);
                    Need(Mathf.Abs(p.WorldNormal.sqrMagnitude-1)<.005f&&
                        Mathf.Abs(Vector3.Dot(p.SurfaceDrag,p.WorldNormal))<.001f,"normal/drag "+hz);
                    Need((p.Ball.position-p.CollisionSphere.transform.position).sqrMagnitude<.000001f,"render alignment");
                    stroke=Mathf.Max(stroke,p.SurfaceDrag.magnitude);
                }
                Need(stroke>.045f,"drag missing "+hz+" shear="+stroke);
                p.End(7);Step(hz,hz);
                Need(!p.Held&&p.SurfaceDrag.magnitude<.01f&&p.LoadNewtons<.01f&&
                    Mathf.Abs(p.WorldRadius-radius)<.0005f,"rebound "+hz);
                ui.Tools(6);Step(6,hz);
                Need(!p.Active&&!p.CollisionSphere.gameObject.activeInHierarchy,"exit "+hz);
                Debug.Log($"POM120 {hz} Hz peak shear {stroke:F3} release {p.LoadNewtons:F4} N");
            }
            ui.SetSeasonTimeForTest(2*CompanionUI.SeasonDuration+152);ui.ResetHealthForTest();
            ui.EnterRoom(1);Step(90);
            Need(ui.Period&&ui.controller.CarePoseActive,"health baseline");
            ui.Tools(6);Step(50);
            var actor=ui.controller;var toy=actor.pom;
            toy.Begin(8,cam.WorldToScreenPoint(actor.Bone("rightHand").position));Step(60);
            Need(toy.Held&&ui.Period&&actor.CarePoseWeight>.95f,"health hold");
            toy.End(8);ui.Tools(6);Step(8);
            ui.SetSeasonTimeForTest(elapsed);ui.ResetHealthForTest();ui.EnterRoom(room);
            cam.pixelRect=oldRect;cam.aspect=aspect;Step(30);
            Debug.Log("POM120 PASS world separation, 30/60 Hz drag, reversal, release and preserved care");
        }

        public static void Run(CompanionUI ui,Action<int> step,Action<string> save,string prefix){
            var c=ui.controller;
            var cam=c.mainCamera;
            var pom=c.pom;
            var touch=ui.canvas.GetComponentInChildren<CompanionTouch>();
            var finger=new PointerEventData(UnityEngine.Object.FindAnyObjectByType<EventSystem>()){pointerId=7};
            void Need(bool ok,string why){if(!ok)throw new Exception("Pom test "+prefix+" "+why);}
            Vector2 Point(Vector3 world)=>cam.WorldToScreenPoint(world);
            void Down(Vector3 at){finger.position=Point(at);touch.OnPointerDown(finger);}
            void Move(Vector3 at){finger.position=Point(at);touch.OnDrag(finger);}
            void Up(){touch.OnPointerUp(finger);touch.OnPointerClick(finger);}
            void Report(string label){
                Debug.Log($"CHECK pom {prefix}{label} zone={pom.Zone} kind={pom.HitKind} side={pom.Side} pressure={pom.Push:F3} cheek={pom.Cheek:F3} ball={pom.Ball.position:F3} foot={c.Bone("rightFoot").position:F3}");
                save(prefix+"Pom"+label);
            }
            ui.canvas.transform.Find("Safe area/Conversation/毛球").GetComponent<Button>().onClick.Invoke();
            step(36);Report("Ready");
            Need(pom.Active&&ui.PomMode,"switch");
            var x=cam.ViewportToWorldPoint(new Vector3(.14f,.62f,2));
            Down(x);step(23);Need(pom.Push<.01f&&pom.Zone==0,"empty");
            var wrist=c.Bone("rightHand");var ankle=c.Bone("rightFoot");
            Vector3 start=wrist.position;
            Move(Vector3.Lerp(wrist.position,c.Bone("rightLowerArm").position,.4f));step(37);Report("Arm");
            Need(pom.Zone==3&&Vector3.Distance(start,wrist.position)>.008f,"arm");
            Move(c.Bone("chest").position);step(44);Report("Body");
            Need(pom.Zone==2&&pom.Push>.5f,"body");
            var foot=ankle.position;
            Move(Vector3.Lerp(c.Bone("rightLowerLeg").position,ankle.position,.47f));step(44);Report("Leg");
            Need(pom.Zone==4&&ankle.position.y-foot.y>.005f,"leg");
            Up();step(75);Need(!c.Moving&&pom.Push<.01f&&Mathf.Abs(foot.y-ankle.position.y)<.001f,"return");
            ui.Toggle();step(72);Report("Close");
            var head=c.Bone("head");
            for(int side=1;side>=-1;side-=2){
                var point=head.position+c.transform.TransformVector(new Vector3(side*.062f,.009f,.052f));
                Down(point);step(45);Report(side>0?"Right":"Left");
                Need(pom.Cheek>.42f&&pom.Side==side&&pom.Zone==1,"cheek");
                Need(c.skin.GetBlendShapeWeight(c.skin.sharedMesh.GetBlendShapeIndex(side>0?"Pom_R":"Pom_L"))>30,"face weight");
                Up();step(7);if(side>0)Report("Bounce");
                step(50);Need(pom.Cheek<.001f,"reset face");
            }
            Down(head.position+Vector3.up*.157f);step(46);Report("Hair");
            Need(pom.Zone==5&&pom.HitKind==5&&pom.Push>.2f,"hair contact");
            var mpb=new MaterialPropertyBlock();c.hair.GetPropertyBlock(mpb);
            Need(mpb.GetVector("_TouchState").x>.2f&&mpb.GetColor("_Color").r>0,"material contact and dye");
            var turn=new PointerEventData(UnityEngine.Object.FindAnyObjectByType<EventSystem>()){pointerId=9,position=new Vector2(cam.pixelWidth*.85f,230)};
            var before=c.transform.rotation;
            touch.OnPointerDown(turn);turn.position=new Vector2(cam.pixelWidth*.15f,230);
            touch.OnDrag(turn);step(58);touch.OnPointerUp(turn);
            Need(Quaternion.Angle(before,c.transform.rotation)>135&&pom.Held,"two finger turn");
            Up();step(80);
            c.hair.GetPropertyBlock(mpb);Need(mpb.GetVector("_TouchState").x<.01f,"material release");
            ui.Toggle();ui.Tools(6);step(78);
            Need(!pom.Active&&!pom.Ball.gameObject.activeSelf&&!c.Moving&&!c.CloseUp,"exit");
        }
    }
}
#endif
