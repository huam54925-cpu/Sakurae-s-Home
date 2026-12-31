using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace PinkCompanion {
    public partial class CharacterCompanionController {
        internal Action<float> TravelFrame;
        float beforeTripYaw,beforeTripTarget;
        internal void TripPose(bool enter){
            if(enter){
                beforeTripYaw=yaw;beforeTripTarget=targetYaw;
                HealthBlush=Hot=0;Sick=Sneeze=PeriodRest=WearingShawl=Comforted=false;
                yaw=targetYaw=0;
            }else{yaw=beforeTripYaw;targetYaw=beforeTripTarget;}
            EndDayTask();
            Tick(0);
        }
    }

    public partial class CompanionStudio {
        internal void TravelLight(int route,Color sampled){
            float warm=route switch{0=>.34f,1=>-.1f,2=>.28f,3=>.84f,4=>-.56f,_=>Mathf.Clamp((sampled.r-sampled.b)*2,-1,1)};
            float power=route switch{1=>1.05f,2=>1.06f,3=>.91f,4=>.68f,5=>Mathf.Lerp(.70f,1.05f,sampled.grayscale),_=>.96f};
            SetSun(power,warm,32,route==4?26:route==3?34:49);
            if(route==5){
                key.color=Color.Lerp(key.color,sampled,.14f);
                Shader.SetGlobalColor(Tint,key.color);
            }
        }
    }
    public partial class CompanionUI {
        // Only a borrowed rig and contact shadows change layer. Room roots,
        // navigation, the six-place index and the active home scene stay intact.
        const int TripLayer=27;
        readonly Dictionary<GameObject,int> borrowedLayers=new Dictionary<GameObject,int>();
        int homeMask;
        float homeFov;
        GameObject stageRoot;
        Transform photoArc,photoDrift,castShadow;
        Material printPaper,driftInk;
        Mesh arcMesh,motesMesh;
        Texture2D routePhoto;
        bool importedPhoto;
        public int TripRoute{get;private set;}=-1;
        public int TripShot{get;private set;}
        public float TripAngle{get;private set;}
        public bool InTripStage=>stageRoot!=null;
        static Mesh TripSurface(bool effects){
            const int count=40;
            var positions=new Vector3[count*4];var uv=new Vector2[positions.Length];
            var seeds=new List<Vector4>();var indices=new int[count*6];
            var rng=new System.Random(229);
            float Seed()=>(float)rng.NextDouble();
            for(int i=0;i<count;i++){
                var seed=new Vector4(Seed(),Seed(),Seed(),Seed());
                for(int j=0;j<4;j++){
                    int v=4*i+j;
                    float x=effects?(j&1):(i+(j&1))/(float)count;
                    float y=j/2;
                    uv[v]=new Vector2(x,y);
                    if(effects)seeds.Add(seed);
                    else positions[v]=new Vector3(x-.5f,y-.5f,-.14f*(x-.5f)*(x-.5f));
                }
                int q=i*6,p=i*4;
                indices[q]=indices[q+3]=p;indices[q+1]=p+2;indices[q+2]=indices[q+4]=p+3;indices[q+5]=p+1;
            }
            var m=new Mesh{name=effects?"Travel foreground":"Curved photograph",vertices=positions,uv=uv,triangles=indices};
            if(effects)m.SetUVs(1,seeds);
            m.bounds=new Bounds(Vector3.zero,Vector3.one*2);
            return m;
        }
        void Borrow(GameObject node){
            if(!borrowedLayers.ContainsKey(node))borrowedLayers[node]=node.layer;
            node.layer=TripLayer;
        }
        static Color PhotoTone(Texture2D tex){
            Color sum=Color.black;
            for(int i=0;i<8;i++)for(int j=0;j<8;j++)sum+=tex.GetPixelBilinear((i+.5f)/8,(j+.5f)/10);
            sum/=64;sum.a=1;return sum;
        }
        void StagePhoto(int route,Texture2D image,bool imported){
            if(!image){TripMessage("这张照片没有打开，请重新选择。");return;}
            TripRoute=route;TripShot=0;TripAngle=0;
            routePhoto=image;importedPhoto=imported;
            var lens=Studio.lens;
            homeMask=lens.cullingMask;homeFov=lens.fieldOfView;
            stageRoot=new GameObject("Travel only");
            SceneManager.MoveGameObjectToScene(stageRoot,SceneManager.CreateScene("Travel_"+stageRoot.GetEntityId()));
            foreach(var renderer in controller.GetComponentsInChildren<Renderer>(true))Borrow(renderer.gameObject);
            Borrow(controller.contact.gameObject);Borrow(controller.leftFoot.gameObject);Borrow(controller.rightFoot.gameObject);
            lens.cullingMask=1<<TripLayer;
            var backdrop=Resources.Load<Shader>("TravelBackdrop");var drift=Resources.Load<Shader>("TravelDrift");
            printPaper=new Material(backdrop){mainTexture=image};
            driftInk=new Material(drift);
            int weather=imported?SeasonIndex switch{0=>0,1=>1,2=>3,_=>4}:route;
            driftInk.SetFloat("_Kind",weather);
            driftInk.SetColor("_Petal",C(weather switch{0=>"FFB7C8EB",1=>"FFFAD6A8",2=>"FFF8BFD5",3=>"DA6836DD",4=>"E3EDFFDF",_=>"FFF4C78A"}));
            arcMesh=TripSurface(false);motesMesh=TripSurface(true);
            photoArc=ShoreDecoration("Travel cyclorama",stageRoot.transform,arcMesh,printPaper).transform;
            photoDrift=ShoreDecoration("Travel weather",stageRoot.transform,motesMesh,driftInk).transform;
            photoArc.gameObject.layer=photoDrift.gameObject.layer=TripLayer;
            castShadow=Instantiate(controller.contact,stageRoot.transform,false);
            castShadow.name="Travel shadow";castShadow.gameObject.layer=TripLayer;
            castShadow.rotation=Quaternion.Euler(90,30,0);
            castShadow.localScale=new Vector3(.63f,route==4?1.23f:.93f,1);
            castShadow.position=controller.transform.position+new Vector3(-.113f,.003f,-.164f);
            castShadow.gameObject.SetActive(true);
            controller.TravelFrame=ComposeTrip;
            controller.TripPose(true);
            Studio.TravelLight(route,imported?PhotoTone(image):Color.white);
            music.SetTravelMusic(route);
            ComposeTrip(lens.aspect);
        }
        void ComposeTrip(float aspect){
            if(!stageRoot||!routePhoto)return;
            var cam=Studio.lens;
            float h=TripShot==0?2.67f:TripShot==1?1.115f:.638f;
            float distance=TripShot==0?3.65f:TripShot==1?2.4f:1.66f;
            float center=TripShot==0?.838f:TripShot==1?1.315f:1.495f;
            h*=Mathf.Max(1,.44f/Mathf.Max(.1f,aspect));
            var look=controller.transform.position+Vector3.up*center;
            var rotation=Quaternion.Euler(TripShot==0?8:TripShot==1?4:1,180+TripAngle,0);
            var eye=look+rotation*Vector3.back*distance;
            cam.transform.SetPositionAndRotation(eye,rotation);
            cam.fieldOfView=2*Mathf.Atan(.5f*h/distance)*Mathf.Rad2Deg;
            cam.ResetProjectionMatrix();
            float zoom=TripShot==0?1:TripShot==1?1.15f:1.32f;
            float paperHeight=h*8.5f/distance*1.026f;
            photoArc.SetPositionAndRotation(eye+rotation*Vector3.forward*8.5f,rotation);
            photoArc.localScale=new Vector3(paperHeight*aspect,paperHeight,paperHeight);
            float ratio=(float)routePhoto.width/routePhoto.height;
            float u=Mathf.Min(1,aspect/ratio)/zoom,v=Mathf.Min(1,ratio/aspect)/zoom;
            // Keep the path under her feet on the wider shrine and field photos.
            float anchor=TripRoute==0?.38f:TripRoute==2?.52f:.5f;
            var scale=new Vector2(u,v);
            var offset=new Vector2(Mathf.Clamp((1-u)*anchor+.009f*TripAngle/12f,0,1-u),(1-v)*.53f);
            if(printPaper.mainTextureScale!=scale)printPaper.mainTextureScale=scale;
            if(printPaper.mainTextureOffset!=offset)printPaper.mainTextureOffset=offset;
            float depth=distance*.72f;
            photoDrift.SetPositionAndRotation(eye+rotation*Vector3.forward*depth,rotation);
            photoDrift.localScale=new Vector3(h*.72f*aspect,h*.72f,1);
        }
        public void RotateTrip(float amount){
            if(!stageRoot||TripAlbumOpen)return;
            TripAngle=Mathf.Clamp(TripAngle-42*amount,-12,12);
            ComposeTrip(Studio.lens.aspect);
        }
        void LeaveStage(){
            if(!stageRoot)return;
            var scene=stageRoot.scene;
            stageRoot.SetActive(false);
            controller.TravelFrame=null;
            foreach(var pair in borrowedLayers)if(pair.Key)pair.Key.layer=pair.Value;
            borrowedLayers.Clear();
            Studio.lens.cullingMask=homeMask;Studio.lens.fieldOfView=homeFov;
            ApplyCarePose();controller.TripPose(false);
            Studio.RestoreDaylight();
            if(printPaper)printPaper.mainTexture=null;
            if(routePhoto){if(importedPhoto)Destroy(routePhoto);else Resources.UnloadAsset(routePhoto);}
            routePhoto=null;TripRoute=-1;
            if(music)music.SetTravelMusic(-1);
            Destroy(printPaper);Destroy(driftInk);Destroy(arcMesh);Destroy(motesMesh);
            if(scene.isLoaded)SceneManager.UnloadSceneAsync(scene);
            stageRoot=null;
        }
    }
}
