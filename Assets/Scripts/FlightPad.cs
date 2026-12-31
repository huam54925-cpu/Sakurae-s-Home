using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PinkCompanion {
    public partial class CompanionStudio {
        internal bool RestCamera;
        public bool Flying {get;private set;}
        Vector3 eye;
        float pan,tilt;
        bool placeEye;
        public void SetFlight(bool value){
            Flying=value&&(Observing||RestCamera);
            if(!Flying)lens.fieldOfView=2*Mathf.Atan(.36f)*Mathf.Rad2Deg;
            if(Flying){
                eye=Constrain(lens.transform.position);
                pan=lens.transform.eulerAngles.y;
                tilt=Mathf.DeltaAngle(0,lens.transform.eulerAngles.x);
                placeEye=false;
                RenderFlight();
            }
        }
        public void ResetFlight(){placeEye=true;}
        void Steer(Vector2 d,bool translate){
            if(translate){
                eye=Constrain(eye-Quaternion.Euler(tilt,pan,0)*new Vector3(d.x,d.y,0)*2.8f);
            }else{
                pan=Mathf.Repeat(pan+d.x*208f,360f);
                tilt=Mathf.Clamp(tilt-d.y*146f,-82,82);
            }
        }
        public void Travel(Vector3 shift){
            if(Flying)eye=Constrain(eye+Quaternion.Euler(0,pan,0)*shift);
        }
        Vector3 Constrain(Vector3 p){
            if(Park)return new Vector3(Mathf.Clamp(p.x,-9,9),Mathf.Clamp(p.y,.16f,13),Mathf.Clamp(p.z,-11.8f,11.8f));
            p.y=Mathf.Clamp(p.y,Lake?LakeCameraFloor(p):.145f,Lake?8:2.84f);
            if(Lake){
                p.x=Mathf.Clamp(p.x,-9,9);p.z=Mathf.Clamp(p.z,-13.5f,6);
            }else if(Bedroom){
                Vector3 right=new Vector3(.475f,0,-.8799858f),front=new Vector3(-.8799858f,0,-.475f);
                p=right*Mathf.Clamp(Vector3.Dot(p,right),-1.57f,3.25f)+front*Mathf.Clamp(Vector3.Dot(p,front),-2.51f,2.13f)+Vector3.up*p.y;
            }else if(Level||Kitchen||Bath){
                var box=Bath?bathBounds:Kitchen?kitchenBounds:levelBounds;
                p.x=Mathf.Clamp(p.x,box.min.x+.15f,box.max.x-.15f);
                p.z=Mathf.Clamp(p.z,box.min.z+.15f,box.max.z-.15f);
            }else{
                p.x=Mathf.Clamp(p.x,-2.59f,2.59f);
                p.z=Mathf.Clamp(p.z,-1.88f,4.76f);
            }
            return p;
        }
        void RenderFlight(){
            // Absolute world coordinates deliberately have no dependency on the actor.
            lens.ResetProjectionMatrix();
            lens.fieldOfView=63;
            lens.transform.SetPositionAndRotation(eye,Quaternion.Euler(tilt,pan,0));
            Shader.SetGlobalFloat(Clear,.17f);
        }
        void FlightFrame(Vector3 origin,float aspect){
            if(Park)FrameTrees(origin,Vector3.zero,0);
            if(placeEye){
                var at=origin+Vector3.up*1.06f;
                float turn=Bath?38:Bedroom?-6:0;
                if(Bath||Level||Kitchen||Bedroom){
                    InsideBedroom(at,Quaternion.Euler(12,180+turn,0),2.95f,aspect);
                    eye=Constrain(lens.transform.position);
                }else eye=Constrain(at+new Vector3(0,.63f,2.78f));
                var dir=at-eye;
                if(dir.sqrMagnitude<.03f)dir=Vector3.back;
                var rot=Quaternion.LookRotation(dir);
                pan=rot.eulerAngles.y;tilt=Mathf.DeltaAngle(0,rot.eulerAngles.x);
                placeEye=false;
            }
            RenderFlight();
        }
    }
    public partial class CompanionUI {
        RectTransform flightPanel;
        Text flyButton,followButton,restReset;
        FlightPad flightPad;
        const string CameraPref="observation.freeCamera";
        float tipLeft;
        Text flightTip;
        void BuildFlight(){
            flightPanel=RectOf(safe,"View mode",0,-60,668,64,.5f,1);
            flyButton=Pill(flightPanel,"自由移动",-254,0,154,62,()=>ChooseCamera(true),size:23);
            followButton=Pill(flightPanel,"跟随小粉",254,0,154,62,()=>ChooseCamera(false),size:23);
            restReset=Pill(flightPanel,"复位镜头",0,0,208,62,ResetRestView,"FFF8F0EF","80384F",23);
            restReset.transform.parent.gameObject.SetActive(false);
            var pad=RectOf(safe,"Flight",105,365,145,145,0,0);
            pad.SetSiblingIndex(jobList.GetSiblingIndex());
            Shape(pad,"FFF8F0AC",73).raycastTarget=true;
            var dot=RectOf(pad,"Thumb",0,0,61,61);
            Shape(dot,"A73762DC",31).raycastTarget=false;
            flightPad=pad.gameObject.AddComponent<FlightPad>();flightPad.thumb=dot;
            var tip=RectOf(safe,"Flight hint",0,-151,648,64,.5f,1);
            Shape(tip,"FFF8F0EC",30).raycastTarget=false;
            flightTip=Label(tip,"摇杆移动 · 单指转向 · 双指平移 · 捏合进退",0,0,624,59,23,"86495A",TextAnchor.MiddleCenter);
            flightPanel.gameObject.SetActive(false);pad.gameObject.SetActive(false);tip.gameObject.SetActive(false);
        }
        void StartFlight(){
            flightPanel.gameObject.SetActive(true);
            ChooseCamera(saveHouse&&PlayerPrefs.GetInt(CameraPref,0)==1,false);
        }
        void ChooseCamera(bool fly,bool remember=true){
            if(!Observing&&!RestMode)return;
            restReset.transform.parent.gameObject.SetActive(RestMode);
            ((RectTransform)flightPad.transform).anchoredPosition=new Vector2(105,RestMode?519:388);
            Studio.SetFlight(fly);
            flightPad.gameObject.SetActive(fly);
            tipLeft=fly?4.1f:0;
            flightTip.transform.parent.gameObject.SetActive(fly);
            if(fly&&!remember)Studio.ResetFlight();
            if(!fly&&remember){Studio.ResetCamera();if(Observing)ResetDayView();}
            foreach(var label in new[]{flyButton,followButton}){
                bool active=(label==flyButton)==fly;
                label.color=C(active?"FFFFFF":"80384F");
                label.transform.parent.GetComponent<PetalGraphic>().color=C(active?"AC4165":"FFF8F0EF");
            }
            if(saveHouse&&remember&&Observing){PlayerPrefs.SetInt(CameraPref,fly?1:0);PlayerPrefs.Save();}
        }
        void ResetRestView(){
            if(!RestMode)return;
            ChooseCamera(false,false);
            Studio.ResetCamera();
        }
        void StopFlight(){
            Studio.SetFlight(false);
            flightPanel.gameObject.SetActive(false);flightPad.gameObject.SetActive(false);
            flightTip.transform.parent.gameObject.SetActive(false);
        }
        void DriveCamera(float dt){
            if(!Studio.Flying)return;
            if(tipLeft>0&&(tipLeft-=dt)<=0)flightTip.transform.parent.gameObject.SetActive(false);
            var direction=flightPad.input;
            var speed=Studio.Lake||Studio.Park?2.85f:1.65f;
            Studio.Travel(new Vector3(direction.x,0,direction.y)*speed*Mathf.Min(dt,.1f));
        }
    }
    public sealed class FlightPad : MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IDragHandler {
        public RectTransform thumb;
        public Vector2 input {get;private set;}
        int owner=int.MinValue;
        public void OnPointerDown(PointerEventData e){if(owner==int.MinValue){owner=e.pointerId;OnDrag(e);}}
        public void OnDrag(PointerEventData e){
            if(owner!=e.pointerId)return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,e.position,e.pressEventCamera,out var pos);
            input=Vector2.ClampMagnitude(pos/48f,1);
            thumb.anchoredPosition=input*42f;
        }
        public void OnPointerUp(PointerEventData e){if(owner==e.pointerId)Release();}
        void OnDisable()=>Release();
        void Release(){owner=int.MinValue;input=Vector2.zero;if(thumb)thumb.anchoredPosition=Vector2.zero;}
    }
}