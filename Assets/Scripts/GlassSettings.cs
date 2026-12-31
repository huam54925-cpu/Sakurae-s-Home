using UnityEngine;
using UnityEngine.UI;
namespace PinkCompanion {
    public partial class CompanionUI {
        const string GlassPaper="FFF9FBD6", GlassBorder="FFFFFFBA", GlassShadow="62263E26";
        const string PillGlass="FFF9FBCC", SakuraAccent="B8436AFF", SakuraSoft="FBE2EAE6";
        const string InkMain="4A323CFF", InkMuted="7A3C52FF", ChoicePink="FDEAF0CC", ChoiceMint="E5F3ECD4";
        const string ThemeKey="pink.sakura.theme", PaceKey="pink.sakura.pace";
        int glassMode,eveningMode;
        float IdleDelay=>eveningMode==1?42:22;
        RectTransform preferences;
        Text prefNote;
        PetalGraphic prefButton,lightIcon,cameraIcon,zoomIcon,phoneIcon,previousIcon;
        readonly Text[] themes=new Text[3],pace=new Text[3];
        public bool GlassSettings=>preferences&&preferences.gameObject.activeSelf;
        public bool NightInterface=>SakuraInk.Dark;
        void LoadAppearance(){
            glassMode=saveHouse?Mathf.Clamp(PlayerPrefs.GetInt(ThemeKey,0),0,2):0;
            eveningMode=saveHouse?Mathf.Clamp(PlayerPrefs.GetInt(PaceKey,0),0,2):0;
            SakuraInk.Dark=glassMode==2;
        }
        void RefreshAppearance(){
            bool dark=glassMode==2||glassMode==0&&Observing&&daySeconds>=DayDuration;
            if(SakuraInk.Dark==dark||!canvas)return;
            SakuraInk.Dark=dark;
            foreach(var g in canvas.GetComponentsInChildren<Graphic>(true))
                if(g is PetalGraphic||g is SakuraLabel)g.SetVerticesDirty();
        }
        PetalGraphic IconButton(RectTransform parent,string key,float x,float y,float size,string icon,
            UnityEngine.Events.UnityAction pressed,bool high=true){
            var root=RectOf(parent,key,x,y,size,size,.5f,high?1:.5f);
            var face=Shape(root,PillGlass,size*.5f,"box",1.5f);
            Click(face,pressed);
            Shape(RectOf(root,icon,0,0,38,38),InkMuted,0,icon);
            return face;
        }
        void StyleIcon(PetalGraphic face,bool active){
            face.color=C(active?SakuraAccent:PillGlass);
            face.transform.GetChild(0).GetComponent<PetalGraphic>().color=C(active?"FFFFFF":InkMuted);
        }
        void BuildPreferences(){
            preferences=RectOf(safe,"Preferences",0,0,0,0);
            preferences.anchorMin=Vector2.zero;preferences.anchorMax=Vector2.one;
            var fog=preferences.gameObject.AddComponent<Image>();fog.color=C("28182F66");
            var dismiss=preferences.gameObject.AddComponent<Button>();
            dismiss.transition=Selectable.Transition.None;dismiss.onClick.AddListener(ClosePreferences);
            var card=Tray("Options",438);
            card.SetParent(preferences,false);
            card.Find("Paper").GetComponent<PetalGraphic>().color=C("FFF9FBFC");
            card.Find("Paper").gameObject.AddComponent<Button>().transition=Selectable.Transition.None;
            Label(card,"设置",-224,168,160,54,32,InkMain);
            Pill(card,"完成",235,168,138,58,ClosePreferences,SakuraAccent,"FFFFFF",23);
            Label(card,"界面外观",0,111,598,40,24,InkMuted);
            Label(card,"夜间手动换地点后",0,-30,598,40,24,InkMuted);
            for(int i=0;i<3;i++){
                int n=i;
                themes[i]=Pill(card,new[]{"跟随昼夜","日间","夜间"}[i],(i-1)*204,56,193,62,()=>SetStyle(n),size:24);
                pace[i]=Pill(card,new[]{"空闲 22 秒","空闲 42 秒","留在原地"}[i],(i-1)*204,-86,193,62,()=>SetPace(n),size:23);
            }
            prefNote=Label(card,"",0,-164,596,69,21,InkMuted);
            preferences.gameObject.SetActive(false);
        }
        void SetStyle(int n){
            glassMode=n;RefreshAppearance();SyncSettings();
            if(saveHouse){PlayerPrefs.SetInt(ThemeKey,n);PlayerPrefs.Save();}
        }
        void SetPace(int n){
            eveningMode=n;if(eveningStay>0)eveningStay=IdleDelay;SyncSettings();
            if(saveHouse){PlayerPrefs.SetInt(PaceKey,n);PlayerPrefs.Save();}
        }
        void SyncSettings(){
            for(int i=0;i<3;i++){
                MarkTab(themes[i],i==glassMode);MarkTab(pace[i],i==eveningMode);
            }
            prefNote.text=eveningMode==2?"夜间不自动去看电视或玩电脑。\n仍可手动选活动，到睡前会正常休息。":
                "选定地点后至少停留 "+IdleDelay+" 秒，再自动换地点。\n你选的活动会先做完。";
        }
        void OpenPreferences(){
            if(ActivityOverlay||WordOpen||QuietTime||ChangingRoom||Traveling)return;
            if(!preferences)BuildPreferences();
            SyncSettings();preferences.SetAsLastSibling();preferences.gameObject.SetActive(true);
        }
        void ClosePreferences(){
            preferences.gameObject.SetActive(false);
        }
    }
}
