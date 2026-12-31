using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PinkCompanion {
    // Only a horizontal gesture begun inside a sheet changes its page.
    // Nested sliders and the 3D touch surface retain their own drag handlers.
    public sealed class SwipePager:MonoBehaviour,IBeginDragHandler,IDragHandler,IEndDragHandler {
        internal Action<int> turn;
        RectTransform sheet;
        int finger=int.MinValue;
        float shown,scale;
        bool tracking;
        void Awake(){sheet=(RectTransform)transform;}
        void MoveBy(float offset){
            if(!sheet)return;
            var p=sheet.anchoredPosition;
            p.x+=offset-shown;
            sheet.anchoredPosition=p;
            shown=offset;
        }
        public void OnBeginDrag(PointerEventData e){
            if(finger!=int.MinValue||e.button!=PointerEventData.InputButton.Left)return;
            finger=e.pointerId;tracking=true;
            scale=Mathf.Max(.1f,GetComponentInParent<Canvas>().scaleFactor);
            e.eligibleForClick=false;
        }
        public void OnDrag(PointerEventData e){
            if(finger!=e.pointerId||!tracking)return;
            Vector2 d=(e.position-e.pressPosition)/scale;
            if(Mathf.Abs(d.y)>32&&Mathf.Abs(d.x)<Mathf.Abs(d.y))tracking=false;
            if(tracking)MoveBy(Mathf.Clamp(d.x*.2f,-31,31));
        }
        public void OnEndDrag(PointerEventData e){
            if(finger!=e.pointerId)return;
            finger=int.MinValue;
            Vector2 d=(e.position-e.pressPosition)/scale;
            if(!tracking||Mathf.Abs(d.x)<59||Mathf.Abs(d.x)<1.4f*Mathf.Abs(d.y))return;
            e.eligibleForClick=false;
            int direction=d.x<0?1:-1;
            MoveBy(0);
            turn?.Invoke(direction);
            if(isActiveAndEnabled&&!Application.isBatchMode)MoveBy(direction*24);
        }
        void Update(){
            if(finger!=int.MinValue||shown==0)return;
            MoveBy(Mathf.Abs(shown)<.2f?0:shown*Mathf.Exp(-22*Time.unscaledDeltaTime));
        }
        void OnDisable(){finger=int.MinValue;tracking=false;MoveBy(0);}
    }

    public partial class CompanionUI {
        static void SwipePages(RectTransform panel,Action<int> turn){
            var pager=panel.GetComponent<SwipePager>();
            if(!pager)pager=panel.gameObject.AddComponent<SwipePager>();
            pager.turn=turn;
        }
        static int Cycle(int page,int direction,int count)=>(page+direction+count)%count;
        static void MarkTab(Text text,bool selected){
            text.color=C(selected?"FFFFFF":"88435C");
            text.transform.parent.GetComponent<PetalGraphic>().color=C(selected?"B13B64":"F9EAE9");
        }
    }
}
