using UnityEngine;
using UnityEngine.Rendering;

namespace PinkCompanion {
    public partial class CompanionUI {
        public bool Swimming {get;private set;}
        public int RippleCount {get;private set;}
        Vector3 SwimGoal=>new Vector3(-.44f,.002f,-5.70f);
        float SwimAngle=>-90;
        Renderer lakeSurface;
        MaterialPropertyBlock waves;
        static readonly int[] WakeIds={
            Shader.PropertyToID("_WaveLeft"),Shader.PropertyToID("_WaveRight"),
            Shader.PropertyToID("_Wake"),Shader.PropertyToID("_TapA"),Shader.PropertyToID("_TapB")
        };
        static readonly int BowId=Shader.PropertyToID("_Bow");
        readonly Transform[] drops=new Transform[8];
        readonly Vector3[] sprayStart=new Vector3[2];
        float waveAt,dropAt,swimLast;
        CharacterCompanionController swimmer;

        void FurnishWater(){
            if(lakeSurface||!Studio.lake)return;
            lakeSurface=Studio.lake.transform.Find("Lake").GetComponent<Renderer>();
            waves=new MaterialPropertyBlock();
            lakeSurface.GetPropertyBlock(waves);
            RegisterSpot(5,new Vector3(-1.18f,.445f,-5.70f),new Vector3(.54f,.9f,.64f),"下水游泳",()=>RequestJob(DayTask.Swim));
            RegisterSpot(5,new Vector3(-7.84f,-1.51f,-5.7f),new Vector3(.82f,.22f,.82f),"游到浮标",()=>RequestJob(DayTask.Swim));
            for(int i=0;i<drops.Length;i++){
                var droplet=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                droplet.name="Lake spray";
                droplet.transform.SetParent(Studio.lake.transform,false);
                droplet.GetComponent<Collider>().enabled=false;
                var r=droplet.GetComponent<Renderer>();
                r.sharedMaterial=bathWater;
                r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
                drops[i]=droplet.transform;
                droplet.SetActive(false);
            }
        }

        void Wave(int i,Vector3 p,float strength){
            waves.SetVector(WakeIds[i],new Vector4(p.x,p.z,Time.time,strength));
        }
        bool RippleTap(Ray ray){
            if(!Studio.Lake||!lakeSurface||ray.direction.y>-.015f)return false;
            float d=(CharacterCompanionController.LakeLevel-ray.origin.y)/ray.direction.y;
            if(d<0||d>33)return false;
            Vector3 p=ray.GetPoint(d);
            if(p.x*p.x+p.z*p.z>16.5f*16.5f)return false;
            bool Hidden(Vector3 center,Vector3 size){
                return new Bounds(center,size).IntersectRay(ray,out float hit)&&hit<=d;
            }
            if(Hidden(new Vector3(0,-.12f,-4.77f),new Vector3(2.29f,.29f,5.48f))||
               Hidden(new Vector3(0,-.07f,.31f),new Vector3(6.7f,.28f,5.78f))||
               Hidden(new Vector3(1.96f,-1.21f,-6.95f),new Vector3(1.36f,.95f,5.6f))||
               (p.z>-2.62f&&Mathf.Abs(p.x)<3.46f)||(p.z>-7.55f&&Mathf.Abs(p.x)<1.15f))return false;
            Wave(3+(RippleCount&1),p,1.05f);RippleCount++;
            lakeSurface.SetPropertyBlock(waves);
            return true;
        }

        void SwimStart(){
            Swimming=true;swimmer=controller;winterWet=false;
            waveAt=0;dropAt=-1;swimLast=0;
        }
        void SwimTick(float t){
            if(!Swimming||!swimmer||!lakeSurface)return;
            if(swimLast<4.4f&&t>=4.4f)activityText.text="水有一点凉……划两下就暖和了。";
            if(swimLast<11.8f&&t>=11.8f)activityText.text="绕过粉色浮标，换个方向游回去。";
            if(swimLast<19.25f&&t>=19.25f)activityText.text="碰到扶梯啦，等我擦干头发就上岸。";
            swimLast=t;
            var tr=swimmer.transform;
            var center=swimmer.Bone("chest").position;
            float immersed=Mathf.SmoothStep(0,1,(Mathf.Min(t,24-t)-3.1f)*1.5f);
            waves.SetVector(BowId,new Vector4(center.x,center.z,immersed,0));
            if(immersed>0&&SeasonIndex==3)winterWet=true;
            if(winterWet&&t>21)activityText.text="阿嚏！冻得直打哆嗦……回去开暖气吧。";
            if(immersed>0&&t>=waveAt){
                Wave(2,center,.82f*immersed);
                waveAt=t+.63f;
            }
            // Release a small burst from each hand as the arms sweep outward.
            if(t>3.25f&&t<20.75f&&(dropAt<0||Mathf.Floor((t-.30f)/1.86f)>Mathf.Floor((dropAt-.30f)/1.86f))){
                dropAt=t;
                for(int s=0;s<2;s++){
                    Vector3 hand=swimmer.Bone(s==0?"rightHand":"leftHand").position;
                    hand.y=CharacterCompanionController.WaterLine(hand);
                    sprayStart[s]=hand;
                    Wave(s,hand,.87f);
                }
            }
            lakeSurface.SetPropertyBlock(waves);
            for(int i=0;i<drops.Length;i++){
                var drop=drops[i];
                float age=t-dropAt-(i%4)*.025f;
                if(age<0||age>.44f){if(drop.gameObject.activeSelf)drop.gameObject.SetActive(false);continue;}
                float speed=1.33f+.233f*(i%4);
                Vector3 lateral=tr.right*(i<4?1:-1)*(.46f+.34f*Mathf.Sin(i*13.43f))+tr.forward*(.52f*Mathf.Cos(i*1.82f));
                Vector3 delta=age*(lateral+Vector3.up*(speed-4.905f*age));
                drop.gameObject.SetActive(delta.y>0);
                drop.position=sprayStart[i/4]+delta;
                drop.rotation=Quaternion.FromToRotation(Vector3.up,lateral+Vector3.up*(speed-9.81f*age));
                drop.localScale=new Vector3(.019f,.024f+.017f*Mathf.Abs(speed-9.81f*age),.019f);
            }
        }
        void SwimStop(){
            if(!Swimming)return;
            Swimming=false;AfterSwimming();
            if(swimmer)swimmer.EndSwim();
            swimmer=null;
            if(!lakeSurface)return;
            foreach(var drop in drops)drop.gameObject.SetActive(false);
            waves.SetVector(BowId,Vector4.zero);
            for(int i=0;i<3;i++)waves.SetVector(WakeIds[i],Vector4.zero);
            lakeSurface.SetPropertyBlock(waves);
        }
    }
}
