#if UNITY_EDITOR
using UnityEngine;
using System;

namespace PinkCompanion.EditorTools {
    public static class PhysicalChecks {
        public static void Run(CompanionUI ui,Action<int> step){
            void Need(bool ok,string why){if(!ok)throw new Exception("Physical test: "+why);}
            ui.EnterRoom(0);step(20);
            var a=ui.controller;
            var pom=a.pom;
            ui.Tools(6);step(30);
            Need(pom.Active&&pom.CollisionSphere&&pom.CollisionSphere.attachedRigidbody,"world collider");
            float initial=pom.WorldRadius;
            var point=a.mainCamera.WorldToScreenPoint(a.Bone("chest").position);
            pom.Begin(99,point);step(65);
            Debug.Log($"PHYSICS zone={pom.Zone} force={pom.LoadNewtons:F3}N pressure={pom.Push:F3} radius={pom.WorldRadius:F4} overlap={pom.MaxOverlap:F4}");
            Need(pom.Zone==2&&pom.Push>.4f&&pom.LoadNewtons>.25f,"pressure");
            Need(pom.WorldRadius>initial*.6f&&pom.WorldRadius<initial*.98f&&pom.MaxOverlap<.013f,"shell compliance");
            Need((pom.CollisionSphere.transform.position-pom.Ball.position).sqrMagnitude<.000001f,"render and collider");
            pom.End(99);step(75);
            Need(pom.LoadNewtons<.01f&&Mathf.Abs(initial-pom.WorldRadius)<.0005f,"release");
            ui.Tools(6);step(20);
            Need(!pom.CollisionSphere.gameObject.activeInHierarchy,"exit collider");

            a.FinishMeal();step(100);
            int first=ui.Outfit;
            var block=new MaterialPropertyBlock();
            for(int i=0;i<CompanionUI.OutfitCount;i++){
                a=ui.controller;
                Need(a.Fullness>.95f&&ui.Outfit==(first+i)%CompanionUI.OutfitCount,"meal switch "+a.name);
                a.dress.GetPropertyBlock(block);
                var v=block.GetVector("_MealCentre");
                var f=(Vector3)block.GetVector("_MealForward");
                var p=(Vector3)v+f*.08f;
                Need(v.w>.025f&&Vector3.Dot(a.MealPoint(p)-p,f)>.025f,"meal profile "+a.name);
                Need((a.MealPoint(p-f*.16f)-(p-f*.16f)).sqrMagnitude<.000001f,"back remains still");
                ui.GoPage(6);ui.Choose(0);step(12);
            }
            a=ui.controller;
            Need(ui.Outfit==first,"outfit restore");
            a.MealTick(22f);
            Need(a.Fullness>.1f&&a.Fullness<.9f,"meal decay");
            a.MealTick(24f);step(2);a.dress.GetPropertyBlock(block);
            Need(a.Fullness==0&&block.GetVector("_MealCentre").w==0,"meal clear");
            ui.EnterRoom(0);step(10);
            Debug.Log($"PHYSICS world contact, force release and {CompanionUI.OutfitCount} meal profiles pass");
        }
    }
}
#endif
