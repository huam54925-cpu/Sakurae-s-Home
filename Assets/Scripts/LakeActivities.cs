using UnityEngine;
namespace PinkCompanion {
    public partial class CompanionUI {
        Transform outing;
        public bool LakePropActive=>outing&&outing.gameObject.activeInHierarchy;
        void LakeStart(DayTask job){
            if(job==DayTask.WaterPlant)outing=PlaceItem("WateringCan_01",controller.transform,Vector3.zero,Quaternion.identity);
            if(job==DayTask.LakePhoto)outing=PlaceItem("Phone_01",controller.transform,Vector3.zero,Quaternion.identity);
            LakeTick(job,0);
        }
        void LakeTick(DayTask job,float t){
            if(!outing)return;
            float weight=HomeMotion.Lift(t);
            if(job==DayTask.WaterPlant){
                float tilt=HomeMotion.Ramp(t,2,1.2f)*HomeMotion.Ramp(8.5f-t,0,1.4f);
                outing.localPosition=Vector3.Lerp(new Vector3(.22f,.69f,.11f),new Vector3(.073f,.89f+.025f*Mathf.Sin(t*2),.354f),weight);
                outing.localRotation=Quaternion.Euler(39*tilt,4*Mathf.Sin(t*1.8f),-5);
                if(lakePot)lakePot.localRotation=Quaternion.Euler(1.9f*tilt*Mathf.Sin(t*8),0,2*tilt*Mathf.Cos(t*6));
            }else if(job==DayTask.LakePhoto){
                outing.localPosition=CharacterCompanionController.CameraPhone(t);
                outing.localRotation=Quaternion.Euler(5,6*Mathf.Sin(t),-6);
            }
        }
        void LakeStop(){
            if(outing){outing.gameObject.SetActive(false);Destroy(outing.gameObject);outing=null;}
            if(lakePot)lakePot.localRotation=Quaternion.identity;
        }
    }
    public partial class CharacterCompanionController {
        public static Vector3 CameraPhone(float t)=>Vector3.Lerp(new Vector3(.24f,.79f,.135f),
            new Vector3(.04f*Mathf.Sin(t),1.354f+.014f*Mathf.Sin(2*t),.367f),HomeMotion.Lift(t));
        void LakePose(DayTask job,float t){
            float w=HomeMotion.Lift(t);
            if(job==DayTask.LakePhoto){
                var phone=CameraPhone(t);
                Bone("head").localRotation*=Quaternion.Euler(w*7,5*w*Mathf.Sin(t),0);
                for(int i=0;i<2;i++){
                    float sign=i==0?1:-1;
                    Reach(i==0,phone+new Vector3(sign*.086f,.022f,-.043f),new Vector3(sign*.81f,-1,-.2f),
                        new Vector3(-sign*.45f,.91f,.2f),Vector3.back,w);
                    Curl(i,.9f+w,0);
                }
            }else if(job==DayTask.WaterPlant){
                Bone("spine").localRotation*=Quaternion.Euler(13*w,0,0);
                Bone("head").localRotation*=Quaternion.Euler(22*w,0,2*w*Mathf.Sin(t));
                Reach(true,new Vector3(.129f,1.016f+.026f*Mathf.Sin(2*t),.259f),new Vector3(1,-1,-.3f),Vector3.forward,Vector3.up,w);
                Reach(false,new Vector3(-.012f,.901f+.026f*Mathf.Sin(2*t),.355f),new Vector3(-1,-1,-.5f),Vector3.right,Vector3.up,w);
                Curl(0,1+w,0);
            }
        }
    }
}
