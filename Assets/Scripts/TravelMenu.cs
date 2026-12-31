using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    public partial class CompanionUI {
        static readonly string[] tripKeys={"sakura_gate","seaside_train","sunflower","maple_path","snow_town"};
        static readonly string[] tripTitles={"樱山鸟居","海边电车","向日葵小径","红叶溪桥","雪灯小镇","我的照片"};
        static readonly string[] tripSeasons={"春 · 花见","夏 · 潮声","夏 · 向阳","秋 · 山行","冬 · 初灯","本地相册"};
        static readonly string[] arrivals={
            "嘘，花瓣落在相机上啦。","等那辆绿电车经过，就按快门吧。","猜猜，我和向日葵谁先转过头？",
            "桥下好像有条小鱼，快看！","那盏小灯，是不是一直在等我们？","原来你看过这样的风景。今天也带上我啦！"
        };
        static readonly string[] poseNames={"招手","比心","眨眼","祈愿","自然"};
        static readonly CompanionAction[] poses={CompanionAction.Wave,CompanionAction.Heart,CompanionAction.Peace,CompanionAction.Clasp,CompanionAction.None};
        static readonly CompanionExpression[] smiles={CompanionExpression.Smile,CompanionExpression.Laugh,CompanionExpression.Wink,CompanionExpression.Shy,CompanionExpression.Neutral};
        RectTransform tripRoot,tripIndex,tripFinder,tripFrame;
        Text tripStatus,tripHint,tripLocation,tripFrameLabel,tripGesture,tripMark;
        readonly Text[] tripCrops=new Text[3];
        readonly Texture2D[] routeThumbs=new Texture2D[5];
        int tripPoseIndex,tripTicket;
        bool useCard,waitingPicker;
        float tripMessageTime;
        public bool Traveling=>tool==10;
        RectTransform TripFill(RectTransform parent,string name){
            var r=RectOf(parent,name,0,0,0,0);
            r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;
            return r;
        }
        void BuildTrip(){
            tripRoot=TripFill(safe,"Travel");
            tripIndex=TripFill(tripRoot,"Destinations");
            Shape(RectOf(tripIndex,"Page",0,0,3600,3700),"FFF6EB").raycastTarget=true;
            var sheet=RectOf(tripIndex,"Itinerary",0,0,680,1188);
            Shape(RectOf(sheet,"Flower",-280,531,57,57),"D45C7B",0,"flower");
            Label(sheet,"旅行手账",-85,534,290,74,43,"803650");
            Pill(sheet,"回家",232,531,153,64,CloseTrip,"F6D9D7","853951",25,"home");
            Label(sheet,"挑一张车票，带小粉去看风景。",-5,457,600,60,25,"775343");
            for(int i=0;i<6;i++){
                int n=i;
                var tile=RectOf(sheet,"Ticket "+i,(i%2==0?-162:162),291-276*(i/2),309,254);
                Shape(RectOf(tile,"Shade",0,-5,307,254),"E9D7C9",25);
                Click(Shape(RectOf(tile,"Go",0,0,309,254),"FFFFFF",25),()=>SelectTrip(n));
                var print=RectOf(tile,"Print",0,26,285,170);
                if(i<5){
                    routeThumbs[i]=Resources.Load<Texture2D>("Travel/"+tripKeys[i]+"_thumb");
                    var image=print.gameObject.AddComponent<RawImage>();
                    image.texture=routeThumbs[i];image.raycastTarget=false;
                }else{
                    Shape(print,"E5EFE6",14);
                    Shape(RectOf(print,"Camera",0,17,66,64),"4B7D65",0,"view");
                    Label(print,"导入一张照片",0,-42,250,49,23,"39684F",TextAnchor.MiddleCenter);
                }
                Label(tile,tripTitles[i],-53,-91,166,47,26,"803650");
                Label(tile,tripSeasons[i],80,-91,115,46,19,"9B6D59",TextAnchor.MiddleRight);
            }
            tripStatus=Label(sheet,"拍下的照片会保存在游戏相册里。",0,-438,627,54,22,"705050",TextAnchor.MiddleCenter);
            Pill(sheet,"翻开相册",0,-520,607,77,OpenTripAlbum,"AE4065","FFFFFF",27,"book");
            tripFinder=TripFill(tripRoot,"Viewfinder");
            tripFrame=TripFill(tripFinder,"Postcard");
            void Border(float x,float y,float w,float h,float ax,float ay){
                var b=RectOf(tripFrame,"Ivory",x,y,w,h,ax,ay);
                if(w==0){b.anchorMin=new Vector2(0,ay);b.anchorMax=new Vector2(1,ay);}
                if(h==0){b.anchorMin=new Vector2(ax,0);b.anchorMax=new Vector2(ax,1);}
                Shape(b,"FFF9EB");
            }
            Border(8,0,16,0,0,.5f);Border(-8,0,16,0,1,.5f);Border(0,-8,0,16,.5f,1);Border(0,22,0,44,.5f,0);
            tripMark=Label(tripFrame,"",0,22,626,42,21,"8D4560",TextAnchor.MiddleCenter);
            tripMark.rectTransform.anchorMin=tripMark.rectTransform.anchorMax=new Vector2(.5f,0);
            Pill(tripFinder,"换地点",-244,-65,169,65,TripDestinations,"FFF9EFEF","843954",24,"swap",true);
            tripLocation=Label(tripFinder,"",0,0,1,1,24,"74354B");
            var header=RectOf(tripFinder,"Heading",0,-65,272,65,.5f,1);
            Shape(header,"FFF9EFEF",34);
            tripLocation.rectTransform.SetParent(header,false);
            tripLocation.rectTransform.sizeDelta=new Vector2(257,56);tripLocation.alignment=TextAnchor.MiddleCenter;
            Pill(tripFinder,"回家",244,-65,169,65,CloseTrip,"FFF9EFEF","843954",24,"home",true);
            var note=RectOf(tripFinder,"Quote",0,-141,592,59,.5f,1);
            Shape(note,"FFF9EFEF",29);
            tripHint=Label(note,"",0,0,568,54,22,"6A4341",TextAnchor.MiddleCenter);
            var controls=RectOf(tripFinder,"Controls",0,130,652,155,.5f,0);
            Shape(controls,"FFF8F1F2",36).raycastTarget=true;
            for(int i=0;i<3;i++){
                int n=i;
                tripCrops[i]=Pill(controls,new[]{"全身","半身","近景"}[i],-262+102*i,34,98,57,()=>SelectCrop(n),size:23);
            }
            tripFrameLabel=Pill(controls,"无框",76,34,149,57,()=>{useCard=!useCard;SyncTrip();},"F8DDE1","873456",23);
            tripGesture=Pill(controls,"换姿势",-217,-34,185,58,NextTripPose,"F7E4EB","893051",23);
            Pill(controls,"言叶",229,116,138,58,()=>OpenWords(),"FFF8F2F5","973855",23,"flower");
            Pill(controls,"相册",-49,-34,135,58,OpenTripAlbum,"F5E5D8","864352",23);
            Pill(controls,"复位",87,-34,126,58,()=>{TripAngle=0;SelectCrop(0);},"F5E5D8","864352",23);
            Pill(controls,"拍照",235,0,131,128,()=>SnapTrip(tripTitles[TripRoute],useCard),"B13A60","FFFFFF",29);
            tripFinder.gameObject.SetActive(false);
        }
        public void OpenTrip(){
            if(controller.Moving||controller.Resting||Observing||Traveling||ActivityOverlay)return;
            Panel(10);SaveSeasons();
            BuildTrip();
            tripRoot.SetAsLastSibling();
        }
        void SelectTrip(int i){
            if(!Traveling||InTripStage||waitingPicker)return;
            if(i<5){StartTrip(i,Resources.Load<Texture2D>("Travel/"+tripKeys[i]));return;}
            waitingPicker=true;
            int ticket=++tripTicket;
            TripMessage("从相册里挑一张喜欢的风景照吧。");
            TravelPhotoPicker.Pick((texture,error)=>{
                if(!this||ticket!=tripTicket||!Traveling){if(texture)Destroy(texture);return;}
                waitingPicker=false;
                if(!texture){TripMessage(error??"下次再选也可以。");return;}
                StartTrip(5,texture);
            });
        }
        void StartTrip(int i,Texture2D photo){
            if(!photo){TripMessage("没有找到这张照片。请换一张。");return;}
            StagePhoto(i,photo,i==5);
            tripIndex.gameObject.SetActive(false);tripFinder.gameObject.SetActive(true);
            tripPoseIndex=4;tripLocation.text=tripTitles[i];
            tripMark.text=tripTitles[i]+"     ·     "+System.DateTime.Now.ToString("yyyy.MM.dd");
            SyncTrip();TripMessage(arrivals[i]);
            RecordTripArrival(i);RememberVisit(i,DiaryBody(0));
        }
        #if UNITY_EDITOR
        public void TryLocalPhoto(string path){
            TravelPhotoPicker.TestRead(path,(photo,message)=>{
                if(photo)StartTrip(5,photo);
                else TripMessage(message);
            });
        }
#endif
        public void SelectCrop(int i){
            TripShot=Mathf.Clamp(i,0,2);SyncTrip();
            ComposeTrip(Studio.lens.aspect);
        }
        void SyncTrip(){
            tripFrame.gameObject.SetActive(useCard);
            tripFrameLabel.text=useCard?"明信片":"无框";
            tripGesture.text="姿势 · "+poseNames[tripPoseIndex];
            for(int i=0;i<3;i++){
                tripCrops[i].color=C(i==TripShot?"FFFFFF":"854155");
                tripCrops[i].transform.parent.GetComponent<PetalGraphic>().color=C(i==TripShot?"AB4164":"F8E6E0");
            }
        }
        void NextTripPose(){
            tripPoseIndex=(tripPoseIndex+1)%poses.Length;
            controller.Perform(poses[tripPoseIndex],smiles[tripPoseIndex],0);
            TripMessage(tripPoseIndex switch{
                0=>"站在镜头后面的你，看到我招手了吗？",
                1=>"比一颗心，照片洗出来分你一张。",
                2=>"数到三就按快门哦。一、二……",
                3=>TripRoute switch{
                    0=>"希望明年花开的时候，还能一起走这条路。",
                    1=>"许个愿，下次和你坐上那趟电车。",
                    2=>"愿天天都有这样暖洋洋的阳光。",
                    3=>"想把今天的红叶夹进书里，留到春天。",
                    4=>"希望下雪时，总有一扇亮着灯的窗等我们。",
                    _=>"希望下次能和你一起去照片里的地方。"},
                _=>"这张不用摆姿势，拍下现在的我吧。"});
            SyncTrip();
        }
        void TripMessage(string text){
            if(!tripRoot)return;
            if(InTripStage){
                tripHint.text=text;tripHint.transform.parent.gameObject.SetActive(true);tripMessageTime=4;
            }else tripStatus.text=text;
        }
        void UpdateTrip(float dt){
            if(tripMessageTime>0&&(tripMessageTime-=dt)<=0&&tripHint)tripHint.transform.parent.gameObject.SetActive(false);
        }
        void TripDestinations(){
            LeaveStage();
            tripFinder.gameObject.SetActive(false);tripIndex.gameObject.SetActive(true);
            TripMessage("再挑一张车票，还是回家歇一会儿？");
        }
        void BackFromTrip(){
            if(TripAlbumOpen){CloseTripAlbum();return;}
            if(InTripStage)TripDestinations();else CloseTrip();
        }
        void DisposeTrip(){
            tripTicket++;waitingPicker=false;
            CloseTripAlbum();
            if(stageRoot&&controller&&Studio)LeaveStage();
            if(tripRoot){tripRoot.gameObject.SetActive(false);Destroy(tripRoot.gameObject);tripRoot=null;}
            for(int i=0;i<routeThumbs.Length;i++){
                if(routeThumbs[i])Resources.UnloadAsset(routeThumbs[i]);
                routeThumbs[i]=null;
            }
        }
        public void CloseTrip(){
            if(!Traveling)return;
            DisposeTrip();Panel(0);RefreshSeasonSky(0);
            if(PendingChoices==0)Show("回来啦！下次出门，还带上那只小布袋吧。",true);
        }
    }
}
