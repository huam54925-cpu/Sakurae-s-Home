using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;

namespace PinkCompanion {
    public partial class CompanionUI {
        public GameObject[] items;
        public Texture2D phoneWallpaper;
        public VideoClip trainClip;
        readonly Dictionary<string,GameObject> goods=new Dictionary<string,GameObject>();
        VideoPlayer train;
        public static readonly string[] EveningFilms={"RainyLastTrain","BakeryMorning","MoonAquarium"};
        int nextChannel=-1,playingChannel=-1;
        public string TVTitle=>playingChannel switch{
            0=>"海边电车",1=>"夕阳帆船",2=>"雨夜末班车",3=>"面包店的早班",4=>"月光水族馆",_=>"电视已关"
        };
        bool TVTrainSelected=>TVOn&&playingChannel==0;
        string TVLine=>playingChannel switch{
            0=>"快看，电车追上那朵云了。",
            2=>"雨停之前，最后一班车会来吗？",
            3=>"那只最小的面包，醒得好慢呀。",
            4=>"小水母追上去啦。它们总是一前一后。",
            _=>"海面像铺了一层碎金子。"
        };
        Transform lakePot,remotePhone;
        Renderer phoneScreen;
        Transform PlaceItem(string key,Transform parent,Vector3 pos,Quaternion rotation){
            if(!goods.TryGetValue(key,out var prefab))throw new InvalidOperationException("Missing prop "+key);
            var item=Instantiate(prefab,parent,false).transform;
            item.name=key;
            item.localPosition=pos;
            item.localRotation=rotation;
            return item;
        }
        void FurnishHome(){
            foreach(var prefab in items)goods.Add(prefab.name,prefab);
            void Hit(int room,DayTask job,Vector3 center,Vector3 size)=>RegisterSpot(room,center,size,JobName(job),()=>RequestJob(job));
            Transform Decor(GameObject room,int id,DayTask job,string name,Vector3 point,float yaw=0,float tilt=0){
                var obj=PlaceItem(name,room.transform,room.transform.InverseTransformPoint(point),Quaternion.Inverse(room.transform.rotation)*Quaternion.Euler(tilt,yaw,0));
                if(name=="Postcard_01"||name=="Book_01"||name=="Phone_01"||name=="Envelope_01"||name=="ToothbrushCup_01"||name=="Furball_01"||name=="PottedPlant_01"||name=="Cookie_01_Full")
                    AddDecor(obj,name,id);
                if(name=="Furball_01")RegisterItem(id,obj,"玩毛球",()=>{if(Observing){PlayerChoice();Schedule(DayTask.PlayPom);}else if(Studio.Free)ObserveActivity(DayTask.PlayPom);else Tools(6);});
                else if(name=="Book_01")RegisterItem(id,obj,"翻书",OpenBook);
                else if(name=="Phone_01")RegisterItem(id,obj,"小粉手机",OpenPhone);
                else if(job==DayTask.Eat){
                    var food=PrepareSnack(obj,name);
                    RegisterItem(id,obj,SnackLabel(name),()=>RequestMeal(food));
                }
                else if(job!=DayTask.None)RegisterItem(id,obj,JobName(job),()=>RequestJob(job));
                return obj;
            }
            Decor(Studio.kitchen,3,DayTask.Cook,"SmallBowl_01",new Vector3(.456f,.928f,-.805f));
            Decor(Studio.kitchen,3,DayTask.Eat,"ButterToast_01",new Vector3(-.273f,.928f,-.787f),13);
            Decor(Studio.kitchen,3,DayTask.Eat,"Strawberry_01",new Vector3(-.446f,.928f,-.784f),-19);
            Decor(Studio.kitchen,3,DayTask.Eat,"Pudding_01",new Vector3(.018f,.823f,2.53f),-12);
            Decor(Studio.kitchen,3,DayTask.Write,"Envelope_01",new Vector3(-.425f,.823f,2.595f),12);
            // The imported coffee table already has a remote on its near edge.
            Hit(2,DayTask.Television,new Vector3(2.22f,.716f,.28f),new Vector3(.135f,.105f,.36f));
            remotePhone=Decor(Studio.level,2,DayTask.Phone,"Phone_01",new Vector3(1.57f,.695f,.05f),8,-90);
            foreach(var part in remotePhone.GetComponentsInChildren<Renderer>(true)){
                if(part.name!="Screen")continue;
                phoneScreen=part;
                if(part.bounds.center.y<remotePhone.position.y)remotePhone.Rotate(Vector3.up,180,Space.Self);
                break;
            }
            SyncPhonePrint();
            Decor(Studio.level,2,DayTask.Phone,"Book_01",new Vector3(2.95f,.692f,.19f),5);
            Decor(Studio.level,2,DayTask.Television,"Cookie_01_Full",new Vector3(2.45f,.692f,-.25f),10);
            Decor(Studio.sunroom,0,DayTask.Stretch,"Furball_01",new Vector3(.675f,.51f,-1.282f));
            Decor(Studio.sunroom,0,DayTask.Window,"Postcard_01",new Vector3(.503f,.51f,-1.26f),-9);
            Decor(Studio.bedroom,1,DayTask.Computer,"Book_01",new Vector3(2.57f,.69f,-1.86f),10);
            Decor(Studio.bedroom,1,DayTask.Computer,"StickyNote_01",new Vector3(2.55f,.716f,-1.823f),-12);
            Decor(Studio.bath,4,DayTask.Wash,"ToothbrushCup_01",new Vector3(.434f,1.14f,-1.709f),-14);
            Decor(Studio.lake,5,DayTask.WaterPlant,"SideTable_01",new Vector3(-2.30f,.004f,-.85f));
            lakePot=Decor(Studio.lake,5,DayTask.WaterPlant,"PottedPlant_01",new Vector3(-2.3f,.524f,-.866f));
            Decor(Studio.lake,5,DayTask.LakeWatch,"Postcard_01",new Vector3(-2.31f,.5245f,-.72f),-7);
            Hit(5,DayTask.Wish,new Vector3(3.45f,1.53f,-11.35f),new Vector3(1.05f,1.60f,.84f));
            Hit(2,DayTask.Television,new Vector3(2.325f,1.355f,-2.065f),new Vector3(1.31f,.745f,.035f));
            Hit(3,DayTask.Tea,new Vector3(.067f,.95f,-.774f),new Vector3(.29f,.2f,.21f));
            Hit(4,DayTask.Laundry,new Vector3(-2.028f,1.164f,.42f),new Vector3(.15f,.31f,.25f));
            Hit(4,DayTask.Mirror,new Vector3(0,1.773f,-1.92f),new Vector3(1.12f,.71f,.12f));
            Hit(4,DayTask.Wash,new Vector3(0,1.16f,-1.7f),new Vector3(1,.4f,.47f));
            RegisterSpot(1,CharacterCompanionController.BedCentre+Vector3.up*.045f,new Vector3(.83f,.15f,.98f),"小睡",()=>{
                CareJob(Cold?DayTask.Recover:DayTask.Nap);
            },()=>Studio.Free);
            Hit(4,DayTask.Toilet,new Vector3(-1.469f,.50f,1.17f),new Vector3(.61f,.91f,.67f));
            Hit(4,DayTask.Laundry,new Vector3(1.017f,.70f,1.318f),new Vector3(.645f,1.57f,.79f));
            Hit(4,DayTask.Shower,new Vector3(-1.49f,1.13f,-1.40f),new Vector3(.86f,2,.87f));
        }
        // Channel 1 is always available. Its animated sea also covers decoder startup.
        void TrainTV(bool on){
            if(!screen)return;
            if(train){train.sendFrameReadyEvents=false;train.Stop();}
            screen.GetComponent<Renderer>().SetPropertyBlock(null);
            playingChannel=-1;
            if(!on)return;
            if(nextChannel<0)nextChannel=AwakeEvening?2:3;
            for(int i=0;i<2+EveningFilms.Length;i++){
                int n=nextChannel;
                nextChannel=(n+1)%(2+EveningFilms.Length);
                if(n==1){playingChannel=1;return;}
                string path=null;
                VideoClip clip=trainClip;
                if(n>=2){
                    string id=EveningFilms[n-2];
                    path=System.IO.Path.Combine(Application.persistentDataPath,"TV",id+".mp4");
                    if(!System.IO.File.Exists(path)){
                        path=null;clip=Resources.Load<VideoClip>("TV/"+id);
                    }
                }
                if(!clip&&path==null)continue;
                if(!train){
                    train=screen.AddComponent<VideoPlayer>();
                    train.playOnAwake=false;train.isLooping=true;train.waitForFirstFrame=true;
                    train.audioOutputMode=VideoAudioOutputMode.None;train.renderMode=VideoRenderMode.APIOnly;
                    train.frameReady+=ShowTrain;
                    train.errorReceived+=(p,message)=>{
                        p.sendFrameReadyEvents=false;
                        screen.GetComponent<Renderer>().SetPropertyBlock(null);
                        if(TVOn){playingChannel=1;if(SeatAtTV)activityText.text=TVLine;}
                        Debug.LogWarning("TV switched to the ferry. "+message);
                    };
                }
                playingChannel=n;
                if(path!=null){train.source=VideoSource.Url;train.url=path;}
                else{train.source=VideoSource.VideoClip;train.clip=clip;}
                train.sendFrameReadyEvents=true;train.Play();
                return;
            }
        }
        void ShowTrain(VideoPlayer player,long frame){
            if(!player.texture||!TVOn)return;
            var block=new MaterialPropertyBlock();
            block.SetTexture("_Film",player.texture);
            block.SetFloat("_Programme",2);
            screen.GetComponent<Renderer>().SetPropertyBlock(block);
            player.sendFrameReadyEvents=false;
        }
    }
}
