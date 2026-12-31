using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    public partial class CompanionUI {
        RectTransform togetherTray,quietStrip;
        readonly Text[] togetherButtons=new Text[6],togetherTabs=new Text[3];
        readonly Action[] togetherActions=new Action[6];
        Text togetherLine,quietClock;
        int togetherSet;
        bool decorCamera;
        void ReleaseDecorCamera(){
            DecorEnd();
            if(decorCamera&&Studio.Free)Studio.SetFree(false);
            decorCamera=false;
        }
        public bool QuietTime {get;private set;}
        bool beforeFree;
        float quietElapsed;
        int quietSecond;
        CanvasGroup backgroundUI;
        void HideInterface(bool hide){
            if(!backgroundUI)backgroundUI=safe.gameObject.AddComponent<CanvasGroup>();
            backgroundUI.alpha=hide?0:1;
            backgroundUI.blocksRaycasts=backgroundUI.interactable=!hide;
        }
        void BuildTogether(){
            togetherTray=Tray("Together",352);
            Shape(RectOf(togetherTray,"Bloom",-282,124,45,45),"CE597D",0,"flower");
            Label(togetherTray,"一起待一会儿",-100,124,290,62,31,"8A354E");
            Pill(togetherTray,"收起",231,124,145,58,()=>Panel(0),"AB4064","FFFFFF",24);
            for(int i=0;i<3;i++){
                int k=i;
                togetherTabs[i]=Pill(togetherTray,new[]{"一起做","摆一摆","光与声"}[i],(i-1)*206,54,193,54,()=>TogetherPage(k),size:23);
            }
            for(int i=0;i<6;i++){
                int k=i;
                togetherButtons[i]=Pill(togetherTray,"活动"+i,(i%3-1)*206,-14-i/3*69,193,58,()=>togetherActions[k]?.Invoke(),"FBEAEC","874353",23);
            }
            togetherLine=Label(togetherTray,"",0,-140,607,48,21,"936075",TextAnchor.MiddleCenter);
            SwipePages(togetherTray,d=>TogetherPage(Cycle(togetherSet,d,3)));
            togetherTray.gameObject.SetActive(false);
        }
        public void OpenTogether(){
            if(Observing||Traveling||controller.Moving||RestMode||ActivityOverlay)return;
            Panel(11);TogetherPage(0);
        }
        void TogetherPage(int n){
            if(n!=1)ReleaseDecorCamera();
            togetherSet=n;DecorEnd();
            for(int i=0;i<3;i++)MarkTab(togetherTabs[i],n==i);
            int index=0;
            void Item(string label,Action act){
                var t=togetherButtons[index];
                t.transform.parent.gameObject.SetActive(true);t.text=label;
                togetherActions[index++]=act;
            }
            void Job(int room,DayTask job){
                Panel(0);
                if(room!=Studio.RoomId)EnterRoom(room);
                RequestJob(job);
            }
            if(n==0){
                Item("安静陪伴",StartQuiet);
                Item("一起写诗",()=>OpenWords("共写"));
                Item("一起翻书",()=>{Panel(0);OpenBook();});
                Item("窗边看云",()=>Job(0,DayTask.Window));
                Item("泡下午茶",()=>Job(3,DayTask.Tea));
                Item("湖边许愿",()=>Job(5,DayTask.Wish));
                togetherLine.text="轻轻左右滑，换一种陪伴。";
            }else if(n==1){
                if(!Studio.Free){Studio.SetFree(true);decorCamera=true;}
                foreach(var o in objects){
                    if(index>=3)break;
                    if(!o.Current(Studio.RoomId,out _))continue;
                    if(o.title!="开关台灯"&&(!o.target||!doors.Exists(d=>d.piece==o.target)))continue;
                    Item(o.title,()=>{o.trigger();togetherLine.text="再点一次，或拖动桌上的物件。";});
                }
                Item("上个房间",()=>SwitchDecor(-1));Item("下个房间",()=>SwitchDecor(1));
                Item("摆回原处",()=>{foreach(var d in deskDecor)if(d.room==Studio.RoomId)d.Reset();StoreDecor();togetherLine.text="小物件都回到原位了。";});
                if(index<6)Item("复位镜头",Studio.ResetCamera);
                togetherLine.text="拖动"+new[]{"明信片和毛球","书本","手机、饼干和书","信封","牙刷杯","花盆和明信片"}[Studio.RoomId]+"，滑动空白处转动镜头。";
            }else{
                Item("晨光",()=>Ambience(.97f,.32f,-56,23,"晨光落在了窗边。"));
                Item("午后",()=>Ambience(1.13f,.07f,-18,58,"晒一小会儿太阳吧。"));
                Item("暮色",()=>Ambience(.68f,.85f,64,12,"影子变长了。"));
                Item("月光",()=>Ambience(.43f,-.81f,45,38,"留一点光，刚好看见你。"));
                Item("自然光",()=>{Studio.ResetLight();Studio.Save();SyncLight();togetherLine.text="恢复原来的光线了。";});
                if (music.HasLibrary) Item("一起听歌",()=>{songPage=music.Group;Panel(5);});
                togetherLine.text=music.HasLibrary ? "选一束光，也可以去挑首歌。" : "选一束光。";
            }
            for(;index<6;index++)togetherButtons[index].transform.parent.gameObject.SetActive(false);
        }
        void Ambience(float power,float tint,float direction,float altitude,string line){
            Studio.SetLight(0,power);Studio.SetLight(1,tint);Studio.SetLight(2,direction);Studio.SetLight(3,altitude);
            Studio.Save();SyncLight();togetherLine.text=line;
        }
        void SwitchDecor(int d){
            EnterRoom(Cycle(Studio.RoomId,d,HomeRooms));Panel(11);TogetherPage(1);
        }
        public void StartQuiet(){
            if(WordOpen||QuietTime||Observing||Traveling||ActivityOverlay||controller.Moving||swapping||leavingRest||approach!=0)return;
            if(!RestMode&&tool!=0&&tool!=11)return;
            if(tool==11)Panel(0);
            QuietTime=true;beforeFree=Studio.Free;
            if(!Studio.Free)Studio.SetFree(true);
            quietElapsed=0;quietSecond=-1;RevealLine();
            HideInterface(true);
            if(!quietStrip){
                quietStrip=RectOf(canvas.transform,"Quiet",0,0,0,0);
                var bar=RectOf(quietStrip,"Pause",0,66,330,64,.5f,0);
                Shape(bar,"FFF9F3DD",32).raycastTarget=true;
                quietClock=Label(bar,"",-72,0,148,48,23,"88425F",TextAnchor.MiddleCenter);
                Pill(bar,"结束陪伴",78,0,154,55,EndQuiet,"A43F61","FFFFFF",22);
            }
            quietStrip.SetAsLastSibling();quietStrip.gameObject.SetActive(true);QuietTick(0,0);
        }
        void QuietTick(float dt,float real){
            quietStrip.anchorMin=safe.anchorMin;quietStrip.anchorMax=safe.anchorMax;
            quietStrip.anchoredPosition=safe.anchoredPosition;
            if(!paused&&!unfocused)quietElapsed+=Mathf.Min(.5f,real);
            int secs=(int)quietElapsed;
            if(quietSecond!=secs){quietSecond=secs;quietClock.text=$"{secs/60:00} : {secs%60:00}";}
            // Preserve the pose, current outfit and care window while the UI is hidden.
            TickFurnishings(dt);QuiltTick(dt);
            if(RestMode)RestTick(dt);
        }
        public void EndQuiet(){
            if(!QuietTime)return;
            QuietTime=false;quietStrip.gameObject.SetActive(false);
            if(!beforeFree)Studio.SetFree(false);
            HideInterface(false);Refresh();RefreshCarePrompt();
        }

        sealed class DecorItem {
            public Transform item;
            public int room;
            public string key;
            public Vector3 origin;
            public Quaternion rotation;
            public float span;
            public void Reset(){item.SetPositionAndRotation(origin,rotation);}
            public void Place(float dx,float dz,float angle){
                var offset=Vector2.ClampMagnitude(new Vector2(dx,dz),span);
                item.SetPositionAndRotation(origin+new Vector3(offset.x,0,offset.y),
                    Quaternion.AngleAxis(Mathf.Clamp(angle,-40,40),Vector3.up)*rotation);
            }
        }
        readonly List<DecorItem> deskDecor=new List<DecorItem>();
        DecorItem dragging;
        Vector3 dragOffset;
        Plane dragPlane;
        bool decorChanged;
        void AddDecor(Transform item,string name,int room){
            var d=new DecorItem{item=item,key="home.prop.12."+room+"."+name,origin=item.position,room=room,
                rotation=item.rotation,span=room==2?.11f:room==1?.045f:room==3?.074f:.035f};
            deskDecor.Add(d);
            if(saveHouse)d.Place(PlayerPrefs.GetFloat(d.key+".x"),PlayerPrefs.GetFloat(d.key+".z"),PlayerPrefs.GetFloat(d.key+".r"));
        }
        void StoreDecor(){
            if(!saveHouse)return;
            foreach(var d in deskDecor){
                if(!d.item||d.room!=Studio.RoomId)continue;
                var delta=d.item.position-d.origin;
                PlayerPrefs.SetFloat(d.key+".x",delta.x);PlayerPrefs.SetFloat(d.key+".z",delta.z);
                PlayerPrefs.SetFloat(d.key+".r",Mathf.DeltaAngle(0,(d.item.rotation*Quaternion.Inverse(d.rotation)).eulerAngles.y));
            }
            PlayerPrefs.Save();
        }
        internal void DecorBegin(Vector2 screen){
            DecorEnd();
            if(tool!=11||togetherSet!=1||WordOpen||QuietTime)return;
            Ray ray=Studio.lens.ScreenPointToRay(screen);
            float distance=float.PositiveInfinity;
            foreach(var d in deskDecor){
                if(d.room!=Studio.RoomId||!d.item)continue;
                var obj=objects.Find(o=>o.target==d.item);
                if(obj==null||!obj.Current(Studio.RoomId,out var b)||!b.IntersectRay(ray,out float t)||t>=distance||!ClearSight(Studio.lens,ray,t))continue;
                var plane=new Plane(Vector3.up,d.item.position);
                if(!plane.Raycast(ray,out var at))continue;
                distance=t;dragPlane=plane;dragging=d;dragOffset=d.item.position-ray.GetPoint(at);
            }
        }
        internal bool DecorMove(Vector2 pixel){
            if(dragging==null||tool!=11||togetherSet!=1||Studio.RoomId!=dragging.room)return false;
            Ray ray=Studio.lens.ScreenPointToRay(pixel);
            if(dragPlane.Raycast(ray,out float at)){
                Vector3 offset=ray.GetPoint(at)+dragOffset-dragging.origin;
                dragging.Place(offset.x,offset.z,offset.x*340);
                decorChanged=true;
            }
            return true;
        }
        internal void DecorEnd(){
            if(decorChanged)StoreDecor();
            dragging=null;decorChanged=false;
        }
    }
}
