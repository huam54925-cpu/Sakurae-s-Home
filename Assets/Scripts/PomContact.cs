using System.Collections.Generic;
using UnityEngine;

namespace PinkCompanion {
    // The screen drag moves a compliant sphere towards the visible skinned surface.
    // Its Z stop is the first point of contact, not a fixed plane across the body.
    public sealed partial class PomContact:MonoBehaviour {
        public CharacterCompanionController actor;
        public Material plushMaterial;
        [System.Serializable] public struct Patch {
            public int a,b,c,code;
            public float x,y;
        }
        [HideInInspector] public Patch[] extra;
        [HideInInspector] public byte[] hairHits;
        public int HitKind {get;private set;}
        MaterialPropertyBlock block;
        Renderer skinTarget,outfitTarget;
        // The shawl is shared between outfits. Query its current skin just like
        // a garment, without parenting either the toy or its proxy to the rig.
        internal SkinnedMeshRenderer ShawlSurface {get;set;}
        const int ShawlKind=7;
        Vector3 hit,surfaceVelocity,trackedPoint;
        int trackedLayer,trackedIndex;
        float warmth;
        static readonly int Point=Shader.PropertyToID("_TouchPosRadius"), Direction=Shader.PropertyToID("_TouchNormal"),
            Drag=Shader.PropertyToID("_TouchDrag"), State=Shader.PropertyToID("_TouchState"), Motion=Shader.PropertyToID("_ClothMotion");
        public void RenderOn(Renderer face,Renderer body){skinTarget=face;outfitTarget=body;}
        public void FabricStep(float phase,float stride,float free){
            if(actor.name!="Rose"&&actor.name!="Summer"&&actor.name!="Winter")return;
            if(block==null)block=new MaterialPropertyBlock();
            var outfit=outfitTarget?outfitTarget:actor.dress;
            outfit.GetPropertyBlock(block);
            block.SetVector(Motion,new Vector4(phase,stride,actor.transform.position.y,free));
            outfit.SetPropertyBlock(block);
        }
        void Contact(float r,float dt,bool reset=false){
            if(block==null)block=new MaterialPropertyBlock();
            var pressure=reset?0:Mathf.Clamp01(Push);
            float target=Held&&Zone!=0&&(HitKind==2||HitKind==3)?pressure:0;
            warmth=reset?0:Mathf.MoveTowards(warmth,target,dt*(target>warmth?1.6f:2.35f));
            var force=new Vector4(pressure,warmth,HitKind,Indentation);
            void Apply(Renderer layer){
                layer.GetPropertyBlock(block);
                block.SetVector(Point,new Vector4(hit.x,hit.y,hit.z,1f/(r*1.35f)));
                block.SetVector(Direction,worldNormal);
                block.SetVector(Drag,shear);
                block.SetVector(State,force);
                layer.SetPropertyBlock(block);
            }
            Apply(skinTarget?skinTarget:actor.skin);
            Apply(outfitTarget?outfitTarget:actor.dress);
            Apply(actor.hair);
            if(ShawlSurface)Apply(ShawlSurface);
        }
        [HideInInspector] public byte[] faceSides,bodyZones;
        [Range(.04f,.095f)] public float radius=.074f;
        [Range(.01f,.060f)] public float closeRadius=.040f;
        [Range(.25f,1)] public float cheekStrength=.86f;
        [Range(.1f,.42f)] public float squash=.32f;
        [Range(.2f,1)] public float bodyResponse=.95f;
        public bool Active {get;private set;}
        public bool Held {get;private set;}
        public int Zone {get;private set;}
        public int Side {get;private set;}
        public float Push {get;private set;}
        public float Cheek=>Mathf.Max(left,right);
        public float Focus {get;private set;}
        public Transform Ball=>toy?toy.transform:null;
        Camera lens=>actor.mainCamera;
        Mesh faceSample,bodySample,hairSample,shawlSample;
        PomVisual toy;
        readonly List<Vector3> vertices=new List<Vector3>(8192);
        int leftKey,rightKey,leftLid,rightLid,blinkKey,pointer=-1000,turnFinger=-1000;
        float turnX;
        float left,right,time,peak,goal,hold,lean,cheekTarget,probeClock;
        Vector2 finger,uv,velocity,swipe;
        Vector3 normal;
        bool wasNear;
        public void EnableToy(){
            if(Active||actor.Moving)return;
            if(!toy){
                var obj=new GameObject("Rose pom");
                toy=obj.AddComponent<PomVisual>();toy.Init(plushMaterial);MakeProxy();
                var mesh=actor.skin.sharedMesh;
                leftKey=mesh.GetBlendShapeIndex("Pom_L");rightKey=mesh.GetBlendShapeIndex("Pom_R");
                leftLid=mesh.GetBlendShapeIndex("Fcl_EYE_Close_L");rightLid=mesh.GetBlendShapeIndex("Fcl_EYE_Close_R");
                blinkKey=mesh.GetBlendShapeIndex("Fcl_EYE_Close");
                hairSample=new Mesh();hairSample.MarkDynamic();faceSample=new Mesh();bodySample=new Mesh();faceSample.MarkDynamic();bodySample.MarkDynamic();
            }
            Active=true;wasNear=actor.CloseUp;
            toy.gameObject.SetActive(true);time=0;velocity=swipe=Vector2.zero;
            ResetPhysics(true);normal=worldNormal=-lens.transform.forward;uv=finger=new Vector2(.23f,.54f);
            actor.FaceMe();
        }
        public void DisableToy(){
            if(!Active)return;
            Active=false;Held=false;pointer=turnFinger=-1000;
            actor.FaceMe();
            HitKind=0;Contact(1,0,true);
            toy.gameObject.SetActive(false);ResetPhysics(false);
            Zone=Side=0;Push=peak=goal=left=right=hold=cheekTarget=lean=0;
            actor.skin.SetBlendShapeWeight(leftKey,0);actor.skin.SetBlendShapeWeight(rightKey,0);
            actor.skin.SetBlendShapeWeight(leftLid,0);actor.skin.SetBlendShapeWeight(rightLid,0);
            actor.ClearPomPose();
        }
        void OnDisable()=>DisableToy();
        void OnApplicationPause(bool paused){if(paused)Cancel();}
        void OnApplicationFocus(bool focused){if(!focused)Cancel();}
        void OnDestroy(){
            if(hairSample)Destroy(hairSample);
            if(shawlSample)Destroy(shawlSample);
            if(proxy)Destroy(proxy.gameObject);else if(toy)Destroy(toy.gameObject);
            if(faceSample)Destroy(faceSample);
            if(bodySample)Destroy(bodySample);
        }
        Vector2 ScreenUV(Vector2 position){
            Vector3 p=lens.ScreenToViewportPoint(position);
            return new Vector2(Mathf.Clamp(p.x,.075f,.925f),Mathf.Clamp(p.y,.122f,.914f));
        }
        public void Begin(int id,Vector2 point){
            if(!Active)return;
            if(Held){
                if(id!=pointer&&turnFinger==-1000){turnFinger=id;turnX=point.x;}
                return;
            }
            Held=true;pointer=id;hold=releaseTime=0;
            finger=ScreenUV(point);probeClock=1;
        }
        public void Move(int id,Vector2 point){
            if(Held&&id==pointer)finger=ScreenUV(point);
            else if(Held&&id==turnFinger){
                float dx=(point.x-turnX)/Mathf.Max(1,lens.pixelWidth);
                turnX=point.x;actor.TurnForPom(dx);probeClock=1;
            }
        }
        public void End(int id){
            if(id==turnFinger)turnFinger=-1000;
            if(Held&&id==pointer)Cancel();
        }
        public void Cancel(){
            if(Held&&Zone!=0){
                velocityWorld=Vector3.ClampMagnitude(velocityWorld*.5f+worldNormal*Mathf.Clamp(LoadNewtons*.11f,0,.52f),1.4f);
                releaseTime=.19f;
            }
            surfaceVelocity=Vector3.zero;trackedLayer=0;
            Held=false;pointer=turnFinger=-1000;goal=cheekTarget=0;Zone=Side=0;
            velocity=Vector2.ClampMagnitude(velocity*.18f+new Vector2(uv.x<.5f?-.6f:.6f,.35f),1);
        }
        struct Sample {
            public float near,min2,cheek2,priority;
            public Vector3 at;
            public int zone,side,cheekSide,kind,layer,index;
            public Vector3 previousPoint;
        }
        // Probe in skin-local coordinates. BakeMesh samples the animated pose, using
        // the same vertex IDs as the compact region maps prepared at import.
        void Measure(SkinnedMeshRenderer skin,Mesh work,Ray ray,float rad,int kind,ref Sample best){
            bool face=kind==2;
            var codes=face?faceSides:kind==5?hairHits:bodyZones;
            skin.BakeMesh(work);
            work.GetVertices(vertices);
            // BakeMesh emits coordinates relative to the renderer transform.
            // The floating shawl's renderer matrix may instead point to its
            // dynamic chest bone; avoid applying that transform a second time.
            var matrix=kind==ShawlKind?skin.transform.worldToLocalMatrix:skin.worldToLocalMatrix;
            var start=matrix.MultiplyPoint3x4(ray.origin);
            var axis=matrix.MultiplyVector(ray.direction).normalized;
            float limit=rad*rad;
            var local=kind==ShawlKind?skin.transform.localToWorldMatrix:skin.localToWorldMatrix;
            int count=vertices.Count+(kind==3?extra.Length:0);
            for(int i=0;i<count;i++){
                int code;
                Vector3 pos;
                if(i<vertices.Count){
                    code=kind==ShawlKind?2:codes[i];
                    if(code==255||(!face&&code==0))continue;
                    pos=vertices[i];
                }else{
                    var sample=extra[i-vertices.Count];
                    code=sample.code;
                    pos=vertices[sample.a]*(1-sample.x-sample.y)+vertices[sample.b]*sample.x+vertices[sample.c]*sample.y;
                }
                if(kind==3&&actor.Fullness>.0001f)pos=matrix.MultiplyPoint3x4(actor.MealPoint(local.MultiplyPoint3x4(pos)));
                // Follow the same vertex (or barycentric patch) between probes.
                // Differencing two successive hit positions would incorrectly
                // count the user's swipe as movement of the actor.
                if(kind==trackedLayer&&i==trackedIndex)best.previousPoint=local.MultiplyPoint3x4(pos);
                var v=pos-start;
                float z=Vector3.Dot(v,axis);
                if(z<0)continue;
                float d2=(v-axis*z).sqrMagnitude;
                if(d2<limit*2.56f)cloud.Add(local.MultiplyPoint3x4(pos));
                if(d2>=limit)continue;
                if(face&&code>0&&d2<best.cheek2){
                    best.cheek2=d2;best.cheekSide=code==1?-1:1;
                }
                best.min2=Mathf.Min(d2,best.min2);
                float stop=z-Mathf.Sqrt(limit-d2);
                best.near=Mathf.Min(best.near,stop);
                // Prioritise direct touches when a neighbouring surface (e.g. a cuff)
                // grazes the rim. Still stop at the frontmost surface for rendering.
                float priority=stop+2.25f*d2/rad;
                // If two surfaces almost coincide, favour a visible cloth layer.
                if((code&16)!=0||kind==ShawlKind)priority-=.003f;
                if(kind==trackedLayer)priority-=.00175f;
                // Keep the ball against the frontmost hair, but retain a centred
                // cheek gesture as the facial morph moves the cheek inwards.
                if(kind==5&&best.zone==1&&best.cheek2<limit*(Zone==1?.56f:.36f))continue;
                if(priority>=best.priority)continue;
                best.priority=priority;best.at=local.MultiplyPoint3x4(pos);
                best.layer=kind;best.index=i;
                best.kind=kind==3&&(code&32)!=0?6:kind==3&&(code&16)!=0?4:kind;
                best.zone=face?1:code&7;
                best.side=face||kind==5||kind==ShawlKind?(actor.transform.InverseTransformPoint(best.at).x>0?1:-1):((code&8)!=0?1:-1);
            }
        }
        float freeDepth;
        Ray contactRay;
        void Probe(Ray ray,float r,float dt){
            contactRay=ray;
            cloud.Clear();
            var b=new Sample{near=100,min2=100,cheek2=100,priority=100,previousPoint=trackedPoint};
            bool Near(Renderer layer){
                var bounds=layer.bounds;
                bounds.Expand(2*r);
                return bounds.IntersectRay(ray);
            }
            if(Near(actor.skin))Measure(actor.skin,faceSample,ray,r,2,ref b);
            if(Near(actor.dress))Measure(actor.dress,bodySample,ray,r,3,ref b);
            if(Near(actor.hair))Measure(actor.hair,hairSample,ray,r,5,ref b);
            if(ShawlSurface&&ShawlSurface.enabled&&ShawlSurface.gameObject.activeInHierarchy&&Near(ShawlSurface)){
                if(!shawlSample){shawlSample=new Mesh();shawlSample.MarkDynamic();}
                Measure(ShawlSurface,shawlSample,ray,r,ShawlKind,ref b);
            }
            int zone=b.zone;
            if(zone!=Zone)hold=0;
            Zone=zone;Side=b.side;
            if(zone!=0&&trackedLayer==b.layer&&dt>.00001f&&(b.at-trackedPoint).sqrMagnitude<r*r*2.25f){
                var motion=Vector3.ClampMagnitude((b.previousPoint-trackedPoint)/dt,1.25f);
                surfaceVelocity=Vector3.Lerp(surfaceVelocity,motion,1-Mathf.Exp(-36*dt));
            }else surfaceVelocity=Vector3.zero;
            trackedLayer=b.layer;trackedIndex=b.index;trackedPoint=b.at;
            if(zone==0){cheekTarget=goal=0;return;}
            if(HitKind!=b.kind||(b.at-hit).sqrMagnitude>r*r)warmth=0;
            HitKind=b.kind;hit=b.at;
            hold+=dt;
            var n=(ray.GetPoint(b.near)-b.at).normalized;
            float proximity=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.33f,.99f,Mathf.Sqrt(b.min2)/r));
            float strength=.52f+.48f*Mathf.Clamp01(hold/.38f);
            goal=proximity*Mathf.Min(1,strength+swipe.magnitude*.21f);
            cheekTarget=0;
            if(zone==1&&b.cheekSide!=0&&b.cheek2<r*r*.78f){
                float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.90f,Mathf.Sqrt(b.cheek2)/r));
                cheekTarget=fade*goal;Side=b.cheekSide;
                var sideOut=actor.transform.right*Side;
                n=Vector3.Slerp(n,(sideOut*.93f-ray.direction).normalized,fade);
            }
            normal=n.sqrMagnitude>.01f&&Vector3.Dot(n,ray.direction)<-.03f?n:-ray.direction;
            freeDepth=b.near;
        }
        public void Step(float dt){
            if(!Active&&Focus<=0)return;
            float focus=Active&&actor.CloseUp?1:0;
            Focus=Mathf.MoveTowards(Focus,focus,dt*3.4f);
            if(!Active)return;
            if(actor.Moving||actor.Picking||(actor.studio.Free&&actor.activity!=DayTask.PlayPom)){DisableToy();return;}
            if(wasNear!=actor.CloseUp){wasNear=actor.CloseUp;Cancel();}
            if(dt<=0)return;
            dt=Mathf.Min(.10f,dt);
            time+=dt;
            Vector2 target=Held?finger:new Vector2(.215f+.017f*Mathf.Sin(time*1.8f),.56f-.23f*Focus+.026f*Mathf.Sin(time*2.6f));
            Vector2 oldUV=uv;
            uv=Vector2.SmoothDamp(uv,target,ref velocity,Held?.048f:.205f,5,dt);
            uv.x=Mathf.Clamp(uv.x,.061f,.939f);uv.y=Mathf.Clamp(uv.y,.112f,.928f);
            float k=1-Mathf.Exp(-22*dt);
            Vector2 change=(uv-oldUV)/Mathf.Max(.001f,dt);
            swipe=Vector2.Lerp(swipe,Vector2.ClampMagnitude(new Vector2(-change.x,change.y)*1.65f,1),k);
            Ray ray=lens.ViewportPointToRay(uv);
            float r=Mathf.Lerp(radius,closeRadius,Focus);
            probeClock+=dt;
            // Sample underneath the travelling ball, not a fingertip which may
            // already have crossed to the opposite side of the screen.
            if(Held&&(probeClock>=.032f||(uv-oldUV).sqrMagnitude>.00009f||velocityWorld.sqrMagnitude>.09f)){
                Ray probe=ray;
                if(placed){
                    var lookAhead=Vector3.ClampMagnitude(velocityWorld*(.5f*dt),r*.52f);
                    var view=lens.WorldToViewportPoint(centre+lookAhead);
                    if(view.z>lens.nearClipPlane)probe=lens.ViewportPointToRay(view);
                }
                Probe(probe,r,Mathf.Min(.05f,probeClock));probeClock=0;
            }
            if(!Held)goal=cheekTarget=0;
            Integrate(ray,r,dt);
            left=Mathf.Lerp(left,Side<0?cheekTarget*Mathf.Clamp01(Push*1.55f):0,1-Mathf.Exp(-dt*(Held?21:11)));
            right=Mathf.Lerp(right,Side>0?cheekTarget*Mathf.Clamp01(Push*1.55f):0,1-Mathf.Exp(-dt*(Held?21:11)));
            actor.DrivePom(Zone==5?1:Zone,Side,Mathf.Clamp01(Push)*bodyResponse*(Zone==5?.43f:1),swipe,dt);
            Contact(r,dt);
            var camera=lens.transform;
            lean=Mathf.Lerp(lean,Mathf.Clamp(-change.x*16,-23,23),k);
            var roll=Quaternion.AngleAxis(lean+3*Mathf.Sin(time*3),Vector3.forward);
            var tilt=rollAngle.sqrMagnitude>.0001f?Quaternion.AngleAxis(rollAngle.magnitude,rollAngle.normalized):Quaternion.identity;
            toy.transform.rotation=tilt*Quaternion.LookRotation(centre-camera.position,camera.up)*roll;
            toy.transform.localScale=Vector3.one*r;
            toy.Pose(Push,lean,time,toy.transform.InverseTransformDirection(worldNormal),1-WorldRadius/r,
                toy.transform.InverseTransformDirection(shear));
        }
        public void ApplyFace(){
            if(!Active)return;
            var skin=actor.skin;
            skin.SetBlendShapeWeight(leftKey,left*cheekStrength*100);
            skin.SetBlendShapeWeight(rightKey,right*cheekStrength*100);
            float lid=1-skin.GetBlendShapeWeight(blinkKey)*.01f;
            skin.SetBlendShapeWeight(leftLid,left*99*lid);
            skin.SetBlendShapeWeight(rightLid,Mathf.Max(skin.GetBlendShapeWeight(rightLid),right*99*lid));
        }
    }
}
