using UnityEngine;

namespace PinkCompanion {
    // The light is shared by the split character meshes. Baked room light receives
    // exposure and white-balance adjustments, with no per-object allocations.
    public partial class CompanionStudio : MonoBehaviour {
        public GameObject sunroom, bedroom, level, kitchen, bath, lake;
        public bool Lake=>lake&&lake.activeSelf;
        public static readonly Vector3 LakeSpot=new Vector3(0,.002f,-5.86f);
        public Bounds levelBounds,kitchenBounds,bathBounds;
        public Vector3 levelSpot,kitchenSpot,bathSpot;
        public bool Bedroom => bedroom.activeSelf;
        public bool Level=>level&&level.activeSelf;
        public bool Kitchen=>kitchen&&kitchen.activeSelf;
        public bool Bath=>bath&&bath.activeSelf;
        public int RoomId=>Park?6:Lake?5:Bath?4:Kitchen?3:Level?2:Bedroom?1:0;
        public void SetRoom(bool value)=>EnterRoom(value?1:0);
        public void EnterRoom(int id){
            SwitchPark(id==6);
            bedroom.SetActive(id==1);sunroom.SetActive(id==0);
            if(level)level.SetActive(id==2);
            if(kitchen)kitchen.SetActive(id==3);
            if(bath)bath.SetActive(id==4);
            if(lake)lake.SetActive(id==5);
            lens.farClipPlane=Lake||Park?92:22;
            if(Flying)ResetFlight();
            Physics.SyncTransforms();
            SetFree(false);
            if(!Park&&Application.isPlaying&&!Application.isBatchMode){PlayerPrefs.SetInt("apartment.room",id);PlayerPrefs.Save();}
        }
        public Light key;
        public SkinnedMeshRenderer hairMesh;
        MaterialPropertyBlock hairBlock;
        public void ApplyHair(Renderer target){
            if(!target)return;
            if(hairBlock==null)hairBlock=new MaterialPropertyBlock();
            target.GetPropertyBlock(hairBlock);
            hairBlock.SetColor("_Color",Tones[Hair]);
            hairBlock.SetColor("_ShadowColor",Tones[Hair]);
            target.SetPropertyBlock(hairBlock);
        }
        public Camera lens;
        public bool Observing {get;set;}
        Vector4 viewFrom,viewTo;
        float viewEase=1,viewSideStart,viewSideEnd;
        public void DayView(float turn,float height,float framing,float lift=0,float side=0){
            viewSideStart=offset.x;viewSideEnd=side;
            viewFrom=new Vector4(azimuth,elevation,distance,offset.y);
            viewTo=new Vector4(azimuth+Mathf.DeltaAngle(azimuth,turn),height,framing,lift);
            viewEase=0;PanMode=false;
        }
        public void EaseView(float dt){
            inspect=Mathf.Max(0,inspect-dt);
            if(!Observing||Flying||viewEase>=1)return;
            viewEase=Mathf.Min(1,viewEase+dt/1.08f);
            float k=Mathf.SmoothStep(0,1,viewEase);
            var v=Vector4.Lerp(viewFrom,viewTo,k);
            azimuth=v.x;elevation=v.y;distance=v.z;offset=new Vector2(Mathf.Lerp(viewSideStart,viewSideEnd,k),v.w);
        }
        public bool Free { get; private set; }
        public bool PanMode { get; set; }
        public float Brightness { get; private set; } = 1;
        public float Warmth { get; private set; }
        public float Direction { get; private set; } = -26;
        public float Elevation { get; private set; } = 37;
        public int Hair { get; private set; }
        public static readonly string[] HairNames={"珍珠白","樱花粉","栗茶棕","雾紫"};
        static readonly Color[] Tones={ Color.white,new Color(1,.697f,.792f),new Color(.48f,.315f,.32f),new Color(.75f,.672f,.915f) };
        float azimuth, elevation, distance;
        Vector2 offset;
        static readonly int Sun=Shader.PropertyToID("_PinkLight"),Tint=Shader.PropertyToID("_PinkTint"),Dye=Shader.PropertyToID("_PinkHair");
        public void Load(){
            if(Application.isPlaying){
                EnterRoom(Application.isBatchMode?0:Mathf.Clamp(PlayerPrefs.GetInt("apartment.room",PlayerPrefs.HasKey("bedroom")?PlayerPrefs.GetInt("bedroom"):2),0,5));
                Brightness=PlayerPrefs.GetFloat("light.power",1);
                Warmth=PlayerPrefs.GetFloat("light.warm",0);
                Direction=PlayerPrefs.GetFloat("light.angle",-26);
                Elevation=PlayerPrefs.GetFloat("light.high",37);
                Hair=Mathf.Clamp(PlayerPrefs.GetInt("hair",0),0,Tones.Length-1);
            }
            Shader.SetGlobalFloat("_PinkFree",0);
            Illuminate();
        }
        public void Save(){
            if(!Application.isPlaying)return;
            PlayerPrefs.SetFloat("light.power",Brightness);PlayerPrefs.SetFloat("light.warm",Warmth);
            PlayerPrefs.SetFloat("light.angle",Direction);PlayerPrefs.SetFloat("light.high",Elevation);
            PlayerPrefs.SetInt("hair",Hair);PlayerPrefs.Save();
        }
        void OnApplicationPause(bool paused){if(paused)Save();}
        void OnApplicationQuit(){Save();}
        public void SetLight(int index,float value){
            switch(index){
                case 0:Brightness=Mathf.Clamp(value,.4f,1.6f);break;
                case 1:Warmth=Mathf.Clamp(value,-1,1);break;
                case 2:Direction=Mathf.Clamp(value,-180,180);break;
                case 3:Elevation=Mathf.Clamp(value,0,85);break;
            }
            Illuminate();
        }
        public void SetHair(int value){Hair=value;Illuminate();}
        public void ResetLight(){Brightness=1;Warmth=0;Direction=-26;Elevation=37;Illuminate();}
        void Illuminate(){
            SetSun(Brightness,Warmth,Direction,Elevation);
            Shader.SetGlobalColor(Dye,Tones[Hair]);ApplyHair(hairMesh);
        }
        // Observation drives the lights, never the persistent slider values.
        public void Daylight(float day,float dark){
            float sun=Mathf.Sin(day*Mathf.PI);
            float brightness=Mathf.Lerp(Mathf.Clamp(Brightness,.77f,1.2f)*(.79f+.24f*sun),.51f,dark);
            float warmth=Mathf.Lerp(.56f+.24f*day-.62f*sun+.12f*Warmth,-.86f,dark);
            SetSun(brightness,warmth,Mathf.Lerp(-69,62,day),Mathf.Lerp(14+52*sun,28,dark));
        }
        public void RestoreDaylight()=>Illuminate();
        void SetSun(float brightness,float warmth,float angle,float altitude){
            Vector3 dir=Quaternion.Euler(-altitude,angle,0)*Vector3.forward;
            key.transform.rotation=Quaternion.LookRotation(-dir);
            // The lilToon shaders add ambient and key contributions.
            // Preserve the original exposure range on the baked room independently.
            key.intensity=.68f*(brightness>1?1+.22f*(brightness-1):brightness);
            key.color=Color.Lerp(Color.white,warmth<0?new Color(.80f,.91f,1.085f):new Color(1.09f,.906f,.739f),Mathf.Abs(warmth));
            Shader.SetGlobalVector(Sun,new Vector4(dir.x,dir.y,dir.z,brightness));
            Shader.SetGlobalColor(Tint,key.color);
        }
        public void SetFree(bool value){
            Free=value;Shader.SetGlobalFloat("_PinkFree",Free?1:0);ResetCamera();
            if(!value){
                lens.transform.position=new Vector3(0,1.36f,4.4f);
                lens.transform.LookAt(new Vector3(0,.57f,0));
            }
        }
        public void ResetCamera(){inspect=0;viewEase=1;azimuth=0;elevation=9;distance=3.22f;offset=Vector2.zero;PanMode=false;}
        public void Move(Vector2 delta,bool pan){
            inspect=0;
            if(Flying){Steer(delta,pan);return;}
            viewEase=1;
            if(pan){
                offset.x=Mathf.Clamp(offset.x-delta.x*distance*.6f,-.65f,.65f);
                offset.y=Mathf.Clamp(offset.y-delta.y*distance*.6f,-.58f,.80f);
            }else{
                azimuth=Mathf.Repeat(azimuth-240*delta.x+180,360)-180;
                elevation=Mathf.Clamp(elevation-100*delta.y,-12,55);
            }
        }
        public void Dolly(float ratio){
            inspect=0;
            if(Flying){
                eye=Constrain(eye+Quaternion.Euler(tilt,pan,0)*Vector3.forward*Mathf.Clamp(-2.5f*Mathf.Log(Mathf.Max(.001f,ratio)),-.6f,.6f));
                return;
            }
            viewEase=1;distance=Mathf.Clamp(distance*ratio,.52f,Park?10:Lake?6.5f:4.6f);}
        // Clip the orbit against the inside of the walls and the large props.
        static readonly Bounds[] Props={
            new Bounds(new Vector3(1.12f,.55f,-1.58f),new Vector3(2.1f,1.24f,1.17f)),
            new Bounds(new Vector3(-1.36f,.62f,-1.42f),new Vector3(1.01f,1.48f,1.07f)),
            new Bounds(new Vector3(-1.23f,.49f,-.36f),new Vector3(.82f,1.22f,.84f))
        };
        static float Limit(float p,float d,float low,float high){
            return Mathf.Abs(d)<.0001f?100:(d>0?high-p:low-p)/d;
        }
        public WalkGuide guide;
        public float ArmReach {get;set;}
        float pickAngle;
        public void ResetPick(){pickAngle=Bedroom?-6:0;}
        public void OrbitPick(float deltaXNormalized){
            pickAngle=Mathf.Repeat(pickAngle-235f*deltaXNormalized+180,360)-180;
        }
        static readonly int MapMode=Shader.PropertyToID("_PinkMap");
        static readonly int FreeMode=Shader.PropertyToID("_PinkFree");
        static readonly int Clear=Shader.PropertyToID("_PinkClear");
        void Overhead(Vector3 origin,float aspect){
            lens.orthographic=true;
            lens.orthographicSize=Mathf.Clamp(1.98f/Mathf.Max(.37f,aspect),3.3f,4.45f);
            lens.ResetProjectionMatrix();
            var rotation=Quaternion.Euler(62,180+pickAngle,0);
            // Keep the floor under the actor just below center to leave room for the hat.
            var focus=origin+Quaternion.Euler(0,pickAngle,0)*Vector3.back*.36f;
            lens.transform.SetPositionAndRotation(focus+rotation*Vector3.back*8f,rotation);
            Shader.SetGlobalFloat(FreeMode,1);Shader.SetGlobalFloat(Clear,0);
            lens.backgroundColor=Bedroom?new Color(.53f,.37f,.435f):new Color(.49f,.40f,.345f);
        }
        public void FrameCharacter(Vector3 origin,float aspect,float zoom,float walkAmount,bool custom,bool picking){
            Shader.SetGlobalFloat(MapMode,picking?1:0);
            if(guide)guide.Sync(origin,picking);
            if(picking){Overhead(origin,aspect);return;}
            if(lens.orthographic){lens.orthographic=false;lens.ResetProjectionMatrix();}
            lens.backgroundColor=new Color(.984f,.886f,.769f);
            Shader.SetGlobalFloat(FreeMode,(Free||custom)?1:0);
            if(Free&&Observing&&!Flying&&inspect>0){DetailView();return;}
            if(Free&&Flying){FlightFrame(origin,aspect);return;}
            if(Free){Compose(origin,aspect);return;}
            if(Lake){
                var center=origin+Vector3.up*Mathf.Lerp(Mathf.Lerp(.91f,1.375f,zoom),1.524f,PomFocus);
                LakeView(center,Quaternion.Euler(Mathf.Lerp(9,3,zoom),180,0),Mathf.Lerp(Mathf.Lerp(3.14f,1.45f,zoom),.81f,PomFocus),aspect);
                return;
            }
            if(Level||Kitchen||Bath){
                var focus=origin+Vector3.up*Mathf.Lerp(Mathf.Lerp(.89f+.11f*ArmReach,1.375f,zoom),1.524f,PomFocus);
                var rotation=Quaternion.Euler(Mathf.Lerp(9f,3f,zoom),180,0);
                InsideBedroom(focus,rotation,Mathf.Lerp(Mathf.Lerp(3.04f+.13f*ArmReach,1.42f,zoom),.81f,PomFocus),aspect);return;
            }
            if(Bedroom){BedroomFrame(origin,aspect,zoom);return;}
            if(custom){
                var rotation=Quaternion.Euler(Mathf.Lerp(12,5,zoom),180,0);
                float range=Mathf.Lerp(3.10f,1.77f,zoom);
                var center=origin+Vector3.up*Mathf.Lerp(Mathf.Lerp(.88f+.118f*ArmReach,1.375f+.095f*ArmReach,zoom),1.526f,PomFocus);
                lens.transform.SetPositionAndRotation(center+rotation*Vector3.back*range,rotation);
                Shader.SetGlobalFloat(Clear,range-.58f);
                float scale=Mathf.Lerp(Mathf.Lerp(3.03f+.12f*ArmReach,1.48f+.24f*ArmReach,zoom),.81f,PomFocus)/range,w=scale*aspect,n=lens.nearClipPlane;
                lens.projectionMatrix=Matrix4x4.Frustum(-w*.5f*n,w*.5f*n,-.60f*scale*n,.40f*scale*n,n,lens.farClipPlane);
                return;
            }
            // At the original sunroom positions retain the baked window lighting.
            lens.transform.position=new Vector3(0,1.36f,4.4f);lens.transform.LookAt(new Vector3(0,.57f,0));
            Shader.SetGlobalFloat(Clear,0);
            float h=.72f*Mathf.Lerp(1f,.505f,zoom);
            h=Mathf.Lerp(h,.166f,PomFocus);
            float width=h*Mathf.Min(.7f,aspect);
            float cx=Mathf.Min(.252f-width*.5f,walkAmount*Mathf.Lerp(.056f,.11f,zoom));
            float cy=.72f*zoom*(.194f-.036f*walkAmount)+.018f*ArmReach;
            if(PomFocus>0){
                var point=lens.transform.InverseTransformPoint(origin+Vector3.up*1.505f);
                cx=Mathf.Lerp(cx,point.x/point.z,PomFocus);
                cy=Mathf.Lerp(cy,point.y/point.z-.012f,PomFocus);
            }
            float near=lens.nearClipPlane;
            lens.projectionMatrix=Matrix4x4.Frustum(near*(cx-.5f*width),near*(cx+.5f*width),near*(cy-.5f*h),near*(cy+.5f*h),near,lens.farClipPlane);
        }
        public float PomFocus;
        public float BedroomAngle = -6;
        public void BedroomFrame(Vector3 origin,float aspect,float zoom){
            Vector3 focus=origin+Vector3.up*Mathf.Lerp(Mathf.Lerp(.88f+.118f*ArmReach,1.375f+.095f*ArmReach,zoom),1.526f,PomFocus);
            InsideBedroom(focus,Quaternion.Euler(Mathf.Lerp(10,4,zoom),180+BedroomAngle,0),Mathf.Lerp(Mathf.Lerp(3.025f+.12f*ArmReach,1.38f+.24f*ArmReach,zoom),.81f,PomFocus),aspect);
        }
        public void ShowDiningTable(float seated){
            // Keep the near edge of the table and the place setting intact.
            if(Kitchen&&Observing&&!Flying&&seated>0)
                Shader.SetGlobalFloat(Clear,Mathf.Max(0,Shader.GetGlobalFloat(Clear)-.62f*seated));
        }
        void InsideBedroom(Vector3 center,Quaternion rotation,float height,float aspect){
            Vector3 dir=rotation*Vector3.back;
            // Inverse of the GLB's room basis. Never allow the lens to cross a
            // wall, including in editor previews with no running physics step.
            var x=new Vector3(.475f,0,-.8799858f);
            var z=new Vector3(-.8799858f,0,-.475f);
            float range=Mathf.Min(Free?height*1.12f:Mathf.Min(2.02f,height*1.12f),Limit(center.y,dir.y,.19f,3.20f));
            if(Level||Kitchen||Bath){
                var bounds=Bath?bathBounds:Kitchen?kitchenBounds:levelBounds;
                range=Mathf.Min(range,Limit(center.x,dir.x,bounds.min.x+.11f,bounds.max.x-.11f));
                range=Mathf.Min(range,Limit(center.z,dir.z,bounds.min.z+.11f,bounds.max.z-.11f));
            }else{
            range=Mathf.Min(range,Limit(Vector3.Dot(center,x),Vector3.Dot(dir,x),-1.61f,3.32f));
            range=Mathf.Min(range,Limit(Vector3.Dot(center,z),Vector3.Dot(dir,z),-2.57f,2.18f));
            }
            range=Mathf.Max(.29f,range);
            if(Physics.SphereCast(center,.135f,dir,out var hit,range,1<<8,QueryTriggerInteraction.Ignore))
                range=Mathf.Min(range,Mathf.Max(height*.50f,hit.distance-.03f));
            // For a target near the front wall the camera must be allowed behind
            // its cutaway. Otherwise even maximum FOV crops the face and feet.
            if(!Free)range=Mathf.Max(range,height*.57f);
            Shader.SetGlobalFloat("_PinkClear",Mathf.Max(0,range-.55f));
            lens.transform.SetPositionAndRotation(center+range*dir,rotation);
            float h=Mathf.Min(2.08f,height/range),w=h*aspect,n=lens.nearClipPlane;
            lens.projectionMatrix=Matrix4x4.Frustum(-.5f*w*n,.5f*w*n,-.60f*h*n,.40f*h*n,n,lens.farClipPlane);
        }

        bool sofaScreen;
        internal void WatchSofaScreen(bool on){
            if(sofaScreen==on)return;
            sofaScreen=on;
            ResetCamera();
            if(on){azimuth=-16;elevation=10;distance=3.45f;offset=new Vector2(.135f,-.015f);}
        }
        public void FrameFurniture(Vector3 position,float aspect,int which,float sit,float lie){
            if(sofaScreen&&which==1&&Free)return;
            float height;
            Quaternion turn;
            Vector3 aim;
            if(which==1){
                aim=position+new Vector3(0,.89f-.125f*sit,.44f*sit);
                turn=Quaternion.Euler(Mathf.Lerp(12,16,sit),-15,0);
                height=Mathf.Lerp(2.78f,2.19f,sit);
            }else if(which==2){
                turn=Quaternion.Euler(Mathf.Lerp(19,34,lie),241.64f,0);
                height=Mathf.Lerp(1.89f,2.09f/Mathf.Max(.32f,aspect),lie);
                aim=position+Vector3.up*Mathf.Lerp(.50f,.205f,lie);
            }else{
                turn=Quaternion.Euler(13,61.64f,0);
                height=2.77f;aim=position+Vector3.up*.90f;
            }
            if(RestCamera&&Free){
                // Keep the normal framing as the zero point for each pose.
                // Retain the offset throughout sitting or lying down.
                turn=Quaternion.Euler(Mathf.Clamp(turn.eulerAngles.x+elevation-9,-12,78),turn.eulerAngles.y+azimuth,0);
                aim+=Vector3.up*offset.y+turn*Vector3.right*offset.x;
                height*=distance/3.22f;
            }
            InsideBedroom(aim,turn,height,aspect);
        }
        // Allow the camera to skim the lake, but keep it above the pier and boat.
        static float LakeCameraFloor(Vector3 p){
            float pier=Mathf.Max(Mathf.Abs(p.x)-1.42f,-7.68f-p.z);
            float deck=Mathf.Max(Mathf.Abs(p.x)-3.57f,-2.7f-p.z);
            float boat=Mathf.Max(Mathf.Abs(p.x-1.95f)-.78f,Mathf.Abs(p.z+6.96f)-2.93f);
            float free=Mathf.Min(pier,Mathf.Min(deck,boat));
            return Mathf.Lerp(.18f,-1.32f,Mathf.SmoothStep(0,1,free/.55f));
        }
        void LakeView(Vector3 target,Quaternion rotation,float height,float aspect){
            Vector3 ray=rotation*Vector3.back;
            float range=Mathf.Max(.44f,height*1.15f);
            var eye=target+ray*range;
            float floor=Park?.18f:LakeCameraFloor(eye);
            if(eye.y<floor){
                eye.y=floor;
                range=Vector3.Distance(eye,target);
                rotation=Quaternion.LookRotation(target-eye);
            }
            lens.transform.SetPositionAndRotation(eye,rotation);
            Shader.SetGlobalFloat(Clear,Mathf.Max(0,range-.75f));
            float n=lens.nearClipPlane,h=height*n/range,w=h*aspect;
            lens.projectionMatrix=Matrix4x4.Frustum(-.5f*w,.5f*w,-.60f*h,.40f*h,n,lens.farClipPlane);
        }
        public void Compose(Vector3 origin,float aspect){
            Quaternion rotation=Quaternion.Euler(elevation,azimuth+180,0);
            Vector3 ray=rotation*Vector3.back;
            Vector3 target=origin+Vector3.up*(.87f+offset.y)+rotation*Vector3.right*offset.x;
            if(Park){ParkView(target,rotation,.96f*distance,aspect);return;}
            if(Lake){LakeView(target,rotation,.96f*distance,aspect);return;}
            if(Bedroom||Level||Kitchen||Bath){InsideBedroom(target,rotation,.96f*distance,aspect);return;}
            float available=Mathf.Min(Limit(target.x,ray.x,-2.69f,2.69f),Limit(target.y,ray.y,.22f,3.12f));
            available=Mathf.Min(available,Limit(target.z,ray.z,-1.93f,4.82f));
            float wall=available;
            foreach(var prop in Props)
                if(prop.IntersectRay(new Ray(target,ray),out float hit) && hit>.09f)available=Mathf.Min(available,hit-.08f);
            float actual=Mathf.Clamp(Mathf.Min(wall,Mathf.Max(distance*.49f,available)),.32f,distance);
            Shader.SetGlobalFloat("_PinkClear",Mathf.Max(0,actual-.58f));
            lens.transform.SetPositionAndRotation(target+ray*actual,rotation);
            float h=Mathf.Min(2.14f,.96f*distance/actual), w=h*aspect;
            float near=lens.nearClipPlane;
            lens.projectionMatrix=Matrix4x4.Frustum(-w*.5f*near,w*.5f*near,-.60f*h*near,.40f*h*near,near,lens.farClipPlane);
        }
    }
}