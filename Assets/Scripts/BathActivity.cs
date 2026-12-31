using UnityEngine;

namespace PinkCompanion {
    public partial class CharacterCompanionController {
        // All targets are relative to the actor. Reach() expects wrist height
        // relative to a reference shoulder, so convert back from the sink height.
        void SinkPose(float t,bool tidy){
            float lean=Gate(t,.93f,6f,.89f);
            if(lean<=0||Moving)return;
            if(tidy){
                float look=Mathf.Sin((t-.8f)*1.44f);
                Bone("head").localRotation*=Quaternion.Euler(-5*lean,13*look*lean,-4*look*lean);
                Bone("neck").localRotation*=Quaternion.Euler(-2*lean,4*look*lean,0);
                Vector3 head=transform.InverseTransformPoint(Bone("head").position);
                for(int i=0;i<2;i++){
                    float age=t-.15f-i*2.45f;
                    float touch=Gate(age,.58f,2.74f,.67f);
                    if(touch<=0)continue;
                    float sign=i==0?1:-1;
                    float comb=Ease((age-.57f)/1.37f);
                    var wrist=head+new Vector3(sign*(.137f+.027f*comb),.016f-.138f*comb,.103f-.123f*comb);
                    wrist.y+=1.335f-transform.InverseTransformPoint(Bone(i==0?"rightUpperArm":"leftUpperArm").position).y;
                    Reach(i==0,wrist,new Vector3(sign,-.64f,.51f),new Vector3(-.27f*sign,.9f,-.21f),
                        new Vector3(.13f*sign,-.1f,-.97f),touch);
                    PoseDigits(i,touch,false,true);
                }
                return;
            }
            // Keep both feet planted. Lift clear of the rim before leaning
            // forward to rinse, then draw the palms back to work up a lather.
            float rinse=Gate(t-.37f,.67f,1.9f,.48f)+Gate(t-3.52f,.51f,1.89f,.57f);
            float scrub=Gate(t-1.62f,.53f,2.55f,.69f);
            float rub=Mathf.Sin(10.2f*t)*scrub;
            float pitch=lean*(21+15*rinse);
            Bone("spine").localRotation*=Quaternion.Euler(pitch,0,0);
            Bone("chest").localRotation*=Quaternion.Euler(5*lean,1.6f*rub,0);
            Bone("neck").localRotation*=Quaternion.Euler(-5*lean,0,0);
            Bone("head").localRotation*=Quaternion.Euler((5-9*rinse)*lean,1.9f*rub,0);
            float lift=Gate(t,.57f,5.98f,.56f);
            float extend=Gate(t-.25f,.7f,5.42f,.64f);
            for(int i=0;i<2;i++){
                float sign=i==0?1:-1;
                float shoulder=Bone(i==0?"rightUpperArm":"leftUpperArm").position.y;
                float y=1.335f+1.212f-shoulder+.049f*(1-extend)+.007f*sign*rub;
                var wrist=new Vector3(sign*(.034f+.018f*rinse-.008f*scrub),y,
                    .264f+.19f*extend+.148f*rinse+.032f*sign*rub);
                Reach(i==0,wrist,new Vector3(sign,-1,-.18f),
                    new Vector3(-sign*(.13f+.18f*rinse),-.18f-.08f*rinse,1),
                    new Vector3(-sign*.51f*rinse,1,.12f),lift);
                PoseDigits(i,lift,false,true);
            }
        }
    }

    public partial class CompanionUI {
        public Material bathWater;
        GameObject runningTap;
        Transform stream;
        Transform[] lather;
        // From the outlet ring of Bathroom Sink (node 16), in Unity coordinates.
        static readonly Vector3 Outlet=new Vector3(.0013f,1.262f,-1.8214f);
        public bool WaterOn=>runningTap&&runningTap.activeInHierarchy&&stream.gameObject.activeSelf;
        void MakeBathProps(){
            runningTap=new GameObject("Rose sink water");
            runningTap.transform.SetParent(Studio.bath.transform,false);
            Transform Part(PrimitiveType type,string label,string tint,bool bubble){
                var part=GameObject.CreatePrimitive(type);
                part.name=label;
                if(part.TryGetComponent<Collider>(out var hit))hit.enabled=false;
                part.transform.SetParent(runningTap.transform,false);
                var r=part.GetComponent<MeshRenderer>();
                r.sharedMaterial=bathWater?bathWater:ceramic;
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows=false;
                var props=new MaterialPropertyBlock();
                props.SetColor("_Color",C(tint));
                props.SetFloat("_Bubble",bubble?1f:0f);
                r.SetPropertyBlock(props);
                return part.transform;
            }
            stream=Part(PrimitiveType.Cylinder,"Rinse","8FDDF9",false);
            lather=new Transform[10];
            for(int i=0;i<lather.Length;i++)
                lather[i]=Part(PrimitiveType.Sphere,"Soap pearl",i%3==0?"FFCADF":"B7EEFF",true);
        }
        void BathProps(bool active,float t){
            if(!active||!Studio.Bath||t<.64f||t>=5.6f){
                if(runningTap&&runningTap.activeSelf)runningTap.SetActive(false);
                return;
            }
            if(!runningTap)MakeBathProps();
            if(!runningTap.activeSelf)runningTap.SetActive(true);
            float Smooth(float v)=>Mathf.SmoothStep(0,1,v);
            float flow=Smooth((t-.64f)/.21f)*Smooth((2.15f-t)/.22f)
                +Smooth((t-3.66f)/.21f)*Smooth((5.18f-t)/.25f);
            stream.gameObject.SetActive(flow>.002f);
            var drop=new Vector3(0,-.25f,.026f)*flow;
            if(flow>.002f){
                float width=.014f*flow*(1+.05f*Mathf.Sin(27*t));
                stream.SetPositionAndRotation(Outlet+drop*.5f,Quaternion.FromToRotation(Vector3.down,drop.normalized));
                stream.localScale=new Vector3(width,drop.magnitude*.5f,width);
            }
            Vector3 mid=(controller.Bone("rightHand").position+controller.Bone("leftHand").position)*.5f;
            mid+=controller.transform.forward*.075f;
            float foam=Smooth((t-1.07f)/1.1f)*Smooth((5.58f-t)/1.55f);
            for(int i=0;i<lather.Length;i++){
                float a=i*2.4f+t;
                float age=Mathf.Repeat(t*(.77f+.04f*i)+i*.37f,1);
                bool floating=i>=6;
                float spread=floating?.034f+age*.109f:.044f;
                float rise=floating?.02f+.27f*age:.017f+.006f*Mathf.Sin(a*3);
                float size=floating?.025f*Mathf.Sin(age*Mathf.PI):.014f+.009f*(i%3);
                lather[i].position=mid+new Vector3(Mathf.Cos(a)*spread,rise,Mathf.Sin(a)*spread);
                lather[i].localScale=Vector3.one*Mathf.Max(.0001f,foam*size);
            }
        }
    }
}
