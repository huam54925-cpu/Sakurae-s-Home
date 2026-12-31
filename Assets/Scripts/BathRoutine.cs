using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    public partial class CompanionUI {
        // The landing points are on the baked bathroom floor, outside the
        // clearance bands around the tray, washer and toilet.
        Vector3 BathGoal(DayTask job) {
            if(job==DayTask.Laundry)return new Vector3(.31f,0,1.29f);
            if(job==DayTask.Shower)return new Vector3(-.64f,0,-.46f);
            if(job==DayTask.Toilet)return new Vector3(-1.469f,0,.755f);
            return Studio.bathSpot;
        }
        float BathAngle(DayTask job)=>job==DayTask.Laundry?90:job==DayTask.Shower?225:180;

        Transform bathGoods,showerSpray,washer,drum,cloth,signal;
        readonly Transform[] rain=new Transform[13],suds=new Transform[12];
        CharacterCompanionController bathActor;
        Renderer showerDoor;
        bool doorWasHidden;
        Image bathVeil;
        public bool ShowerRunning=>showerSpray&&showerSpray.gameObject.activeInHierarchy;
        public bool WasherRunning=>signal&&signal.gameObject.activeInHierarchy;

        Transform BathGroup(string title) {
            var root=new GameObject(title).transform;
            root.SetParent(Studio.bath.transform,false);
            return root;
        }
        void FurnishBath() {
            if(bathGoods||!Studio.bath)return;
            bathGoods=BathGroup("Rose bath essentials");
            // All extra objects rest on existing fixtures and leave the walkway free.
            PlaceItem("HandSoap_01",bathGoods,new Vector3(-.44f,1.138f,-1.695f),Quaternion.Euler(0,38,0));
            PlaceItem("BodyWash_01",bathGoods,new Vector3(-1.96f,.072f,-1.49f),Quaternion.Euler(0,76,0));
            PlaceItem("HandTowel_01_Hanging",bathGoods,new Vector3(-2.028f,1.027f,.42f),Quaternion.Euler(0,90,0));
            var basket=PlaceItem("LaundryBasket_01",bathGoods,new Vector3(.951f,1.195f,1.437f),Quaternion.identity);
            if(basket)basket.localScale*=.77f;
            for(int j=0;j<3;j++)
                PlaceItem("HandTowel_01_Folded",bathGoods,new Vector3(.94f,1.487f+j*.024f,1.434f),Quaternion.Euler(0,j*8,0));
        }

        void MakeVeil() {
            // A short transition when stepping into and out of the raised tray.
            var r=RectOf(canvas.transform,"Shower transition",0,0,0,0);
            r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;
            r.SetSiblingIndex(safe.GetSiblingIndex());
            bathVeil=r.gameObject.AddComponent<Image>();
            bathVeil.raycastTarget=false;
        }

        Transform BathPart(Transform parent,string title,PrimitiveType shape,Vector3 at,Vector3 size,
                           string tint,bool wet=false,bool bubble=false) {
            var o=GameObject.CreatePrimitive(shape);o.name=title;
            if(o.TryGetComponent<Collider>(out var collider))collider.enabled=false;
            o.transform.SetParent(parent,false);o.transform.localPosition=at;o.transform.localScale=size;
            var renderer=o.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=wet?bathWater:ceramic;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            var props=new MaterialPropertyBlock();
            props.SetColor("_Color",C(tint));
            if(wet)props.SetFloat("_Bubble",bubble?1:0);
            renderer.SetPropertyBlock(props);
            return o.transform;
        }
        void MakeSpray() {
            showerSpray=BathGroup("Rain shower");
            var glass=Studio.bath.transform.Find("ShowerGlass.002");
            if(glass)showerDoor=glass.GetComponent<Renderer>();
            for(int i=0;i<rain.Length;i++)
                rain[i]=BathPart(showerSpray,"Jet",PrimitiveType.Cylinder,Vector3.zero,Vector3.one,"B2E9FFB7",true);
            for(int i=0;i<suds.Length;i++)
                suds[i]=BathPart(showerSpray,"Bubbles",PrimitiveType.Sphere,Vector3.zero,Vector3.one,
                    i%3==1?"FFD7EB":"BCF4FF",true,true);
            showerSpray.gameObject.SetActive(false);
        }
        static float BathEase(float t)=>Mathf.SmoothStep(0,1,t);
        void Rinse(float t) {
            // Cross the 7 cm curb under a fade. The threshold remains the
            // navigation origin so the next walk starts on supported ground.
            float edge=Mathf.Min(t,26-t);
            float fade=BathEase((edge-.06f)/.28f)*BathEase((.94f-edge)/.29f);
            bathVeil.color=new Color(1,.92f,.94f,fade);
            bathVeil.gameObject.SetActive(fade>.001f);
            bool inside=edge>=.51f;
            bathActor.UseShowerTray(inside);
            if(showerDoor)showerDoor.forceRenderingOff=doorWasHidden||inside;
            float flow=BathEase((t-1.14f)/.4f)*BathEase((24.61f-t)/.48f);
            showerSpray.gameObject.SetActive(flow>.001f);
            if(flow<=.001f)return;
            // The rain head is the small sloped disc on Shower (node 298).
            var nozzle=new Vector3(-1.488f,2.272f,-1.694f);
            for(int i=0;i<rain.Length;i++){
                float a=i*2.4f;
                float spread=Mathf.Sqrt((i+.25f)/rain.Length);
                Vector3 radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*spread;
                var start=nozzle+.087f*new Vector3(radial.x,.809f*radial.z,.587f*radial.z);
                bool side=i>4;
                var target=CharacterCompanionController.ShowerTray+
                    Vector3.up*(side?.012f:1.57f)+(side?.465f:.18f)*radial;
                target.z+=side?.33f:0;
                Vector3 drop=(target-start)*flow;
                float width=(.005f+.0023f*Mathf.Sin(t*21+i))*flow;
                rain[i].SetPositionAndRotation(start+.5f*drop,Quaternion.FromToRotation(Vector3.down,drop.normalized));
                rain[i].localScale=new Vector3(width,drop.magnitude*.5f,width);
            }
            Vector3 top=bathActor.Bone("head").position+Vector3.up*.14f;
            for(int i=0;i<suds.Length;i++){
                float u=Mathf.Repeat(t*(.78f+.027f*i)+i*.54f,1);
                float a=i*2.4f+t*.6f;
                Vector3 center=i<6?top:CharacterCompanionController.ShowerTray+Vector3.up*.025f;
                float radius=i<6?.112f+.122f*u:.143f+.213f*u;
                suds[i].position=center+new Vector3(radius*Mathf.Cos(a),u*(i<6?.18f:.09f),radius*Mathf.Sin(a));
                suds[i].localScale=Vector3.one*(.001f+flow*Mathf.Sin(u*Mathf.PI)*(.022f+.008f*(i%4)));
            }
        }

        void MakeWasher() {
            // Node 410 faces -X. Add a recessed animated load behind its rim.
            washer=BathGroup("Laundry cycle");
            washer.position=new Vector3(.714f,.64f,1.315f);
            var recess=BathPart(washer,"Drum opening",PrimitiveType.Cylinder,Vector3.zero,
                new Vector3(.464f,.006f,.464f),"434B6A");
            recess.localRotation=Quaternion.Euler(0,0,90);
            drum=new GameObject("Spin").transform;drum.SetParent(washer,false);
            for(int i=0;i<5;i++){
                float a=i*2*Mathf.PI/5;
                var fold=BathPart(drum,"Fabric",PrimitiveType.Sphere,new Vector3(-.012f,.125f*Mathf.Cos(a),.125f*Mathf.Sin(a)),
                    new Vector3(.024f,.155f,.218f),i%2==0?"F5B6C8":"B7DAD8");
                fold.localRotation=Quaternion.Euler(a*Mathf.Rad2Deg,0,0);
            }
            BathPart(drum,"Window",PrimitiveType.Sphere,new Vector3(-.024f,0,0),new Vector3(.042f,.46f,.46f),"B0DEF4AC",true,true);
            signal=BathPart(washer,"Wash light",PrimitiveType.Sphere,new Vector3(.043f,.403f,-.197f),
                new Vector3(.015f,.023f,.023f),"69EBC8");
            cloth=PlaceItem("HandTowel_01_Held",washer,Vector3.zero,Quaternion.identity);
        }
        void LaundryCycle(float t) {
            float inserted=BathEase((t-2.52f)/.56f);
            if(cloth){
                cloth.gameObject.SetActive(t<3.08f);
                var hands=(bathActor.Bone("rightHand").position+bathActor.Bone("leftHand").position)*.5f;
                var hold=hands+new Vector3(.066f,-.184f+.064f*inserted,0);
                cloth.position=Vector3.Lerp(hold,washer.position-Vector3.up*.075f,inserted);
                cloth.rotation=Quaternion.Euler(6*Mathf.Sin(5*t),90,10*inserted);
                cloth.localScale=Vector3.one*Mathf.Max(.01f,1-inserted);
            }
            signal.gameObject.SetActive(t>=4.91f&&t<9.68f);
            drum.gameObject.SetActive(t>=3.02f);
            float spin=Mathf.Max(0,t-4.91f);
            drum.localRotation=Quaternion.Euler(128*(1-Mathf.Cos(spin*2.85f)),0,0);
        }
        void BathStart(DayTask job) {
            BathStop();
            if(!Studio.Bath)return;
            FurnishBath();
            bathActor=controller;
            if(job==DayTask.Laundry){
                if(!washer)MakeWasher();
                washer.gameObject.SetActive(true);
            }else if(job==DayTask.Shower){
                if(!bathVeil)MakeVeil();
                if(!showerSpray)MakeSpray();
                doorWasHidden=showerDoor&&showerDoor.forceRenderingOff;
            }else if(job==DayTask.Toilet){
                bathActor.UseFurniture(1);
            }
            BathTick(job,0);
        }
        void BathTick(DayTask job,float t) {
            if(!bathActor)return;
            if(!Studio.Bath||bathActor!=controller){BathStop();return;}
            if(job==DayTask.Shower)Rinse(t);
            if(job==DayTask.Laundry)LaundryCycle(t);
            if(job==DayTask.Toilet&&t>=17.54f&&bathActor.RestTarget!=0)bathActor.Rest(0);
        }
        void BathStop() {
            if(bathActor&&bathActor.Furniture==1){
                if(bathActor.Resting)bathActor.Rest(0);
                else bathActor.UseFurniture(0);
            }
            if(bathActor&&bathActor.OnShowerTray){
                bathActor.UseShowerTray(false);
                if(showerDoor)showerDoor.forceRenderingOff=doorWasHidden;
            }
            if(bathVeil)bathVeil.gameObject.SetActive(false);
            if(showerSpray)showerSpray.gameObject.SetActive(false);
            if(washer)washer.gameObject.SetActive(false);
            bathActor=null;
        }
    }

    public partial class CharacterCompanionController {
        public float ToiletSit=>studio&&studio.Bath&&Furniture==1?Sitting:0f;
        public float NervousAmount=>activity==DayTask.Toilet&&!AtPastime?
            ToiletSit*Gate(activityTime-.92f,.94f,13.71f,2.43f)*(.87f+.13f*Mathf.Sin(activityTime*2.6f)):0;
        public static readonly Vector3 ShowerTray=new Vector3(-1.49f,.074f,-1.29f);
        public bool OnShowerTray {get;private set;}
        public void UseShowerTray(bool inside) {
            if(OnShowerTray==inside)return;
            OnShowerTray=inside;
            transform.SetPositionAndRotation(inside?ShowerTray:spot,Quaternion.Euler(0,inside?38:yaw,0));
        }
        void BathPose(DayTask job,float t) {
            if(Moving)return;
            if(job==DayTask.Toilet&&ToiletSit>0){
                // Reuse the ordinary seated pose, including its hem correction.
                // The porcelain seat is 0.570 m high vs the sofa's 0.615 m.
                float sit=ToiletSit;
                var hips=waist.position;
                hips.y-=(.045f+spot.y)*sit;
                waist.position=hips;
                void Plant(Leg leg,int side){
                    var ankle=leg.sole;
                    ankle.x=Mathf.Lerp(ankle.x,side*.071f,sit);
                    ankle.z=Mathf.Lerp(ankle.z,-.086f,sit);
                    ankle.y+=.009f*sit;
                    PoseLeg(leg,new Contact(ankle,Quaternion.Euler(8*sit,0,0)));
                }
                Plant(right,1);Plant(left,-1);
                float nerves=NervousAmount;
                float listen=Gate(t-10.23f,.78f,3.6f,1.02f)*sit;
                float relax=Gate(t-14.16f,1.1f,3.34f,.71f)*sit;
                float rub=Gate(t-1.33f,.83f,4.02f,1.08f)*nerves;
                Bone("spine").localRotation*=Quaternion.Euler(5*nerves-2*relax,0,0);
                Bone("head").localRotation*=Quaternion.Euler(5*nerves+6*rub-6*listen,12*listen,-3*nerves-6*listen);
                if(rub>.001f){
                    var hipsLocal=transform.InverseTransformPoint(hips);
                    for(int side=0;side<2;side++){
                        float sign=side==0?1:-1;
                        float flutter=Mathf.Sin(9.2f*t+side*2.52f);
                        var wrist=hipsLocal+new Vector3(sign*(.087f+.007f*flutter),.18f+.012f*sign,.234f);
                        HomeReach(side,wrist,new Vector3(-sign*.91f,-.09f,.32f),Vector3.up,rub,1.42f+.31f*flutter);
                    }
                }
            }else if(job==DayTask.Shower&&OnShowerTray){
                // The foot solver has already resolved the threshold pose.
                // Move the whole rig onto the raised tray without bending ankles.
                transform.SetPositionAndRotation(ShowerTray,Quaternion.Euler(0,38,0));
                float wash=Gate(t-1.2f,.76f,23.36f,.82f);
                float rinse=Gate(t-6.1f,.8f,3.1f,.68f)+Gate(t-18.4f,.92f,3.5f,1);
                float arms=Gate(t-8.56f,1.25f,10.21f,1.06f);
                float switchSide=Mathf.SmoothStep(0,1,(t-13.09f)/1.16f);
                float wipe=Gate(t-21.41f,1,3.08f,.82f);
                float sniff=Gate(t-9.11f,.87f,2.85f,.76f);
                float hum=Gate(t-11.74f,.72f,3.65f,.66f);
                float sway=wash*Mathf.Sin(t*2.1f);
                Bone("spine").localRotation*=Quaternion.Euler(4*wash+6*arms,5*sway+12*(1-2*switchSide)*arms,2*sway);
                Bone("head").localRotation*=Quaternion.Euler(9*wash-19*rinse+13*arms,6*sway+18*(2*switchSide-1)*arms,3*sway);
                Bone("neck").localRotation*=Quaternion.Euler(-5*sniff,0,4*hum*Mathf.Sin(t*5));
                var head=transform.InverseTransformPoint(Bone("head").position);
                for(int i=0;i<2;i++){
                    float side=i==0?1:-1;
                    float rub=Mathf.Sin(t*7.2f+side);
                    float lower=rinse;
                    Vector3 target=head+new Vector3(side*(.147f+.012f*rub),.096f+.029f*rub-.149f*lower,
                        .028f+.028f*Mathf.Sin(t*4+side)-.097f*lower);
                    target.y+=1.335f-transform.InverseTransformPoint(Bone(i==0?"rightUpperArm":"leftUpperArm").position).y;
                    // Work along each forearm, then sweep water off the cheeks.
                    float across=i==0?1-switchSide:switchSide;
                    Vector3 extended=new Vector3(side*.117f,1.09f,.39f);
                    Vector3 rubbing=new Vector3(-side*(.14f+.04f*rub),1.145f+.02f*rub,.301f-.06f*rub);
                    target=Vector3.Lerp(target,Vector3.Lerp(extended,rubbing,across),arms);
                    target=Vector3.Lerp(target,head+new Vector3(side*(.071f+.021f*rub),.035f-.065f*Mathf.Clamp01((t-22)/1.6f),.107f),wipe);
                    Vector3 fingers=Vector3.Lerp(new Vector3(-.41f*side,.94f,-.08f),new Vector3(-side*across,.1f,1-across),arms);
                    Reach(i==0,target,new Vector3(side,-.64f,.65f),fingers,
                          Vector3.Lerp(new Vector3(-.15f*side,-.08f,-1),Vector3.up,arms),wash);
                    PoseDigits(i,wash,false,true);
                }
            }else if(job==DayTask.Laundry){
                // Lower the hips while keeping both soles planted at the machine.
                float bend=Gate(t-.92f,1.38f,3.43f,1.22f);
                float load=Gate(t,.62f,3.96f,.94f);
                float press=Gate(t-4.14f,.78f,1.77f,.75f);
                float watch=Gate(t-5.6f,.81f,4.3f,.82f);
                if(bend>0){
                    waist.position-=(transform.forward*.133f+Vector3.up*.168f)*bend;
                    var r=new Contact(right.sole,Quaternion.identity);
                    var l=new Contact(left.sole,Quaternion.identity);
                    Ground(ref r);Ground(ref l);PoseLeg(right,r);PoseLeg(left,l);
                }
                Bone("spine").localRotation*=Quaternion.Euler(38*bend+7*press,0,0);
                Bone("head").localRotation*=Quaternion.Euler(16*load+12*press+18*watch-13*bend,5*watch*Mathf.Sin(t*2.85f),0);
                for(int i=0;i<2;i++){
                    float side=i==0?1:-1;
                    float h=1.335f-Bone(i==0?"rightUpperArm":"leftUpperArm").position.y;
                    Vector3 hold=new Vector3(.068f*side-.023f,h+1.098f-.352f*bend,.242f+.078f*bend);
                    Reach(i==0,hold,new Vector3(side,-.66f,-.6f),new Vector3(-.41f*side,-.28f,1),
                        Vector3.up,load);
                    Curl(i,1+1.68f*load,0);
                    if(i==0){
                        Reach(true,new Vector3(.171f,h+1.043f,.344f),new Vector3(1,-1,-.18f),Vector3.forward,Vector3.up,press);
                        if(press>0)Curl(0,1.6f,press);
                    }
                }
            }
        }
    }
}

