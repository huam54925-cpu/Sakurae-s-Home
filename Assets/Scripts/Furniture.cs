using UnityEngine;

namespace PinkCompanion {
    public partial class CharacterCompanionController {
        // The standing spots are clear floor cells. The sleeping position lies
        // on top of the duvet, never on the navigation surface.
        public int Furniture {get;private set;}
        public static readonly Vector3 BedCentre=new Vector3(1.69664f,.441f,-2.02741f);
        public static readonly Vector3 BedSide=new Vector3(-.022f,0,-1.941f);
        public static readonly Vector3 SofaSide=new Vector3(2.05f,0,1.115f);
        public bool Approach(int target){
            if(!TryWalk(target==2?BedSide:SofaSide,true))return false;
            exitAngle=target==2?61.64f:180;
            turnOut=TurnDuration(heading,exitAngle);
            return true;
        }
        public void UseFurniture(int id){
            ClearRest();
            Furniture=id;
            if(id==0){FaceMe();return;}
            if(id==2){restPhase=Sitting=1;Rest(2);}
            if(id==1){yaw=targetYaw=180;Rest(1);}
            if(id==3)yaw=targetYaw=-118.36f;
        }
        public bool ReadyToLeaveBed=>Furniture==2&&RestTarget==0&&restPhase<=1;
        float sofaTime;
        void SofaPose(float dt){
            restPhase=Mathf.MoveTowards(restPhase,RestTarget==0?0:1,dt/1.39f);
            // Reserve the final part of sitting for releasing the feet. On
            // standing the same interval puts both soles down before lift-off.
            float sit=Sitting=Ease(restPhase/.80f);
            float hang=Ease((restPhase-.80f)/.20f);
            if(hang<=0)sofaTime=0;
            else if(restPhase>=1)sofaTime+=dt;
            float cycle=sofaTime%8.4f;
            float sway=Gate(cycle-.55f,.85f,4.55f,1.15f)*Mathf.Sin(cycle*4.46f);
            RestHem(sit);
            Lying=0;
            if(sit<=0)return;
            float bend=Mathf.Sin(sit*Mathf.PI);
            var start=transform.InverseTransformPoint(waist.position);
            var center=Vector3.Lerp(start,new Vector3(0,.758f,-.483f),sit);
            center.y+=.012f*bend;
            waist.position=transform.TransformPoint(center);
            RestOrient(waist,RestAngle(0,-6),sit);
            void Plant(Leg leg,int sign){
                Vector3 end=leg.sole;
                end.x=Mathf.Lerp(end.x,sign*.084f,sit);
                end.z=Mathf.Lerp(end.z,-.064f,sit);
                float swing=sign*sway;
                if(hang>0){
                    // A fixed knee keeps the thighs and resting hands still.
                    // Swing each shin on its measured radius, with a soft ankle.
                    Vector3 hip=transform.InverseTransformPoint(leg.upper.position);
                    float drop=hip.y-(leg.sole.y+leg.shin+.074f);
                    float reach=Mathf.Sqrt(Mathf.Max(0,leg.thigh*leg.thigh-drop*drop));
                    float angle=(9+10*swing)*Mathf.Deg2Rad;
                    var ankle=new Vector3(sign*.089f,hip.y-drop-leg.shin*Mathf.Cos(angle),
                        hip.z+reach+leg.shin*Mathf.Sin(angle));
                    end=Vector3.Lerp(end,ankle,hang);
                }
                PoseLeg(leg,new Contact(end,Quaternion.Euler((12-5*swing)*hang,0,0)));
            }
            Plant(right,1);Plant(left,-1);
            float fold=22*bend-3*sit;
            RestOrient(Bone("spine"),RestAngle(0,fold),sit+(.4f*bend));
            RestOrient(Bone("chest"),RestAngle(0,fold+Mathf.Sin(clock*1.5f)),sit+.5f*bend);
            RestOrient(Bone("upperChest"),RestAngle(0,fold),sit+.5f*bend);
            RestOrient(Bone("neck"),RestAngle(0,5*bend),sit);
            RestOrient(Bone("head"),RestAngle(-3,4*bend-3,-3),sit);
            for(int i=0;i<2;i++){
                float sign=i==0?1:-1;
                Vector3 wrist=center+new Vector3(sign*(.11f+.13f*bend),.062f,.175f+.108f*bend);
                if(yogaOutfit)wrist.y-=.009f*hang;
                // Reach uses shoulder-relative authoring coordinates.
                wrist.y-=transform.InverseTransformPoint(Bone(i==0?"rightUpperArm":"leftUpperArm").position).y-1.335f;
                Reach(i==0,wrist,new Vector3(sign,-.4f,-.8f),new Vector3(-sign*.14f,-.50f,1),Vector3.left*sign,Ease(sit/.59f));
                if(yogaOutfit)Curl(i,.49f,0,sit);
                else PoseDigits(i,sit,false,true);
            }
        }
    }
}
