using UnityEngine;

namespace PinkCompanion {
    public enum MealKind { Sandwich, Pudding, Noodles }
    // Common positions in the character frame. Both the IK and the visible
    // props are driven by the same curves, even when advancing in test steps.
    static class HomeMotion {
        public const float Counter=.928f;
        public static float Ramp(float t,float start,float duration)=>Mathf.SmoothStep(0,1,(t-start)/duration);
        public static float Lift(float t)=>Ramp(t,.45f,.62f)*Ramp(10-t,.45f,.62f);
        public static float Bite(float t){
            float local=t<5?t:t-4;
            return Ramp(local,1.39f,1.14f)*Ramp(4.17f-local,0,1.03f);
        }
        public static Vector3 Scoop(float t,Vector3 head,MealKind food){
            float lift=Bite(t);
            var soup=food==MealKind.Pudding?
                new Vector3(.006f+.009f*Mathf.Sin(3*t),Counter+.046f,.425f+.009f*Mathf.Cos(3*t)):
                new Vector3(.01f+.019f*Mathf.Sin(4*t),Counter+.062f,.425f+.018f*Mathf.Cos(4*t));
            var lips=head+new Vector3(.003f,-.03f,.093f);
            return Vector3.Lerp(soup,lips,lift)+Vector3.up*(.046f*Mathf.Sin(lift*Mathf.PI));
        }
        public static float BreadSize(float t)=>1-.17f*Ramp(t,2.72f,.38f)-.19f*Ramp(t,6.72f,.38f);
        public static Quaternion BreadTilt(float t)=>Quaternion.Euler(-9*Bite(t),4*Mathf.Sin(t)*Bite(t),2*Bite(t));
        public static Vector3 BreadCenter(float t,Vector3 head){
            float bite=Bite(t);
            var plate=new Vector3(0,Counter+.006f+.023f*BreadSize(t),.424f);
            var lips=head+new Vector3(0,-.035f,.091f+.045f*BreadSize(t));
            return Vector3.Lerp(plate,lips,bite)+Vector3.up*(.057f*Mathf.Sin(bite*Mathf.PI));
        }
        public static float Stir(float t)=>Mathf.Clamp(t,.67f,9.34f)*3.5f;
        public static Vector3 Paddle(float t)=>new Vector3(.018f+.071f*Mathf.Cos(Stir(t)),
            Counter+.095f+.008f*Mathf.Sin(2*Stir(t)),.468f+.065f*Mathf.Sin(Stir(t)));
        public static Vector3 PaddleAxis(float t)=>new Vector3(.26f+.18f*Mathf.Cos(Stir(t)),1,-.44f).normalized;
        public static readonly Vector3 SpoonAxis=new Vector3(.75f,.48f,-.46f).normalized;
        public static Vector3 SpoonTurn(float t)=>Vector3.Slerp(SpoonAxis,new Vector3(.79f,-.38f,.52f).normalized,Bite(t));
        public static readonly Vector3 PenAxis=new Vector3(.58f,1,-.61f).normalized;
        public static Vector3 Nib(float t){
            float progress=Mathf.Clamp((t-1)*.48f,0,3.88f);
            int line=(int)progress;
            float f=progress-line;
            float along=Mathf.Min(1,f/.79f);
            float row=Ramp(f,.79f,.21f);
            float x=-.052f+.104f*(along-row);
            float wave=Mathf.Sin(81*along)*.0025f+Mathf.Sin(131*along)*.0011f;
            return new Vector3(x,Counter+.0016f+.022f*Mathf.Sin(Mathf.PI*row),
                .449f-.015f*(line+row)+wave);
        }
        public static Vector3 Game(float t)=>new Vector3(.023f*Mathf.Sin(2.18f*t),
            .904f+Lift(t)*(.204f+.009f*Mathf.Sin(4*t)),-.195f+.048f*Lift(t));
        public static Quaternion GameTilt(float t)=>Quaternion.Euler(54-30*Lift(t),-4*Mathf.Sin(t*2),-7*Mathf.Sin(2*t));
    }

    public partial class CharacterCompanionController {
        void HomeReach(int side,Vector3 wrist,Vector3 fingers,Vector3 thumb,float weight,float grip,float index=0){
            var shoulder=Bone(side==0?"rightUpperArm":"leftUpperArm");
            wrist.y+=1.335f-transform.InverseTransformPoint(shoulder.position).y;
            Reach(side==0,wrist,new Vector3(side==0?1:-1,-.77f,-.57f),fingers,thumb,weight);
            Curl(side,Mathf.Lerp(1,grip,weight),index*weight);
        }
        // Applied after the normal expression pass. Face() resets the two
        // mouth weights every frame, including the first frame after abort.
        void HomeBiteFace(){
            if(activity!=DayTask.Eat||!studio.Observing)return;
            float time=activityTime-3;
            if(time<0||time>10)return;
            if(time>=5)time-=4;
            float open=Gate(time-2.06f,.42f,.99f,.32f);
            float chew=Gate(time-3.22f,.31f,1.61f,.33f)*(.5f+.5f*Mathf.Sin(12*time));
            skin.SetBlendShapeWeight(indices[6],54*open+9*chew);
            skin.SetBlendShapeWeight(indices[8],24*open+11*chew);
        }
        void HomePose(DayTask job,float t){
            if(job!=DayTask.Cook&&job!=DayTask.Eat&&job!=DayTask.Write&&job!=DayTask.Phone&&job!=DayTask.Computer)return;
            float weight=Gate(t,.68f,9.98f,.68f);
            if(weight<=0)return;
            float bite=job==DayTask.Eat?HomeMotion.Bite(t):0;
            float lean=job==DayTask.Phone?9:job==DayTask.Write?26:job==DayTask.Computer?19:job==DayTask.Eat?19-10*bite:16;
            float gaze=job==DayTask.Phone?14:job==DayTask.Computer?10+11*Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*2)),3):21-13*bite;
            Bone("spine").localRotation*=Quaternion.Euler(lean*weight,0,0);
            Bone("head").localRotation*=Quaternion.Euler((gaze+1.3f*Mathf.Sin(3*t))*weight,weight*3.3f*Mathf.Sin(t*2),0);
            var hold=new Vector3(-.49f,-.52f,.8f);
            if(job==DayTask.Cook){
                var grip=HomeMotion.Paddle(t)+HomeMotion.PaddleAxis(t)*.128f;
                HomeReach(0,grip+new Vector3(.042f,.022f,-.049f),hold,Vector3.up,weight,2.84f);
                HomeReach(1,new Vector3(-.177f,1.054f,.345f),new Vector3(.23f,-.47f,1),Vector3.right,weight,2.1f);
            }else if(job==DayTask.Eat){
                var head=transform.InverseTransformPoint(Bone("head").position)-WorkOffset;
                if(meal==MealKind.Sandwich){
                    var at=WorkOffset+HomeMotion.BreadCenter(t,head);
                    for(int side=0;side<2;side++){
                        float sign=side==0?1:-1;
                        float halfGrip=(yogaOutfit?.070f:.053f)+.047f*HomeMotion.BreadSize(t);
                        var wrist=at+HomeMotion.BreadTilt(t)*new Vector3(sign*halfGrip,.006f-.02f*bite,-.055f);
                        HomeReach(side,wrist,new Vector3(-sign*(yogaOutfit?.36f:.65f),.04f,.73f),Vector3.up,weight,1.65f);
                    }
                    return;
                }
                var grip=HomeMotion.Scoop(t,head,meal)+HomeMotion.SpoonTurn(t)*.103f;
                var fingers=Vector3.Lerp(new Vector3(-.71f,.20f,.84f),new Vector3(-.71f,.62f,-.11f),bite);
                HomeReach(0,WorkOffset+grip-fingers*.054f,fingers,Vector3.up,weight,2.6f);
                HomeReach(1,WorkOffset+new Vector3(-.117f,.998f,.326f),new Vector3(.46f,-.22f,1),Vector3.up,weight,1.25f);
            }else if(job==DayTask.Write){
                var grip=HomeMotion.Nib(t)+HomeMotion.PenAxis*.049f;
                HomeReach(0,grip+new Vector3(.044f,.014f,-.051f),hold,Vector3.up,weight,2.37f,.08f);
                HomeReach(1,new Vector3(-.135f,.982f,.303f),new Vector3(.51f,-.36f,1),Vector3.right,weight,.32f);
            }else if(job==DayTask.Phone){
                var phone=HomeMotion.Game(t);
                for(int side=0;side<2;side++){
                    int sign=side==0?1:-1;
                    float press=.5f+.5f*Mathf.Sin(12*t+side*2);
                    var wrist=phone+HomeMotion.GameTilt(t)*new Vector3(sign*.088f,-.053f,-.045f+.006f*press);
                    HomeReach(side,wrist,new Vector3(-sign*.41f,.65f,.86f),new Vector3(-sign*.55f,.76f,-.59f),weight,2.16f+.3f*press);
                }
            }else{
                for(int side=0;side<2;side++){
                    int sign=side==0?1:-1;
                    float tap=Mathf.Max(0,Mathf.Sin(14*t+side*Mathf.PI));
                    var wrist=WorkOffset+new Vector3(sign*(yogaOutfit?.109f:.087f)+.017f*Mathf.Sin(4*t+side),1.005f-.009f*tap,.355f+.017f*Mathf.Cos(4.8f*t+side));
                    HomeReach(side,wrist,new Vector3(-sign*.18f,-.27f,1),Vector3.left*sign,weight,.9f+.39f*tap,.24f);
                }
            }
        }
    }

    public partial class CompanionUI {
        public Material homeDisplay;
        Transform homeSet,homeTool,homeFood;
        Renderer homePanel;
        MaterialPropertyBlock displayProps;
        Transform[] kitchenSteam;
        Quaternion nibRotation;
        public bool HomePropsActive=>homeSet&&homeSet.gameObject.activeInHierarchy;
        MealKind servedMeal;
        MealKind? orderedMeal;
        bool mealFinished;
        public string MealName=>servedMeal==MealKind.Sandwich?"三明治":servedMeal==MealKind.Pudding?"布丁":"汤面";
        void RequestMeal(MealKind? kind){
            if(!Studio.Kitchen||Activity==DayTask.Eat)return;
            RequestJob(DayTask.Eat);
            // Scheduling releases any previous desk job first. Keep the order
            // only for the current walk, never for an unrelated later meal.
            if(Observing&&(task==DayTask.Eat||requestedNext==DayTask.Eat))orderedMeal=kind;
        }
        MealKind PickOwnMeal(){
            // Sample among the two alternatives to the last finished meal.
            // Prefer a warm bowl while resting and a cool dessert on hot days.
            bool warm=Cold||Period||HasShawl||SeasonIndex==3||TiredOfFood;
            int sandwich=care.lastMeal==0?0:4;
            int pudding=care.lastMeal==1?0:warm?1:SeasonIndex==1?7:3;
            int noodles=care.lastMeal==2?0:warm?10:SeasonIndex==1?1:4;
            int roll=Random.Range(0,sandwich+pudding+noodles);
            return roll<sandwich?MealKind.Sandwich:roll<sandwich+pudding?MealKind.Pudding:MealKind.Noodles;
        }
        void ChooseMeal(){
            orderedByPlayer=orderedMeal.HasValue;
            servedMeal=orderedMeal??PickOwnMeal();
            orderedMeal=null;
            mealFinished=false;
            if(Random.value<.66f)DeskDuration+=Random.value<.5f?4.8f:6.4f;
            activityName.text=rooms[Studio.RoomId]+(orderedByPlayer?"  ·  吃":"  ·  小粉选了")+MealName;
            activityText.text=servedMeal switch {
                MealKind.Sandwich=>"我把番茄夹在中间了，这回应该不会掉。",
                MealKind.Pudding=>"晃一晃盘子，布丁也跟着跳舞。",
                _=>"先吹一吹。今天的汤面还冒着热气呢。"
            };
        }
        static string SnackLabel(string name)=>name=="ButterToast_01"?"吃三明治":name=="Strawberry_01"?"草莓布丁":"吃布丁";
        MealKind PrepareSnack(Transform item,string name){
            if(name!="ButterToast_01")return MealKind.Pudding;
            MakeSandwich(item);
            return MealKind.Sandwich;
        }
        // The toast prefab includes its own plate. Keep that on the table
        // while both slices, the salad and filling share one grip transform.
        Transform MakeSandwich(Transform plate){
            Renderer toast=null;
            foreach(var part in plate.GetComponentsInChildren<Renderer>(true))
                if(part.name=="Toast"){toast=part;break;}
            var stack=HomeGroup(plate,"Tomato sandwich",new Vector3(0,.029f,0));
            if(toast){
                var center=toast.transform.TransformPoint(toast.localBounds.center);
                var slice=HomeGroup(stack,"Bread",Vector3.zero);
                toast.transform.SetParent(slice,true);
                toast.transform.localPosition-=slice.InverseTransformPoint(center);
                slice.localScale=new Vector3(1,.464f,1);
                slice.localPosition=new Vector3(0,-.016f,0);
                var top=Instantiate(slice,stack,false);
                top.localPosition=new Vector3(.001f,.016f,-.001f);
                top.localRotation=Quaternion.Euler(0,5,0);
            }else{
                for(int sign=-1;sign<=1;sign+=2)
                    PanelPiece(stack,"Bread",new Vector3(0,.016f*sign,0),new Vector3(.101f,.015f,.096f),"FFE1AA");
            }
            PanelPiece(stack,"Cheddar",new Vector3(0,-.006f,0),new Vector3(.1f,.004f,.098f),"FFB638").localRotation=Quaternion.Euler(0,-7,0);
            for(int i=0;i<4;i++){
                var angle=Quaternion.Euler(0,i*90,0);
                var leaf=HomePart(stack,"Lettuce",PrimitiveType.Sphere,angle*new Vector3(.003f,-.001f,.033f),new Vector3(.086f,.009f,.057f),"8EBF5A");
                leaf.localRotation=angle*Quaternion.Euler(1,0,3);
            }
            for(int i=-1;i<=1;i+=2){
                var tomato=HomePart(stack,"Tomato",PrimitiveType.Cylinder,new Vector3(.021f*i,.004f,.019f*i),new Vector3(.066f,.0039f,.066f),"F75036");
                tomato.localRotation=Quaternion.Euler(2*i,0,-2*i);
            }
            return stack;
        }

        Transform HomePart(Transform parent,string label,PrimitiveType type,Vector3 pos,Vector3 size,string color){
            var o=GameObject.CreatePrimitive(type);
            o.name=label;
            if(o.TryGetComponent<Collider>(out var c))c.enabled=false;
            var tf=o.transform;
            tf.SetParent(parent,false);tf.localPosition=pos;tf.localScale=size;
            var r=o.GetComponent<MeshRenderer>();r.sharedMaterial=ceramic;
            var block=new MaterialPropertyBlock();
            block.SetColor("_Color",C(color));r.SetPropertyBlock(block);
            return tf;
        }
        Transform HomeGroup(Transform parent,string label,Vector3 pos){
            var tf=new GameObject(label).transform;
            tf.SetParent(parent,false);tf.localPosition=pos;
            return tf;
        }
        void HomePanel(Transform parent,Vector3 pos,float width,float height,float pitch,int mode){
            var quad=HomePart(parent,"Display",PrimitiveType.Quad,pos,new Vector3(width,height,1),"FFFFFF");
            quad.localRotation=Quaternion.Euler(pitch,0,0);
            var r=quad.GetComponent<Renderer>();r.sharedMaterial=homeDisplay;
            var props=new MaterialPropertyBlock();
            props.SetFloat("_Mode",mode);
            if(mode==0&&phoneWallpaper)props.SetTexture("_Wallpaper",PhonePrint());
            r.SetPropertyBlock(props);
            if(mode!=2){homePanel=r;displayProps=props;}
        }
        void HomeStart(DayTask job){
            HomeStop();
            if(job!=DayTask.Cook&&job!=DayTask.Eat&&job!=DayTask.Write&&job!=DayTask.Phone&&job!=DayTask.Computer)return;
            homeSet=HomeGroup(controller.transform,"Daily • "+job,Vector3.zero);
            if(IsDeskJob(job))homeSet.localPosition=controller.WorkOffset;
            else if(job!=DayTask.Phone)
                homeSet.localPosition=Vector3.down*controller.transform.position.y;
            const float h=HomeMotion.Counter;
            switch(job){
                case DayTask.Cook:
                    MakeCookingSet();break;
                case DayTask.Eat:
                    var dish=servedMeal==MealKind.Sandwich?"ButterToast_01":servedMeal==MealKind.Pudding?"Pudding_01":"SoupNoodles_01";
                    var bowl=PlaceItem(dish,homeSet,new Vector3(0,h,.424f),Quaternion.identity);
                    if(servedMeal==MealKind.Sandwich){homeTool=MakeSandwich(bowl);break;}
                    if(servedMeal==MealKind.Pudding)PlaceItem("Strawberry_01",homeSet,new Vector3(-.152f,h,.47f),Quaternion.Euler(0,16,0));
                    if(bowl)foreach(var part in bowl.GetComponentsInChildren<Transform>())
                        if(part.name=="Spoon")part.gameObject.SetActive(false);
                    homeTool=HomeGroup(homeSet,"Porcelain spoon",Vector3.zero);
                    HomePart(homeTool,"Spoon bowl",PrimitiveType.Sphere,Vector3.zero,new Vector3(.05f,.01f,.033f),"FFECE7");
                    var handle=HomePart(homeTool,"Handle",PrimitiveType.Cylinder,HomeMotion.SpoonAxis*.074f,new Vector3(.01f,.065f,.01f),"E598A0");
                    handle.localRotation=Quaternion.FromToRotation(Vector3.up,HomeMotion.SpoonAxis);
                    homeFood=HomePart(homeTool,"Mouthful",PrimitiveType.Sphere,Vector3.up*.008f,new Vector3(.039f,.013f,.028f),servedMeal==MealKind.Pudding?"FFE797":"FFBC6D");
                    break;
                case DayTask.Write:
                    PlaceItem("Letter_01",homeSet,new Vector3(0,h,.426f),Quaternion.identity);
                    PlaceItem("Envelope_01",homeSet,new Vector3(-.163f,h,.527f),Quaternion.Euler(0,11,0));
                    HomePanel(homeSet,new Vector3(0,h+.00145f,.426f),.126f,.072f,90,3);
                    homeTool=PlaceItem("Pen_01",homeSet,Vector3.zero,Quaternion.identity);
                    // The imported local forward direction depends on FBX axis conversion.
                    Vector3 from=Vector3.forward;
                    if(homeTool)foreach(var part in homeTool.GetComponentsInChildren<Transform>())
                        if(part.name=="Grip"&&homeTool.InverseTransformPoint(part.position).z>0)from=Vector3.back;
                    nibRotation=Quaternion.FromToRotation(from,HomeMotion.PenAxis);
                    break;
                case DayTask.Phone:
                    homeTool=HomeGroup(homeSet,"Cloud hop",Vector3.zero);
                    var mobile=PlaceItem("Phone_01",homeTool,Vector3.left*.075f,Quaternion.Euler(0,0,-90));
                    if(mobile)foreach(var part in mobile.GetComponentsInChildren<Renderer>()){
                        if(part.name!="Screen")continue;
                        if(homeTool.InverseTransformPoint(part.bounds.center).z>0)
                            mobile.localRotation*=Quaternion.Euler(0,180,0);
                        part.enabled=false;
                    }
                    HomePanel(homeTool,new Vector3(0,0,-.0049f),.137f,.068f,0,0);
                    break;
                case DayTask.Computer:
                    homePanel=stationDisplay;displayProps=stationProps;break;
            }
            HomeTick(job,0);
        }
        void MakeCookingSet(){
            var stove=HomeGroup(homeSet,"Vegetable soup",new Vector3(.018f,HomeMotion.Counter,.468f));
            Transform Disc(string name,float y,float width,float height,string color)=>
                HomePart(stove,name,PrimitiveType.Cylinder,Vector3.up*y,new Vector3(width,height*.5f,width),color);
            Disc("Induction ring",.013f,.26f,.026f,"DB758C");
            Disc("Hotplate",.026f,.245f,.007f,"624957");
            Disc("Enamel pot",.068f,.225f,.079f,"FFBFBA");
            Disc("Rolled rim",.107f,.229f,.009f,"FFE9C4");
            Disc("Broth",.112f,.212f,.005f,"F3B15B");
            for(int i=-1;i<=1;i+=2)HomePart(stove,"Handle",PrimitiveType.Cube,new Vector3(i*.147f,.076f,-.014f),new Vector3(.086f,.029f,.044f),"B56161");
            homeFood=HomeGroup(stove,"Vegetables",Vector3.up*.114f);
            for(int i=0;i<9;i++){
                float d=i%2==0?.075f:.05f;
                HomePart(homeFood,"Garnish",i%2==0?PrimitiveType.Sphere:PrimitiveType.Cube,
                    new Vector3(Mathf.Sin(2.41f*i)*d,0,Mathf.Cos(2.41f*i)*d),new Vector3(.019f,.014f,.017f),i%2==0?"98C56D":"FA7149");
            }
            homeTool=HomeGroup(homeSet,"Soup ladle",Vector3.zero);
            HomePart(homeTool,"Wood",PrimitiveType.Cylinder,Vector3.up*.094f,new Vector3(.016f,.095f,.016f),"B47A4C");
            HomePart(homeTool,"Paddle",PrimitiveType.Sphere,Vector3.up*.023f,new Vector3(.047f,.069f,.013f),"D89657");
            kitchenSteam=new Transform[5];
            for(int i=0;i<kitchenSteam.Length;i++){
                var part=kitchenSteam[i]=HomePart(stove,"Steam",PrimitiveType.Sphere,Vector3.zero,Vector3.one,"FFF6E894");
                part.GetComponent<Renderer>().sharedMaterial=bathWater;
            }
        }
        void HomeTick(DayTask job,float t){
            if(!homeSet)return;
            if(homePanel){
                displayProps.SetFloat("_Age",t);
                homePanel.SetPropertyBlock(displayProps);
            }
            if(!homeTool)return;
            if(job==DayTask.Phone){
                homeTool.localPosition=HomeMotion.Game(t);homeTool.localRotation=HomeMotion.GameTilt(t);
            }else if(job==DayTask.Write){
                homeTool.localRotation=nibRotation;
                homeTool.localPosition=HomeMotion.Nib(t)+HomeMotion.PenAxis*.0725f-nibRotation*(Vector3.up*.0056f);
            }else if(job==DayTask.Cook){
                homeTool.localPosition=HomeMotion.Paddle(t);
                homeTool.localRotation=Quaternion.FromToRotation(Vector3.up,HomeMotion.PaddleAxis(t));
                homeFood.localRotation=Quaternion.Euler(0,-66*t,0);
                for(int i=0;i<kitchenSteam.Length;i++){
                    float k=Mathf.Repeat(t*.94f+i*.2f,1);
                    kitchenSteam[i].localPosition=new Vector3(.06f*Mathf.Cos(2*i+k*3),.11f+.199f*k,.04f*Mathf.Sin(i));
                    kitchenSteam[i].localScale=new Vector3(.037f,.052f,.04f)*Mathf.Sin(k*Mathf.PI);
                }
            }else if(job==DayTask.Eat){
                var head=homeSet.InverseTransformPoint(controller.Bone("head").position);
                if(servedMeal==MealKind.Sandwich){
                    homeTool.localRotation=HomeMotion.BreadTilt(t);
                    homeTool.localScale=Vector3.one*HomeMotion.BreadSize(t);
                    homeTool.localPosition=HomeMotion.BreadCenter(t,head)-homeTool.parent.localPosition;
                    return;
                }
                homeTool.localPosition=HomeMotion.Scoop(t,head,servedMeal);
                homeTool.localRotation=Quaternion.FromToRotation(HomeMotion.SpoonAxis,HomeMotion.SpoonTurn(t));
                float turn=t<5?t:t-4;
                homeFood.localScale=new Vector3(.039f,.013f,.028f)*(1-HomeMotion.Ramp(turn,2.63f,.33f));
            }
        }
        void HomeStop(){
            if(homeSet){homeSet.gameObject.SetActive(false);Destroy(homeSet.gameObject);}
            homeSet=homeTool=homeFood=null;
            homePanel=null;displayProps=null;kitchenSteam=null;
        }
    }
}
