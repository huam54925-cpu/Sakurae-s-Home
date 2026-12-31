using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    public partial class CompanionUI {
        sealed class Usable {
            internal int room;
            internal Transform target;
            internal Renderer[] surfaces;
            internal Bounds box;
            internal string title;
            internal Action trigger;
            internal Func<bool> ready;
            internal bool Current(int scene,out Bounds b){
                b=box;
                if(scene!=room||(ready!=null&&!ready()))return false;
                if(surfaces==null)return true;
                if(!target||!target.gameObject.activeInHierarchy)return false;
                bool found=false;
                foreach(var r in surfaces){
                    if(!r||!r.enabled||r.forceRenderingOff||!r.gameObject.activeInHierarchy)continue;
                    if(!found)b=r.bounds;else b.Encapsulate(r.bounds);
                    found=true;
                }
                b.Expand(.055f);return found;
            }
        }
        readonly List<Usable> objects=new List<Usable>();
        readonly Text[] badges=new Text[7];
        readonly Usable[] shown=new Usable[7];
        RectTransform badgeLayer;
        Text hintsButton,gameShortcut;
        bool hints=true;
        public int VisibleItems {get;private set;}
        public int ObjectCount=>objects.Count;
        void RegisterItem(int room,Transform obj,string label,Action action,Func<bool> ready=null){
            if(!obj)throw new ArgumentException("Missing object "+label);
            objects.Add(new Usable{room=room,title=label,target=obj,trigger=action,ready=ready,surfaces=obj.GetComponentsInChildren<Renderer>(true)});
        }
        void RegisterSpot(int room,Vector3 world,Vector3 size,string label,Action action,Func<bool> ready=null){
            objects.Add(new Usable{room=room,title=label,box=new Bounds(world,size),trigger=action,ready=ready});
        }
        void RequestJob(DayTask job){
            if(job==DayTask.Computer){RequestComputer();return;}
            int index=Array.IndexOf(localJobs[Studio.RoomId],job);
            if(index<0||Night||ActivityOverlay||ChangingRoom)return;
            if(job==DayTask.Swim&&SeasonIndex==3&&!Observing){
                ObserveActivity(DayTask.LakeWatch);ConfirmWinterSwim();return;
            }
            if(Observing){
                if(task!=job||phase==Stage.Wander||phase==Stage.Pause)PickFromMenu(index);
            }else ObserveActivity(job);
        }
        bool Available=>!Night&&!ChangingRoom&&!(Observing&&phase==Stage.Leaving)&&!ActivityOverlay&&
            (Observing||((tool==2||tool==0)&&!controller.Moving&&!controller.Resting));
        internal static bool ClearSight(Camera cam,Ray ray,float distance){
            float cosine=Vector3.Dot(ray.direction,cam.transform.forward);
            if(cosine<=.1f)return false;
            float cutoff=Mathf.Max(0,Shader.GetGlobalFloat("_PinkClear")-cam.nearClipPlane)/cosine;
            if(distance<cutoff-.1f)return false;
            float length=distance-cutoff-.07f;
            return length<=0||!Physics.Raycast(ray.GetPoint(cutoff),ray.direction,length,(1<<8)|(1<<9),QueryTriggerInteraction.Ignore);
        }
        bool TapLifeItem(Vector2 pixel){
            if(!Available)return false;
            var cam=Studio.lens;
            var ray=cam.ScreenPointToRay(pixel);
            float nearest=float.PositiveInfinity;
            Usable best=null;
            foreach(var h in objects){
                if(!h.Current(Studio.RoomId,out var box)||!box.IntersectRay(ray,out float d)||d>=nearest||
                    !ClearSight(cam,ray,d))continue;
                best=h;nearest=d;
            }
            if(best==null)return Studio.Lake&&RippleTap(ray);
            best.trigger();return true;
        }
        void BuildInteractions(){
            BuildQuilt();
            BuildTableGame();
            badgeLayer=RectOf(safe,"Things",0,0,0,0);
            badgeLayer.anchorMin=Vector2.zero;badgeLayer.anchorMax=Vector2.one;
            badgeLayer.SetAsFirstSibling();
            for(int i=0;i<badges.Length;i++){
                int k=i;
                var t=Pill(badgeLayer,"物件"+i,0,0,137,49,()=>{
                    var hit=shown[k];
                    if(hit!=null&&Available&&hit.Current(Studio.RoomId,out _))hit.trigger();
                },"FFF8EFF0","863555",21);
                Shape(RectOf(t.transform.parent,"Pin",-51,0,15,15),"D8557C",8);
                t.rectTransform.anchoredPosition=new Vector2(11,1);
                t.rectTransform.sizeDelta=new Vector2(109,46);
                t.resizeTextForBestFit=true;t.resizeTextMinSize=15;t.resizeTextMaxSize=21;
                badges[i]=t;t.transform.parent.gameObject.SetActive(false);
            }
            hintsButton=Pill(safe,"物品提示",0,-146,156,49,()=>{
                hints=!hints;hintsButton.text=hints?"隐藏提示":"物品提示";
            },"FFF8EFE5","863555",22,null,true);
            hintsButton.text="隐藏提示";hintsButton.transform.parent.gameObject.SetActive(false);
            deskButton=Pill(cameraTray,"去书桌",221,-72,160,61,RequestComputer,"F9DAE3","8A3055",25);
            gameShortcut=Pill(cameraTray,"三子棋",221,-72,160,61,OpenBoard,"F9DAE3","8A3055",25);
            Debug.Log("INTERACT registered "+objects.Count+" scene items");
        }
        Text deskButton;
        void SyncCameraTray(){
            if(!gameShortcut)return;
            gameShortcut.transform.parent.gameObject.SetActive(Studio.Level);
            bool extra=Studio.Level||Studio.Bedroom;
            deskButton.transform.parent.gameObject.SetActive(Studio.Bedroom);
            deskButton.transform.parent.GetComponent<Button>().interactable=!controller.Moving;
            var rect=(RectTransform)startLife.transform;
            rect.sizeDelta=new Vector2(extra?423:602,60);
            rect.anchoredPosition=new Vector2(extra?-89:0,-72);
            var text=rect.GetComponentInChildren<Text>(true);
            text.rectTransform.sizeDelta=new Vector2(rect.sizeDelta.x-48,58);
        }
        void LateUpdate(){FollowUmbrella();FollowShawl(Time.deltaTime);FollowSofaPillow();UpdateHints();}
        public void UpdateHints(){
            if(!badgeLayer)return;
            bool active=!ShowDeviceActions&&!QuietTime&&!WordOpen&&!Traveling&&Studio.Free&&!PomMode&&Available&&!jobList.gameObject.activeSelf;
            if(flightTip&&flightTip.transform.parent.gameObject.activeSelf)active=false;
            hintsButton.transform.parent.gameObject.SetActive(active);
            badgeLayer.gameObject.SetActive(active&&hints);
            VisibleItems=0;
            if(!active||!hints)return;
            var cam=Studio.lens;
            float bottom=(Observing?257:tool==2?274:370)+(CarePromptVisible?78:0);
            var area=badgeLayer.rect;
            foreach(var entry in objects){
                if(!entry.Current(Studio.RoomId,out var box))continue;
                Vector3 pixel=cam.WorldToScreenPoint(box.center);
                if(pixel.z<=.15f||!cam.pixelRect.Contains(pixel))continue;
                var line=cam.ScreenPointToRay(pixel);
                if(!box.IntersectRay(line,out float d)||!ClearSight(cam,line,d))continue;
                if(TouchingCharacter(pixel)&&pixel.z>cam.WorldToScreenPoint(controller.transform.position).z-.18f)continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(badgeLayer,pixel,null,out var pt);
                var dest=new Vector2(Mathf.Clamp(pt.x,area.xMin+76,area.xMax-76),pt.y+36);
                if(dest.y<area.yMin+bottom||dest.y>area.yMax-209)continue;
                if(Studio.Flying&&dest.y<area.yMin+466&&dest.x<area.xMin+234)continue;
                bool overlaps=false;
                for(int k=0;k<VisibleItems;k++){
                    Vector2 diff=dest-((RectTransform)badges[k].transform.parent).anchoredPosition;
                    if(Mathf.Abs(diff.x)<145&&Mathf.Abs(diff.y)<57){overlaps=true;break;}
                }
                if(overlaps)continue;
                int slot=VisibleItems++;
                shown[slot]=entry;
                var label=badges[slot];var r=(RectTransform)label.transform.parent;
                label.text=wrapped&&entry.title=="披毯子"?"收起毯子":entry.title;r.anchoredPosition=dest;r.gameObject.SetActive(true);
                if(VisibleItems==badges.Length)break;
            }
            for(int i=VisibleItems;i<badges.Length;i++){
                shown[i]=null;badges[i].transform.parent.gameObject.SetActive(false);
            }
        }
    }
}