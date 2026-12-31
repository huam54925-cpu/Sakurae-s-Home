using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace PinkCompanion {
    public partial class CompanionUI {
        RectTransform tripAlbum;
        RawImage albumPrint;
        Text albumCaption,albumEmpty,albumIndex;
        Button albumBack,albumForward;
        Text wallpaperLabel;
        const string TripWallpaperKey="trip.phone.picture";
        string chosenPrint;
        Texture2D lockPrint;
        public bool HasTripWallpaper=>lockPrint;
        // Only the in-game phone changes. Keep one small portrait in memory.
        Texture2D LockPrint(Texture2D photo){
            const int w=548,h=1096;
            var previous=RenderTexture.active;
            var target=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
            Texture2D small=null;
            try{
                // The album stores prints up to 1080 x 1920 before adding the
                // frame. Crop the printed margin from the wallpaper only.
                float marginX=0,marginY=0,top=0;
                if(photo.width>1084||photo.height>1920){
                    float inner=photo.width/1.072f;
                    marginX=(.036f*inner+2)/photo.width;
                    marginY=(.16f*inner+2)/photo.height;
                    top=(.036f*inner+2)/photo.height;
                }
                var area=new Vector2(1-2*marginX,1-marginY-top);
                float ratio=photo.width*area.x/(photo.height*area.y);
                var scale=new Vector2(area.x*Mathf.Min(1,.5f/ratio),area.y*Mathf.Min(1,ratio/.5f));
                Graphics.Blit(photo,target,scale,new Vector2(marginX,marginY)+(area-scale)*.5f);
                RenderTexture.active=target;
                small=new Texture2D(w,h,TextureFormat.RGB24,false){name="Trip lock screen",wrapMode=TextureWrapMode.Clamp};
                small.ReadPixels(new Rect(0,0,w,h),0,0,false);small.Apply(false,true);
                return small;
            }catch{
                if(small)Destroy(small);
                throw;
            }finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);}
        }
        Texture2D PhonePrint(){
            if(lockPrint)return lockPrint;
            if(!saveHouse||!PlayerPrefs.HasKey(TripWallpaperKey))return phoneWallpaper;
            Texture2D loaded=null;
            try{
                string file=Path.GetFileName(PlayerPrefs.GetString(TripWallpaperKey));
                var path=Path.Combine(AlbumFolder,file);
                if(file.EndsWith(".jpg",StringComparison.Ordinal)&&File.Exists(path)){
                    loaded=new Texture2D(2,2,TextureFormat.RGB24,false);
                    if(loaded.LoadImage(File.ReadAllBytes(path),true))return lockPrint=LockPrint(loaded);
                }
                PlayerPrefs.DeleteKey(TripWallpaperKey);
            }catch(Exception e){Debug.LogWarning("Trip lock screen: "+e.Message);}
            finally{if(loaded)Destroy(loaded);}
            return phoneWallpaper;
        }
        void UseAlbumPrint(){
            if(!albumPhoto||!albumPrint.texture)return;
            var file=Path.GetFileName(albumFiles[albumCursor]);
            bool reset=chosenPrint==file;
            Texture2D next=null;
            try{if(!reset)next=LockPrint(albumPhoto);}
            catch(Exception){albumCaption.text="没能换上这张壁纸，请再试一次。";return;}
            SetPhonePrint(next,reset?"":file);
            wallpaperLabel.text=reset?"设为小粉壁纸":"恢复默认壁纸";
            albumCaption.text=reset?"小粉的手机换回了原来的壁纸。":PhoneOpen?"已换好壁纸，返回手机看看吧！":"已设为小粉的手机壁纸。去客厅看看吧！";
        }
        void SetPhonePrint(Texture2D next,string file){
            if(lockPrint)Destroy(lockPrint);
            lockPrint=next;
            chosenPrint=file;
            if(saveHouse){
                if(!next)PlayerPrefs.DeleteKey(TripWallpaperKey);
                else PlayerPrefs.SetString(TripWallpaperKey,file);
                PlayerPrefs.Save();
            }
            SyncPhonePrint();
        }
        Texture2D albumPhoto;
        string[] albumFiles;
        int albumCursor;
        public bool TripAlbumOpen=>tripAlbum&&tripAlbum.gameObject.activeSelf;
        static string AlbumFolder=>Application.isBatchMode
            ? Path.GetFullPath(Path.Combine(Application.dataPath,"..","Audit","TripAlbum"))
            : Path.Combine(Application.persistentDataPath,"TripAlbum");

        // Use the same URP single-camera request as the seasonal previews. Never
        // read the phone framebuffer: the overlay, prompts and controls stay out.
        static void RenderTripCamera(Camera cam,RenderTexture to){
            var previous=cam.targetTexture;
            var crop=cam.rect;
            try{
                cam.targetTexture=to;
                cam.rect=new Rect(0,0,1,1);
                RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=to});
            }finally{
                cam.targetTexture=previous;
                cam.rect=crop;
            }
        }
        byte[] CaptureTrip(string title,DateTime now,bool postcard){
            var lens=Studio.lens;
            float ratio=lens.aspect;
            int h=Mathf.Min(1920,Mathf.RoundToInt(1080/ratio));
            int w=Mathf.Max(1,Mathf.RoundToInt(h*ratio));
            var prior=RenderTexture.active;
            var photo=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
            RenderTexture card=null;
            Texture2D copy=null;
            try{
                RenderTripCamera(lens,photo);
                if(postcard){
                    int border=Mathf.RoundToInt(.036f*w);
                    int footer=Mathf.RoundToInt(.16f*w);
                    card=RenderTexture.GetTemporary(w+2*border,h+border+footer,24,RenderTextureFormat.ARGB32);
                    PrintPostcard(card,photo,title,now,footer);
                }
                var image=postcard?card:photo;
                RenderTexture.active=image;
                copy=new Texture2D(image.width,image.height,TextureFormat.RGB24,false);
                copy.ReadPixels(new Rect(0,0,image.width,image.height),0,0,false);
                return copy.EncodeToJPG(94);
            }finally{
                RenderTexture.active=prior;
                if(copy)Destroy(copy);
                if(card)RenderTexture.ReleaseTemporary(card);
                RenderTexture.ReleaseTemporary(photo);
            }
        }

        // Render only an isolated sheet of paper, using the game's Chinese font.
        // The whole original photo fits inside the new paper dimensions.
        void PrintPostcard(RenderTexture target,RenderTexture photo,string title,DateTime date,int footer){
            const int paperLayer=28;
            var press=new GameObject("Postcard press",typeof(Camera));
            try{
                var objective=press.GetComponent<Camera>();
                objective.enabled=false;
                objective.clearFlags=CameraClearFlags.SolidColor;
                objective.backgroundColor=C("FFF9EB");
                objective.cullingMask=1<<paperLayer;
                objective.orthographic=true;
                objective.orthographicSize=target.height*.5f;
                objective.aspect=(float)target.width/target.height;
                objective.nearClipPlane=.1f;objective.farClipPlane=8;
                objective.allowHDR=false;objective.allowMSAA=false;
                var paper=RectOf(press.transform,"Print",0,0,target.width,target.height);
                var sheet=paper.gameObject.AddComponent<Canvas>();
                sheet.renderMode=RenderMode.WorldSpace;
                sheet.worldCamera=objective;
                paper.localPosition=Vector3.forward*4;
                paper.sizeDelta=new Vector2(target.width,target.height);
                float y=-target.height*.5f+footer*.5f;
                var scene=RectOf(paper,"Exposure",0,y+footer*.5f+photo.height*.5f,photo.width,photo.height);
                scene.gameObject.AddComponent<RawImage>().texture=photo;
                var strip=RectOf(paper,"Postmark",0,y,1000,160);
                strip.localScale=Vector3.one*(photo.width/1000f);
                Shape(RectOf(strip,"Seal",-455,0,80,80),"E7ABB5",40);
                Shape(RectOf(strip,"Inlay",-455,0,74,74),"FFF9EB",37);
                Shape(RectOf(strip,"Flower",-455,0,44,44),"C56078",0,"flower").transform.localScale=Vector3.one*1.25f;
                var place=Label(strip,title,-97,19,580,66,44,"7A394B");
                place.supportRichText=false;
                place.resizeTextForBestFit=true;place.resizeTextMinSize=22;place.resizeTextMaxSize=44;
                Label(strip,"小粉的旅行手账",-96,-32,580,39,24,"AF706A");
                Label(strip,date.ToString("yyyy.MM.dd",CultureInfo.InvariantCulture),317,10,355,62,36,"985E59",TextAnchor.MiddleRight);
                for(int i=0;i<11;i++)
                    Shape(RectOf(strip,"Dash",305+i*18,-25,10,2),"D6988B",1);
                foreach(var piece in paper.GetComponentsInChildren<Transform>())piece.gameObject.layer=paperLayer;
                Canvas.ForceUpdateCanvases();
                RenderTripCamera(objective,target);
            }finally{
                press.SetActive(false);
                Destroy(press);
            }
        }

        public void SnapTrip(string title,bool postcard){
            if(TripAlbumOpen||!InTripStage)return;
            string pending=null;
            try{
                var now=DateTime.Now;
                if(string.IsNullOrWhiteSpace(title))title="我的旅途";
                foreach(char c in Path.GetInvalidFileNameChars())title=title.Replace(c,'_');
                var bytes=CaptureTrip(title,now,postcard);
                if(bytes==null||bytes.Length==0)throw new IOException("Photo encoder returned no data");
                string folder=AlbumFolder;
                Directory.CreateDirectory(folder);
                var file=Path.Combine(folder,now.ToString("yyyyMMdd-HHmmss-fffffff",CultureInfo.InvariantCulture)+"_"+title+".jpg");
                pending=file+".part";
                File.WriteAllBytes(pending,bytes);
                File.Move(pending,file);
                pending=null;
            }catch(Exception ex){
                Debug.LogWarning("Travel photo: "+ex.Message);
                TripMessage("照片没能保存。请检查可用空间，再试一次。");
                return;
            }finally{
                if(pending!=null)try{File.Delete(pending);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
            RecordTripPhoto(postcard);RememberVisit(TripRoute,DiaryBody(0));
            TripMessage(postcard?"明信片收进旅行相册啦。":"照片收进旅行相册啦。");
            OpenTripAlbum();
        }
        public void OpenTripAlbum(){
            if(TripAlbumOpen)return;
            bool failed=false;
            try{
                var folder=AlbumFolder;
                albumFiles=Directory.Exists(folder)?Directory.GetFiles(folder,"*.jpg"):Array.Empty<string>();
                Array.Sort(albumFiles,StringComparer.Ordinal);
                Array.Reverse(albumFiles);
            }catch(Exception ex){
                Debug.LogWarning("Travel album: "+ex.Message);
                albumFiles=Array.Empty<string>();
                failed=true;
            }
            tripAlbum=RectOf(safe,"Travel album",0,0,0,0);
            tripAlbum.anchorMin=Vector2.zero;tripAlbum.anchorMax=Vector2.one;
            tripAlbum.SetAsLastSibling();
            Shape(tripAlbum,"FFF4ED",0).raycastTarget=true;
            var header=RectOf(tripAlbum,"Album header",0,-71,660,108,.5f,1);
            Shape(RectOf(header,"Blossom",-289,0,43,43),"DC7992",0,"flower");
            Label(header,"旅行相册",-158,0,176,60,33,"8B3657");
            if(saveHouse)chosenPrint=PlayerPrefs.GetString(TripWallpaperKey,"");
            wallpaperLabel=Pill(header,"设为小粉壁纸",42,0,213,60,UseAlbumPrint,"F6DCE1","923C5D",23);
            Pill(header,"返回",239,0,149,63,CloseTripAlbum,"AD426C","FFFFFF",25);
            var area=RectOf(tripAlbum,"Print area",0,39,620,-326);
            area.anchorMin=new Vector2(.5f,0);area.anchorMax=new Vector2(.5f,1);
            // Cover both the photo and its margins, even if the file is unreadable.
            Shape(area,"FFF4ED").raycastTarget=true;
            SwipePages(area,delta=>{
                int index=albumCursor+delta;
                if(albumFiles!=null&&index>=0&&index<albumFiles.Length)ShowTripPhoto(index);
            });
            var mount=RectOf(area,"Mount",0,0,620,880);
            var fitter=mount.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            RectTransform Stretch(string name,float y,float pad){
                var part=RectOf(mount,name,0,y,pad,pad);
                part.anchorMin=Vector2.zero;part.anchorMax=Vector2.one;
                return part;
            }
            Shape(Stretch("Shadow",-6,22),"92646226",12);
            Shape(Stretch("Matte",0,20),"FFFCF5",12);
            albumPrint=Stretch("Photo",0,0).gameObject.AddComponent<RawImage>();
            albumPrint.raycastTarget=false;
            albumEmpty=Label(area,"",0,0,560,160,26,"935669",TextAnchor.MiddleCenter);
            var bottom=RectOf(tripAlbum,"Album controls",0,99,660,180,.5f,0);
            albumCaption=Label(bottom,"",0,56,635,54,25,"884155",TextAnchor.MiddleCenter);
            albumCaption.supportRichText=false;
            albumCaption.resizeTextForBestFit=true;albumCaption.resizeTextMinSize=18;albumCaption.resizeTextMaxSize=25;
            albumBack=Pill(bottom,"上一张",-210,-21,196,66,()=>ShowTripPhoto(albumCursor-1),"F6DCE1","923C5D",25).transform.parent.GetComponent<Button>();
            albumIndex=Label(bottom,"",0,-21,193,58,24,"9D655C",TextAnchor.MiddleCenter);
            albumForward=Pill(bottom,"下一张",210,-21,196,66,()=>ShowTripPhoto(albumCursor+1),"F6DCE1","923C5D",25).transform.parent.GetComponent<Button>();
            ShowTripPhoto(0);
            if(failed)albumEmpty.text="这次没能打开相册，稍后再试吧。";
        }
        void ShowTripPhoto(int index){
            int count=albumFiles.Length;
            albumCursor=Mathf.Clamp(index,0,Mathf.Max(0,count-1));
            albumBack.interactable=albumCursor>0;
            albumForward.interactable=albumCursor+1<count;
            albumIndex.text=count==0?"":$"{albumCursor+1}  /  {count}";
            albumCaption.text="";
            wallpaperLabel.transform.parent.gameObject.SetActive(false);
            if(albumPhoto)Destroy(albumPhoto);
            albumPrint.texture=null;
            var mount=albumPrint.transform.parent;
            mount.gameObject.SetActive(false);
            albumEmpty.text="还没有照片。\n去喜欢的地方，拍下第一张吧。";
            if(count==0)return;
            var path=albumFiles[albumCursor];
            try{
                albumPhoto=new Texture2D(2,2,TextureFormat.RGB24,false);
                if(!albumPhoto.LoadImage(File.ReadAllBytes(path),true))throw new IOException("Invalid photo");
                albumPhoto.wrapMode=TextureWrapMode.Clamp;
                albumPrint.texture=albumPhoto;
                wallpaperLabel.text=chosenPrint==Path.GetFileName(path)?"恢复默认壁纸":"设为小粉壁纸";
                wallpaperLabel.transform.parent.gameObject.SetActive(true);
                mount.GetComponent<AspectRatioFitter>().aspectRatio=(float)albumPhoto.width/albumPhoto.height;
                mount.gameObject.SetActive(true);
                var stem=Path.GetFileNameWithoutExtension(path);
                int split=stem.IndexOf('_');
                string title=split<0?"旅行留影":stem.Substring(split+1);
                albumCaption.text=title+"    ·    "+File.GetLastWriteTime(path).ToString("yyyy.MM.dd  HH:mm",CultureInfo.InvariantCulture);
                albumEmpty.text="";
            }catch(Exception ex){
                Debug.LogWarning("Travel photo read: "+ex.Message);
                mount.gameObject.SetActive(false);
                albumEmpty.text="这张照片没能打开。";
            }
        }
        public void CloseTripAlbum(){
            if(tripAlbum){tripAlbum.gameObject.SetActive(false);tripAlbum.name="Closing album";Destroy(tripAlbum.gameObject);}
            if(albumPhoto)Destroy(albumPhoto);
            tripAlbum=null;albumPhoto=null;albumFiles=null;
            albumPrint=null;albumCaption=albumIndex=albumEmpty=wallpaperLabel=null;albumBack=albumForward=null;
        }
    }
}
