using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    public partial class CompanionUI {
        public CompanionMusic music;
        RectTransform musicTray;
        Slider musicVolume;
        Text muteButton,levelLabel,nowPlaying,followMusic,songPageLabel;
        readonly Text[] playlist=new Text[CompanionMusic.GroupSize];
        int songPage;
        public int SongPage=>songPage;
        void BuildMusic(){
            music.Init();
            music.GroupChanged+=OnMusicGroupChanged;
            Pill(indexTray,"音乐",83,154,151,58,()=>{songPage=music.Group;Panel(5);},"FAD4E6","953D68",24,"music");
            musicTray=Tray("Music",548);
            musicTray.Find("Paper").GetComponent<PetalGraphic>().color=C("FFF7FBFC");
            if (!music.HasLibrary) {
                Label(musicTray,"音乐",0,155,480,70,32,"96365D",TextAnchor.MiddleCenter);
                Label(musicTray,"公开版未收录背景音乐。",0,36,580,100,27,"813251",TextAnchor.MiddleCenter);
                Pill(musicTray,"完成",0,-135,230,62,()=>Panel(0),"B13A67","FFFFFF",24);
                return;
            }
            nowPlaying=Label(musicTray,"",-133,219,349,55,26,"96365D");
            nowPlaying.resizeTextForBestFit=true;nowPlaying.resizeTextMinSize=17;nowPlaying.resizeTextMaxSize=26;
            nowPlaying.horizontalOverflow=HorizontalWrapMode.Wrap;nowPlaying.verticalOverflow=VerticalWrapMode.Truncate;
            muteButton=Pill(musicTray,"静音",111,219,116,57,()=>{music.ToggleMute();SyncMusic();},"F9DCEA","883257",23);
            Pill(musicTray,"完成",241,219,125,57,()=>Panel(0),"B13A67","FFFFFF",23);
            followMusic=Pill(musicTray,"跟随场景",-86,146,433,62,music.FollowOrNextGroup,"FCE3EF","843456",23,"swap");
            Pill(musicTray,"下一曲",225,146,159,62,music.NextTrack,"F8DDE5","8F3555",23);
            for(int i=0;i<CompanionMusic.GroupSize;i++){
                int slot=i;
                var label=Pill(musicTray,CompanionMusic.Titles[i],i%2==0?-154:154,
                    73-(i/2)*70,293,60,()=>music.Select(songPage*CompanionMusic.GroupSize+slot),
                    "FCE3EF","843456",23,"music");
                label.resizeTextForBestFit=true;label.resizeTextMinSize=17;label.resizeTextMaxSize=23;
                label.verticalOverflow=VerticalWrapMode.Truncate;
                playlist[i]=label;
            }
            void Browse(int step){
                songPage=(songPage+step+CompanionMusic.Pages)%CompanionMusic.Pages;
                SyncMusic();
            }
            SwipePages(musicTray,Browse);
            Pill(musicTray,"上一页",-208,-141,186,56,()=>Browse(-1),"F9E8EC","893D59",23);
            songPageLabel=Label(musicTray,"",0,-141,223,56,22,"874659",TextAnchor.MiddleCenter);
            Pill(musicTray,"下一页",208,-141,186,56,()=>Browse(1),"F9E8EC","893D59",23);
            Label(musicTray,"音量",-260,-216,90,54,24,"813251");
            var bar=RectOf(musicTray,"Music volume",-14,-216,370,64);
            bar.gameObject.AddComponent<Image>().color=Color.clear;
            Shape(RectOf(bar,"Track",0,0,370,10),"F2C8DCAA",5);
            var thumb=RectOf(bar,"Thumb",0,0,36,-28);
            Shape(thumb,"C94376",18);
            Shape(RectOf(thumb,"Center",0,0,14,14),"FFFAFC",7);
            musicVolume=bar.gameObject.AddComponent<Slider>();
            musicVolume.handleRect=thumb;
            musicVolume.transition=Selectable.Transition.None;
            musicVolume.navigation=new Navigation{mode=Navigation.Mode.None};
            musicVolume.onValueChanged.AddListener(value=>{if(tool==5&&!Mathf.Approximately(music.Volume,value)){music.SetVolume(value);SyncMusic();}});
            levelLabel=Label(musicTray,"",246,-216,110,54,23,"96365D",TextAnchor.MiddleRight);
        }
        void OnMusicGroupChanged(){
            if(tool==5){songPage=music.Group;SyncMusic();}
        }
        void SyncMusic(){
            if (!music.HasLibrary) return;
            bool silent=music.Muted||music.Volume<=0;
            nowPlaying.text=(silent?"静音中":"播放中")+" · "+CompanionMusic.Titles[music.Current];
            muteButton.text=silent?"开启":"静音";
            musicVolume.SetValueWithoutNotify(music.Volume);
            levelLabel.text=Mathf.RoundToInt(music.Volume*100)+"%";
            songPageLabel.text=$"{songPage+1} / {CompanionMusic.Pages}   ·   共 {CompanionMusic.Titles.Length} 首";
            void Style(Text label,string icon,bool on){
                label.color=C(on?"FFFFFF":"843456");
                var pill=label.transform.parent;
                pill.GetComponent<PetalGraphic>().color=C(on?"AF3666":"FCE3EF");
                pill.Find(icon).GetComponent<PetalGraphic>().color=label.color;
            }
            followMusic.text=music.Mode<0?"跟随场景 · 换一首":"单曲循环 · 恢复跟随场景";
            Style(followMusic,"swap",music.Mode<0);
            for(int i=0;i<playlist.Length;i++){
                int track=songPage*CompanionMusic.GroupSize+i;
                var label=playlist[i];
                var pill=label.transform.parent;
                bool visible=track<CompanionMusic.Titles.Length;
                pill.gameObject.SetActive(visible);
                if(!visible)continue;
                label.text=$"{track+1:00}  {CompanionMusic.Titles[track]}";
                Style(label,"music",music.Current==track);
            }
        }
    }
}
