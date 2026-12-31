using UnityEngine;
using PinkPark.Seasons;

namespace PinkCompanion {
    public partial class CharacterCompanionController {
        Transform waterGrip;
        internal void UseParkProp(DayTask job,int part,float t,float duration,ParkLife park){
            propPhase=part;
            activityTime=t;
            float motion=Gate(t,.94f,duration,.94f);
            bool water=job==DayTask.ParkWater;
            onSwing=job==DayTask.ParkSwing;
            if(onSwing||job==DayTask.ParkBench||water&&part==1){
                float walk=onSwing?1.78f:.76f;
                seatSteps=Mathf.Clamp01(Mathf.Min(t,duration-t)/walk);
                int steps=onSwing?6:3;
                float gait=steps*seatSteps;
                float fraction=(gait<1?.5f*gait*gait:gait>steps-1?steps-1-.5f*(steps-gait)*(steps-gait):gait-.5f)/(steps-1);
                var stop=park.Anchor(onSwing?"Swing_Approach":"Bench_Approach").position;
                spot=stop-transform.forward*(fraction*(onSwing?1.46f:.47f));
                spot.y=.003f;
                seatWeight=Gate(t-walk,.98f,duration-2*walk,.98f);
                if(onSwing)park.swing=Mathf.Sin((t-2.75f)*2.18f)*14*Gate(t-2.76f,.90f,duration-5.52f,.90f);
                if(water){
                    sip=Gate(t-1.96f,1.12f,3.52f,1.08f);
                    park.Anchor("Bottle_Cap").gameObject.SetActive(t<1.9f||t>5.6f);
                }
            }else if(water&&part==0){
                handAction=Gate(t,.58f,1.48f,.60f);
                leanDown=Gate(t-1.32f,1.04f,2.64f,1.01f);
                if(t>=1.16f&&park.Bottle==ParkLife.BottleState.InsideMachine)park.Dispense();
                if(t>2.48f&&park.Bottle==ParkLife.BottleState.InTray){
                    if(!waterGrip){
                        waterGrip=new GameObject("Water carry").transform;
                        waterGrip.SetParent(transform,false);
                    }
                    waterGrip.SetPositionAndRotation(park.Anchor("Vend_Pickup").position,park.Anchor("06_Anchors").rotation);
                    park.Take(waterGrip);
                }
            }else if(water){
                leanDown=motion*.61f;
                if(t>=1.2f&&park.Bottle==ParkLife.BottleState.Carried)park.Recycle();
            }else if(job==DayTask.ParkTap){
                leanDown=.3f*motion;
                handAction=motion;
                park.tap=Gate(t-.89f,.38f,2.38f,.35f);
            }else if(job==DayTask.ParkPicnic){
                PicnicPose(t);
            }else if(job==DayTask.ParkLetter&&part==1){
                handAction=motion;
                park.mailbox=Gate(t-1,.57f,duration-2,.55f);
            }
            park.Tick(0);
        }
        void ParkPropArms(){
            var p=studio.ParkSite;
            if(leanDown>0){
                Rotate("spine",leanDown*21,0,0);
                Rotate("chest",leanDown*16,0,0);
                Rotate("head",leanDown*10,0,0);
                var knee=transform.InverseTransformPoint(left.lower.position);
                SolveArm(arms[1],knee+new Vector3(-.075f,.111f,-.107f),new Vector3(-1,0,-.5f),new Vector3(.1f,-.5f,1),Vector3.up,leanDown);
            }
            if(seatWeight>0){
                Rotate("spine",4*seatWeight,0,0);
                Rotate("head",seatWeight*(onSwing?-4-2*Mathf.Sin(activityTime*2.18f):3-10*sip),0,0);
                for(int i=0;i<2;i++){
                    int side=i==0?1:-1;
                    var knee=transform.InverseTransformPoint((side==1?right:left).lower.position);
                    var target=onSwing?transform.InverseTransformPoint(p.Anchor(side==1?"Grip_Swing_R":"Grip_Swing_L").position)
                        +new Vector3(.033f*side,.175f,-.069f):
                        knee+new Vector3(.056f*side,.102f,-.157f);
                    SolveArm(arms[i],target,new Vector3(.65f*side,-1,-.39f),new Vector3(-.23f*side,onSwing?.35f:-.16f,1),onSwing?Vector3.up:Vector3.left*side,seatWeight);
                    if(onSwing)Curl(i,3.45f,0,seatWeight);
                }
            }
            bool vend=activity==DayTask.ParkWater&&propPhase==0;
            if(handAction>0){
                string key=vend?"Vend_Select":activity==DayTask.ParkTap?"Fountain_Knob":"Mail_Slot";
                Vector3 goal=transform.InverseTransformPoint(p.Anchor(key).position);
                Vector3 target=goal+new Vector3(.012f,vend?-.042f:.021f,vend?-.122f:activity==DayTask.ParkTap?-.065f:-.095f);
                SolveArm(arms[0],target,new Vector3(.6f,-1,-.45f),new Vector3(-.09f,vend?.26f:-.1f,1),Vector3.up,handAction);
                Curl(0,2.2f,vend?1:0,handAction);
            }
            bool carrying=p.Bottle==ParkLife.BottleState.Carried;
            bool picking=vend&&leanDown>0;
            if(carrying||picking){
                Vector3 center=new Vector3(.233f,1.035f,.224f);
                if(picking)center=Vector3.Lerp(center,transform.InverseTransformPoint(p.Anchor("Vend_Pickup").position),leanDown);
                bool returning=activity==DayTask.ParkWater&&propPhase==2;
                if(returning)center=Vector3.Lerp(center,transform.InverseTransformPoint(p.Anchor("Recycle_Slot").position),Mathf.Clamp01(leanDown/.61f));
                if(seatWeight>0){
                    center+=new Vector3(-.08f,-.182f,waistOffset)*seatWeight;
                    Vector3 lip=CareFacePoint(0,-.028f,.111f);
                    center=Vector3.Lerp(center,lip-Quaternion.Euler(-59,0,0)*Vector3.up*.115f,sip);
                    center.z+=.055f*Mathf.Sin(Mathf.PI*sip);
                }
                var wrist=center+new Vector3(.075f,.012f,-.076f);
                float w=carrying?1:leanDown;
                SolveArm(arms[0],wrist,new Vector3(.94f,-.96f,-.55f),new Vector3(-.52f,.02f,1),Vector3.up,w);
                Curl(0,3.2f,0,w);
                if(carrying&&waterGrip){
                    waterGrip.SetPositionAndRotation(transform.TransformPoint(center),transform.rotation*Quaternion.Euler(-59*sip,0,0)*Quaternion.Euler(-90,0,0));
                    p.Tick(0);
                }
            }
        }
    }
}