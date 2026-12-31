using UnityEngine;
using UnityEngine.EventSystems;
namespace PinkCompanion {
    public class CompanionTouch:MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IPointerClickHandler, IScrollHandler {
        public CompanionUI ui;
        int first=int.MinValue,second=int.MinValue;
        Vector2 a,b;
        bool moved;
        int lastTap=int.MinValue;
        CompanionStudio Studio=>ui.controller.studio;
        public void OnPointerDown(PointerEventData e){
            if(ui.PomMode&&!ui.WordOpen){
                moved=true;lastTap=int.MinValue;e.useDragThreshold=false;
                if(e.button==PointerEventData.InputButton.Left)ui.controller.pom.Begin(e.pointerId,e.position);
                return;
            }
            if(first==int.MinValue){ui.DecorBegin(e.position);first=e.pointerId;a=e.position;moved=Input.touchCount>1||(ui.controller.Moving&&!ui.Observing);lastTap=e.pointerId;}
            else if(second==int.MinValue){ui.DecorEnd();second=e.pointerId;b=e.position;moved=true;}
        }
        public void OnPointerUp(PointerEventData e){
            if(ui.PomMode)ui.controller.pom.End(e.pointerId);
            if(Input.touchCount>1)moved=true;
            if(first==e.pointerId){ui.DecorEnd();first=second;a=b;second=int.MinValue;}
            else if(second==e.pointerId)second=int.MinValue;
        }
        public void OnDrag(PointerEventData e){
            if(ui.WordOpen)return;
            if(ui.Traveling){ui.RotateTrip(e.delta.x/Mathf.Max(1,Screen.width));moved=true;return;}
            if(ui.PomMode){ui.controller.pom.Move(e.pointerId,e.position);return;}
            if(first!=e.pointerId&&second!=e.pointerId)return;
            moved=true;
            if(second==int.MinValue&&ui.DecorMove(e.position))return;
            float width=Mathf.Max(1,Screen.width);
            float prev=Vector2.Distance(a,b);
            if(first==e.pointerId)a=e.position;else b=e.position;
            if(second!=int.MinValue){
                if(!Studio.Free)return;
                float next=Vector2.Distance(a,b);
                if(prev>24&&next>24)Studio.Dolly(prev/next);
                Studio.Move(e.delta/(2*width),true);
            }else if(ui.WalkMode)Studio.OrbitPick(e.delta.x/width);
            else if(Studio.Free)Studio.Move(e.delta/width,Studio.PanMode);
            else ui.controller.Drag(e.delta.x/width);
        }
        public void OnScroll(PointerEventData e){if(!ui.Traveling&&!ui.WordOpen&&Studio.Free)Studio.Dolly(Mathf.Pow(.9f,e.scrollDelta.y));}
        public void OnPointerClick(PointerEventData e){
            if(e.button!=PointerEventData.InputButton.Left||moved||e.dragging||e.pointerId!=lastTap||Input.touchCount>1)return;
            lastTap=int.MinValue;
            if(!ui.Traveling&&!ui.RestMode)ui.TapGround(e.position);
        }
        void Update(){if(first!=int.MinValue&&Input.touchCount>1)moved=true;}
        void OnDisable(){first=second=int.MinValue;if(ui)ui.DecorEnd();if(ui&&ui.PomMode&&ui.controller&&ui.controller.pom)ui.controller.pom.Cancel();}
    }
}