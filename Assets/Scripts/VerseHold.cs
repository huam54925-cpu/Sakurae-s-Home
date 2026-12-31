using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PinkCompanion {
    public sealed class VerseHold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler {
        public Action collect;
        PointerEventData press;
        float at;
        public void OnPointerDown(PointerEventData e){
            if(press!=null||e.button!=PointerEventData.InputButton.Left)return;
            press=e;at=Time.unscaledTime+.55f;
        }
        public void OnPointerUp(PointerEventData e){if(e==press)press=null;}
        public void OnPointerExit(PointerEventData e){if(e==press)press=null;}
        void OnDisable(){press=null;}
        void Update(){
            if(press==null)return;
            if(press.dragging||!press.eligibleForClick){press=null;return;}
            if(Time.unscaledTime<at)return;
            press.eligibleForClick=false;press=null;
            collect?.Invoke();
        }
    }
}
