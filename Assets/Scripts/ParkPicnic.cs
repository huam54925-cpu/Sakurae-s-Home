using UnityEngine;

namespace PinkCompanion {
    public partial class CompanionStudio {
        internal Transform PicnicTray,PicnicSweet;
        internal Vector3 PicnicForward,PicnicSeat,PicnicStand,PicnicServe,PicnicBasket;
        internal static readonly Vector3 SweetHome=new Vector3(0,0,.06f);
        internal const float PicnicSeconds=15.4f;

        void ArrangePicnic(){
            // The imported mat is 1.50 x 1.30 m in its local XY plane, Z is up.
            var mat=ParkSite.Anchor("Picnic_Group");
            PicnicForward=mat.TransformDirection(Vector3.left);
            PicnicSeat=mat.TransformPoint(new Vector3(.182f,.026f,.005f));
            PicnicStand=PicnicSeat+.18f*PicnicForward;
            ParkSite.Anchor("Seat_Picnic").position=PicnicSeat;
            var basket=ParkSite.Anchor("Picnic_Basket");
            basket.localPosition=new Vector3(.117f,-.382f,.006f);
            basket.localRotation=Quaternion.Euler(0,0,180);
            PicnicBasket=basket.position;
            ParkSite.Anchor("Place_PicnicBasket").SetPositionAndRotation(PicnicBasket,basket.rotation);
            PicnicTray=ParkSite.Anchor("Picnic_SnackBox");
            PicnicTray.localRotation=Quaternion.identity;
            PicnicServe=mat.TransformPoint(new Vector3(-.157f,-.333f,.006f));
            ParkSite.Anchor("Place_SnackBox").SetPositionAndRotation(PicnicServe,PicnicTray.rotation);
            // Same spacing, material and size as the single three-piece source mesh.
            // Only the centre sweet is carried. No dropped physics objects.
            var sweets=ParkSite.Anchor("Picnic_SakuraMochi").GetComponent<Renderer>();
            sweets.enabled=false;
            for(int i=-1;i<=1;i++){
                var sweet=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sweet.name=i==0?"Picnic_Serving":"Picnic_Mochi"+i;
                var collider=sweet.GetComponent<Collider>();
                collider.enabled=false;Destroy(collider);
                sweet.GetComponent<Renderer>().sharedMaterial=sweets.sharedMaterial;
                sweet.transform.SetParent(PicnicTray,false);
                sweet.transform.localPosition=SweetHome+Vector3.right*(i*.048f);
                sweet.transform.localScale=new Vector3(.044f,.044f,.032f);
                if(i==0)PicnicSweet=sweet.transform;
            }
            parkObstacles.Add(new Bounds(PicnicBasket,new Vector3(.79f,.6f,.595f)));
            parkObstacles.Add(new Bounds(PicnicServe,new Vector3(.61f,.4f,.544f)));
            PackPicnic();
        }
        internal void PackPicnic(){
            PicnicTray.gameObject.SetActive(false);
            PicnicTray.position=PicnicBasket+Vector3.up*.085f;
            PicnicSweet.localPosition=SweetHome;
            PicnicSweet.gameObject.SetActive(true);
            ParkSite.basket=0;
            ParkSite.Anchor("Picnic_Group").gameObject.SetActive(ParkSite.Available(ParkSite.Course("picnic")));
        }
    }

    public partial class CharacterCompanionController {
        internal bool OnMat=>activity==DayTask.ParkPicnic;
        float picnicSit,picnicReach,picnicEdge;
        void PicnicPose(float t){
            // Mirror the lift-out sequence on the way back so the box lands in
            // the basket before the lid moves, even on a change of activity.
            float edge=Mathf.Min(t,CompanionStudio.PicnicSeconds-t);
            float u=picnicEdge=edge-Mathf.Clamp(edge-1.73f,0,.90f);
            t-=.90f;
            picnicSit=Ease(u/1.6f);
            picnicReach=Ease((u-1.74f)/.74f);
            studio.ParkSite.basket=.97f*Ease((u-2.5f)/.74f);
            float outOfBasket=Ease((u-3.61f)/.46f);
            float place=Ease((u-4.02f)/1.02f);
            var high=studio.PicnicBasket+Vector3.up*Mathf.Lerp(.087f,.274f,outOfBasket);
            studio.PicnicTray.position=Vector3.Lerp(high,studio.PicnicServe,place)
                +Vector3.up*(.081f*Mathf.Sin(place*Mathf.PI));
            studio.PicnicTray.gameObject.SetActive(u>3.59f);
            studio.PicnicSweet.gameObject.SetActive(t<7.12f);
            if(t>7.24f&&t<8.18f){if(Mood!=1)SetMood(1);}
            else if(Mood==1)SetMood(0);
        }
        // Set both knee heights geometrically from the rig. The second foot
        // steps down first on rising while the other shoe pushes off the mat.
        // Ankle clearance to the lowest point of the yoga trainer from flat
        // through toe support to instep support, sampled in tenths of the turn.
        static readonly float[] soleProfile={.1195f,.151f,.177f,.191f,.194f,.185f,.165f,.141f,.11f,.076f,.041f};
        void PicnicLegs(ref Contact r,ref Contact l,ref float down){
            const float hip=.222f,knee=.041f,ankle=.041f;
            // Hinge about the planted knee. Keep the pelvis above the heel
            // until the other foot has cleared the floor and folded behind it.
            float descend=Ease(picnicEdge/.91f),settle=Ease((picnicEdge-1.24f)/.49f);
            var joint=transform.InverseTransformVector(left.upper.position-waist.position);
            float endAngle=Mathf.Acos((hip+joint.y-knee)/left.thigh);
            float angle=Mathf.Lerp(.345f,endAngle,settle);
            float center=knee+left.thigh*Mathf.Cos(angle)-joint.y;
            waistOffset=(-.18f+left.thigh*(Mathf.Sin(endAngle)-Mathf.Sin(angle)))*descend;
            down=(waistHomeHeight-center)*descend;
            Contact Kneel(Leg leg,int side){
                float fold=Ease((picnicEdge-(side>0?.831f:.055f))/(side>0?.658f:.795f));
                var rel=transform.InverseTransformVector(leg.upper.position-waist.position);
                float rise=hip+rel.y-knee;
                float ahead=Mathf.Sqrt(Mathf.Max(.01f,leg.thigh*leg.thigh-rise*rise));
                float back=Mathf.Sqrt(Mathf.Max(.01f,leg.shin*leg.shin-(ankle-knee)*(ankle-knee)));
                var to=new Vector3(side*.074f,ankle,-.18f+rel.z+ahead-back);
                var p=Vector3.Lerp(leg.sole,to,fold);
                int k=Mathf.Min(9,(int)(fold*10));
                p.y=Mathf.Lerp(soleProfile[k],soleProfile[k+1],fold*10-k)+.032f*Gate(fold,.28f,1,.28f);
                return new Contact(p,Quaternion.Euler(141*fold,side*3*fold,0));
            }
            r=Kneel(right,1);l=Kneel(left,-1);
        }
        void PicnicArms(){
            float sit=picnicSit,reach=picnicReach,u=picnicEdge,t=activityTime-.90f;
            float taste=Gate(t-5.56f,1.34f,2.72f,1.08f);
            float lift=Ease((u-3.24f)/.44f);
            float hold=Ease((u-5.08f)/.47f);
            float carry=Gate(u-3.60f,.38f,1.41f,.68f);
            float bow=17*Mathf.Sin(sit*Mathf.PI)+6*sit+12*Gate(u-1.18f,.25f,.55f,.22f)
                +reach*(6+30*lift+6*hold-29*carry)*(1-taste)+taste*3;
            float turn=reach*(30-15*lift)*(1-taste);
            float lean=reach*(19+11*lift-13*carry)*(1-taste);
            Rotate("spine",bow*.54f,turn*.52f,-lean*.5f);
            Rotate("chest",bow*.46f,turn*.48f,-lean*.5f);
            Rotate("head",sit*3+reach*(14-4*lift-8*taste),reach*(23-14*lift-7*taste),lean*.18f);
            // Palms follow the actual thigh slope, including the support phase.
            Vector3 Lap(Leg leg,int side){
                var a=transform.InverseTransformPoint(leg.upper.position);
                var b=transform.InverseTransformPoint(leg.lower.position);
                var normal=new Vector3(0,b.z-a.z,a.y-b.y).normalized;
                float step=side==1?Gate(u-.56f,.28f,1.01f,.25f):0;
                return Vector3.Lerp(a,b,.38f)+normal*(.131f+.02f*step)
                    +Vector3.right*side*(.027f+.09f*(1-sit)+.034f*step);
            }
            float support=Ease((picnicEdge-.16f)/.58f);
            var palm=Lap(left,-1);
            SolveArm(arms[1],palm,new Vector3(-1,-.62f,-.21f),new Vector3(.06f,-.88f+.315f*sit,1),Vector3.right,support);
            Curl(1,.63f,0,support);
            var restAt=Lap(right,1);
            var lid=studio.ParkSite.Anchor("Picnic_BasketLid").TransformPoint(new Vector3(.081f,-.214f,.017f));
            var handle=transform.InverseTransformPoint(lid)+new Vector3(-.084f,.04f,-.029f);
            var tray=transform.InverseTransformPoint(studio.PicnicTray.position);
            var target=Vector3.Lerp(handle,tray+new Vector3(-.094f,.092f,-.018f),lift);
            target.y+=.054f*Mathf.Sin(lift*Mathf.PI);
            var home=transform.InverseTransformPoint(studio.PicnicTray.TransformPoint(CompanionStudio.SweetHome));
            var lip=CareFacePoint(.005f,-.024f,.111f);
            Vector3 bite=Vector3.Lerp(home,lip,taste)+new Vector3(.11f,.095f,.145f)*Mathf.Sin(taste*Mathf.PI);
            if(t<7.12f)studio.PicnicSweet.position=transform.TransformPoint(bite);
            var wrist=bite+Vector3.Lerp(new Vector3(-.069f,.093f,-.021f),new Vector3(.088f,-.049f,.062f),taste);
            target=Vector3.Lerp(target,wrist,hold);
            target=Vector3.Lerp(restAt,target,reach);
            target.y+=.071f*Mathf.Sin(reach*Mathf.PI);
            Vector3 fingers=Vector3.Lerp(new Vector3(-.06f,-.88f+.315f*sit,1),new Vector3(1,-.42f,.22f),reach);
            fingers=Vector3.Lerp(Vector3.Lerp(fingers,new Vector3(.59f,-.93f,.23f),hold),new Vector3(-.95f,.48f,-.6f),taste);
            SolveArm(arms[0],target,new Vector3(.98f,-.65f,-.18f-.54f*reach),fingers,Vector3.Lerp(Vector3.left,Vector3.up,reach),support);
            Curl(0,.63f+1.73f*reach+.6f*taste,0,sit);
        }
    }
}
