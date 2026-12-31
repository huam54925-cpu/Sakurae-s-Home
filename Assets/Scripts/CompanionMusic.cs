using UnityEngine;

namespace PinkCompanion {
    [DisallowMultipleComponent]
    public sealed class CompanionMusic : MonoBehaviour {
        public AudioClip[] tracks;
        public bool HasLibrary => tracks != null && tracks.Length == Titles.Length;
        // 0..11 are persistent song ids used in older save files.
        public const int GroupSize=6;
        public static readonly string[] Titles={
            "Summer","Innocent","风之甬道","红猪","魔女宅急便","那个夏天",
            "龙猫","花火","风之谷","生辰","天人的音乐","Ballade",
            "春天","沉默的爱","Ashitaka and San","人生的旋转木马","悬崖上的波妞","乡愁",
            "东风","天使的春天","幽灵公主","怀旧电影","Kids Return","Departures",
            "生命之风","Water Traveller","梦游亚细亚","Madness"};
        // Calibrated from the integrated loudness of the local FLAC files.
        // The original room, reading and sleep gains are retained.
        static readonly float[] gains={
            .54f,1f,.78f,1f,.60f,.50f,.49f,.94f,.94f,.48f,.54f,.46f,
            .91f,.41f,.80f,.57f,.60f,.85f,.48f,.53f,.50f,.79f,.46f,.64f,.67f,.40f,.53f,.55f};
        static readonly int[] roomSongs={0,1,3,4,1,0};
        static readonly int[] starts={0,1,2,3,4,5,12,16,19,14,23,25};
        readonly int[] cursors=(int[])starts.Clone();
        readonly int[] positions=new int[Titles.Length];
        const float Fade=1.25f;
        const string Prefix="music.";
        // Only the current and outgoing stream ever have an active decoder.
        readonly AudioSource[] players=new AudioSource[2];
        readonly int[] song={-1,-1};
        readonly float[] levels=new float[2];
        readonly bool[] completed=new bool[2];
        public event System.Action GroupChanged;
        int home,route=-1;
        int Context=>route<0?home:GroupSize+route;
        float master;
        bool initialized;
        public int Mode {get;private set;}=-1;
        public float Volume {get;private set;}=.36f;
        public bool Muted {get;private set;}
        public int Current=>Mode<0?cursors[Context]:Mode;
        public int Group=>Current/GroupSize;
        public static int Pages=>(Titles.Length+GroupSize-1)/GroupSize;
        public void Init(){
            if(initialized)return;
            initialized=true;
            if(!Application.isPlaying || !HasLibrary)return;
            if(!Application.isBatchMode){
                Mode=Mathf.Clamp(PlayerPrefs.GetInt(Prefix+"mode",-1),-1,Titles.Length-1);
                Volume=Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix+"level",.36f));
                Muted=PlayerPrefs.GetInt(Prefix+"mute",0)!=0;
            }
            for(int i=0;i<players.Length;i++){
                var player=players[i]=gameObject.AddComponent<AudioSource>();
                player.playOnAwake=false;player.volume=0;player.loop=true;
                player.spatialBlend=0;player.dopplerLevel=0;
            }
        }
        public void SetContext(bool bedroom,bool reading)=>SetSceneMusic(bedroom?1:0,reading,false);
        public void SetSceneMusic(int room,bool story,bool resting){
            int slot=room>=0&&room<roomSongs.Length?roomSongs[room]:0;
            home=resting?5:story?2:slot;
        }
        public void SetTravelMusic(int destination){
            route=destination>=0&&destination<starts.Length-GroupSize?destination:-1;
        }
        public void Select(int mode){
            Mode=Mathf.Clamp(mode,-1,Titles.Length-1);
            GroupChanged?.Invoke();
        }
        // Visit the related room recordings first. After the incomplete last
        // row, advance to the next column, covering all 28 recordings once.
        public void NextTrack(){
            if(Mode>=0){Select((Mode+1)%Titles.Length);return;}
            int next=Current+GroupSize;
            cursors[Context]=next<Titles.Length?next:(Current+1)%GroupSize;
            GroupChanged?.Invoke();
        }
        public void FollowOrNextGroup(){
            if(Mode<0){NextTrack();return;}
            cursors[Context]=starts[Context];Select(-1);
        }
        public void ToggleMute(){
            if(Volume<=0){Volume=.36f;Muted=false;}
            else Muted=!Muted;
        }
        public void SetVolume(float level){Volume=Mathf.Clamp01(level);Muted=false;}
        public void Save(){
            if(!initialized||!HasLibrary||!Application.isPlaying||Application.isBatchMode)return;
            PlayerPrefs.SetInt(Prefix+"mode",Mode);
            PlayerPrefs.SetFloat(Prefix+"level",Volume);
            PlayerPrefs.SetInt(Prefix+"mute",Muted?1:0);
            PlayerPrefs.Save();
        }
        void OnApplicationPause(bool pause){if(pause)Save();}
        void OnApplicationQuit()=>Save();
        void Release(int i){
            if(song[i]<0)return;
            var src=players[i];
            if(completed[i])positions[song[i]]=0;
            else if(src.isPlaying)positions[song[i]]=src.timeSamples;
            src.Stop();src.clip=null;song[i]=-1;completed[i]=false;levels[i]=0;
        }
        int Play(int id){
            for(int j=0;j<2;j++)if(song[j]==id&&!completed[j])return j;
            int i=song[0]==id?0:song[1]==id?1:levels[0]<=levels[1]?0:1;
            Release(i);
            var src=players[i];
            song[i]=id;src.volume=0;src.clip=tracks[id];
            if(positions[id]>0)src.timeSamples=Mathf.Min(positions[id],src.clip.samples-1);
            src.Play();
            return i;
        }
        void Update(){
            if(!initialized||tracks==null||tracks.Length!=Titles.Length)return;
            float dt=Mathf.Min(.10f,Time.unscaledDeltaTime);
            master=Mathf.MoveTowards(master,Muted?0:Volume,dt*3f);
            if(master==0){Release(0);Release(1);return;}
            int voice=Play(Current);
            var playing=players[voice];
            if(Mode<0&&!Muted&&Volume>0&&playing.isPlaying&&
                playing.timeSamples>=playing.clip.samples-playing.clip.frequency*Fade){
                completed[voice]=true;
                NextTrack();
                voice=Play(Current);
            }
            for(int i=0;i<2;i++){
                if(song[i]<0)continue;
                levels[i]=Mathf.MoveTowards(levels[i],i==voice?1:0,dt/Fade);
                players[i].volume=master*levels[i]*gains[song[i]];
                if(levels[i]<=0)Release(i);
            }
        }
    }
}
