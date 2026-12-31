using UnityEngine;

namespace PinkCompanion {
    public partial class CompanionUI {
        static readonly int GlowPoint=Shader.PropertyToID("_PinkScreenPoint");
        static readonly int GlowTint=Shader.PropertyToID("_PinkScreenTint");
        static readonly int LampFill=Shader.PropertyToID("_PinkLampFill");
        bool hasEveningLight;
        Vector3 displayBounce;

        // Radius and tint depend on the size of the actual display. These are
        // shared by all outfits, the furniture and both room shaders. No extra
        // camera, shadow caster, GPU readback or per-material instance.
        void TickEveningLight(float dt){
            bool bedroom=Studio.Bedroom;
            float dark=Observing&&atmosphere&&atmosphere.gameObject.activeSelf?nightShade:0;
            bool tv=Studio.Level&&TVOn;
            bool desktop=bedroom&&DesktopActive;
            float lamp=bedroom&&readingLight?lampLevel:0;
            if(dark<=.001f||(!tv&&!desktop&&lamp<=0)){
                ClearEveningLight();
                return;
            }
            Vector3 lampPos=lamp>0?readingLight.transform.position:Vector3.zero;
            Shader.SetGlobalVector(LampFill,new Vector4(lampPos.x,lampPos.y,lampPos.z,lamp*dark));
            if(tv||desktop){
                Vector3 p=tv?screen.transform.position:DesktopScreenCenter;
                float radius=tv?5.8f:1.7f;
                Shader.SetGlobalVector(GlowPoint,new Vector4(p.x,p.y,p.z,1/(radius*radius)));
                float t=controller.activityTime;
                // Slow shifts from sky to water, never a strobe.
                float sky=.5f+.36f*Mathf.Sin(t*.84f)+.14f*Mathf.Sin(t*1.71f);
                var rgb=tv?Vector3.Lerp(new Vector3(.23f,.43f,.54f),
                    TVTrainSelected?new Vector3(.46f,.37f,.36f):new Vector3(.37f,.42f,.51f),sky):
                    Vector3.Lerp(new Vector3(.16f,.28f,.39f),new Vector3(.26f,.29f,.38f),sky);
                if(tv)rgb=playingChannel switch{
                    2=>Vector3.Lerp(new Vector3(.28f,.29f,.41f),new Vector3(.55f,.36f,.21f),sky),
                    3=>Vector3.Lerp(new Vector3(.49f,.31f,.20f),new Vector3(.62f,.42f,.25f),sky),
                    4=>Vector3.Lerp(new Vector3(.13f,.34f,.55f),new Vector3(.27f,.45f,.62f),sky),
                    _=>rgb
                };
                rgb*=dark;
                displayBounce=Vector3.Lerp(displayBounce,rgb,1-Mathf.Exp(-dt*9f));
                Shader.SetGlobalVector(GlowTint,new Vector4(displayBounce.x,displayBounce.y,displayBounce.z,dark));
            }else{
                displayBounce=Vector3.zero;
                Shader.SetGlobalVector(GlowPoint,Vector4.zero);
                Shader.SetGlobalVector(GlowTint,Vector4.zero);
            }
            hasEveningLight=true;
        }
        void ClearEveningLight(){
            if(!hasEveningLight)return;
            hasEveningLight=false;
            displayBounce=Vector3.zero;
            Shader.SetGlobalVector(GlowPoint,Vector4.zero);
            Shader.SetGlobalVector(GlowTint,Vector4.zero);
            Shader.SetGlobalVector(LampFill,Vector4.zero);
        }
        void OnDisable()=>ClearEveningLight();
    }
}
