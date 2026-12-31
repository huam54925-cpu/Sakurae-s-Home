using System;
using System.Globalization;
using UnityEngine;

namespace PinkCompanion {
    // Only foreground play is calendar time. Observation can stop without
    // stopping the seasons, and sleeping never fast-forwards this counter.
    public partial class CompanionUI {
        public const int SeasonDuration=20*60;
        const string SeasonKey="home.foreground.seconds.v2",PreviousSeasonKey="home.foreground.seconds.v1";
        // Preserve both the year and the position within the current season.
        public static double UpgradeSeasonClock(double old)=>old/900d*SeasonDuration;
        static readonly string[] seasonNames={"春季","夏季","秋季","冬季"};
        static readonly string[] lakeIntros={
            "花瓣从鸟居底下漂过去了。我们跟着它走一段？",
            "把凉鞋放在桥边吧。木板晒得暖烘烘的。",
            "今天捡的叶子，一片像手掌，一片像小船。",
            "第一场雪还没落稳，我就想叫你来看了。"
        };
        static readonly string[] wishes={
            "希望那朵落在你肩上的花，明年还认得你。",
            "希望今晚的萤火虫，肯领我们走一段夜路。",
            "想把这一湖晚霞，留给你下次心情不好的时候。",
            "希望回家的路上，你的手一直暖暖的。"
        };
        string WishLine()=>wishes[SeasonIndex];
        string LakeGreeting()=>SnowAmount>.25f?"嘘，雪落到纸灯笼上了。看，那儿留着一点白。":
            RainAmount>.2f?"听听，湖上落雨了。每一滴都画了个小圆圈。":lakeIntros[SeasonIndex];
        public double PlaySeconds { get; private set; }
        public int SeasonIndex=>(int)(PlaySeconds/SeasonDuration%4);
        public float RainAmount{get;private set;}
        public float SnowAmount{get;private set;}
        public Vector4 SeasonBlend{get;private set;}
        double savedAt;
        bool seasonReady,paused,unfocused,skipResumeFrame;
        float nightShade;
        void LoadSeasons(){
            bool upgrade=saveHouse&&!PlayerPrefs.HasKey(SeasonKey)&&PlayerPrefs.HasKey(PreviousSeasonKey);
            if(saveHouse&&double.TryParse(PlayerPrefs.GetString(upgrade?PreviousSeasonKey:SeasonKey,"0"),NumberStyles.Float,
                CultureInfo.InvariantCulture,out var value)&&value>=0&&value<1e10)
                PlaySeconds=upgrade?UpgradeSeasonClock(value):value;
            savedAt=upgrade?-1:PlaySeconds;
            seasonReady=true;LoadCare(upgrade);
            if(upgrade)SaveSeasons();
            Shader.SetGlobalVector("_PinkGateLights",new Vector4(1.429f,-12.097f,5.357f,-10.348f));
        }
        void SaveSeasons(){
            if(!seasonReady||!saveHouse||PlaySeconds==savedAt)return;
            SaveCare();
            PlayerPrefs.SetString(SeasonKey,PlaySeconds.ToString("R",CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
            savedAt=PlaySeconds;
        }
        void OnApplicationPause(bool value){
            if(Application.isBatchMode)return;
            paused=value;
            if(value)SaveSeasons();else skipResumeFrame=true;
        }
        void OnApplicationFocus(bool focus){
            if(Application.isBatchMode)return;
            unfocused=!focus;
            if(!focus)SaveSeasons();else skipResumeFrame=true;
        }
        void OnApplicationQuit()=>SaveSeasons();
        void TickSeasons(float dt){
            if(!seasonReady||paused||unfocused)return;
            if(skipResumeFrame){skipResumeFrame=false;dt=0;}
            int old=SeasonIndex;
            PlaySeconds+=Math.Max(0,dt);
            bool changed=old!=SeasonIndex;
            if(changed)clockMinute=-1;
            if(changed||WardrobePending)SeasonWardrobe();
            TickHealth(dt);
            if(changed||PlaySeconds-savedAt>=30)SaveSeasons();
            RefreshSeasonSky(dt);
        }
        // Independent, repeatable weather fronts. Scene changes cannot reroll
        // precipitation and weather never consumes the character's random stream.
        static float FrontNoise(uint n){
            unchecked{
                n=(n^61)^(n>>16);n+=n<<3;n^=n>>4;n*=0x27d4eb2d;n^=n>>15;
                return (n&65535)/65535f;
            }
        }
        void RefreshSeasonSky(float dt){
            float seconds=(float)(PlaySeconds%86400);
            int s=SeasonIndex;
            float t=Mathf.SmoothStep(0,1,((float)(PlaySeconds%SeasonDuration)-(SeasonDuration-50))/50);
            Vector4 weights=Vector4.zero;
            weights[s]=1-t;weights[(s+1)%4]=t;
            SeasonBlend=weights;
            uint band=(uint)(PlaySeconds/150);
            float local=(float)(PlaySeconds%150);
            float start=19+FrontNoise(band*3+1)*38;
            float end=start+39+FrontNoise(band*3+2)*47;
            float intensity=.57f+.43f*FrontNoise(band*3+3);
            float pulse=Mathf.SmoothStep(0,1,(local-start)/12)*Mathf.SmoothStep(0,1,(end-local)/18)*intensity;
            if(band%4!=0&&FrontNoise(band+147)>.58f)pulse=0;
            RainAmount=pulse*(weights.x*.76f+weights.y+weights.z*.41f);
            SnowAmount=pulse*weights.w;
            DrawSeasons(seconds,weights,RainAmount,SnowAmount,Observing?nightShade:0,dt);
            SyncOutdoorWeather();
        }
#if UNITY_EDITOR
        public void SetSeasonTimeForTest(double seconds){
            PlaySeconds=Math.Max(0,seconds);savedAt=PlaySeconds;SyncCareSeason();
            SeasonWardrobe();clockMinute=-1;
            RefreshSeasonSky(0);
        }
#endif
    }
}
