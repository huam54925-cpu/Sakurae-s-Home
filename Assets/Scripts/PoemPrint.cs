using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    public partial class CompanionUI {
        // Keep a complete app-local PNG even if the system gallery is unavailable.
        public string PrintPoem(string title,string body,string stamp,int route){
            if(string.IsNullOrWhiteSpace(body))return "先选一句喜欢的话吧。";
            if(!ReadingFont||SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)
                return "暂时无法绘制诗笺。";
            var now=DateTime.Now;
            string file,pending=null;
            try{
                var bytes=DrawPoem(string.IsNullOrWhiteSpace(title)?"言叶":title.Trim(),
                    body.Replace("\r\n","\n").Replace('\r','\n').Trim(),
                    string.IsNullOrWhiteSpace(stamp)?now.ToString("yyyy.MM.dd",CultureInfo.InvariantCulture):stamp.Trim(),route);
                if(bytes==null||bytes.Length<8)throw new IOException("No image data");
                var directory=Application.isBatchMode
                    ?Path.GetFullPath(Path.Combine(Application.dataPath,"..","Audit","Poems"))
                    :Path.Combine(Application.persistentDataPath,"Poems");
                Directory.CreateDirectory(directory);
                file=Path.Combine(directory,"Xiaofen-"+now.ToString("yyyyMMdd-HHmmss-fffffff",CultureInfo.InvariantCulture)+".png");
                pending=file+".part";
                File.WriteAllBytes(pending,bytes);
                File.Move(pending,file);
                pending=null;
            }catch(Exception ex){
                Debug.LogWarning("Poem print: "+ex.Message);
                return "没能保存诗笺。请检查可用空间，再试一次。";
            }finally{
                if(pending!=null)try{File.Delete(pending);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            try{
                using var media=new AndroidJavaClass("com.pinkcompanion.words.PoemGallery");
                int result=media.CallStatic<int>("publish",UnityEngine.Android.AndroidApplication.currentActivity,file);
                if(result==1)return "诗笺已保存到系统相册「小粉的家」。";
                if(result<0)return "相册写入失败，已保留在应用内 Poems。";
            }catch(Exception e){
                Debug.LogWarning("Poem gallery: "+e.GetType().Name);
            }
#endif
            return Application.isBatchMode?"诗笺已保存到 Audit/Poems。":"诗笺已保存到应用内 Poems 文件夹。";
        }

        // Give each authored line its own paragraph. For longer prose choose
        // the breaks together so that a short clause needn't stand alone.
        static List<string> PoemLines(string body){
            var lines=new List<string>();
            int width=Math.Max(13,Math.Min(20,(body.Length+5)/6));
            bool authored=body.IndexOf('\n')>=0;
            foreach(string paragraph in body.Split('\n')){
                var starts=StringInfo.ParseCombiningCharacters(paragraph);
                int n=starts.Length;
                if(n<=width||(n<=16&&authored)){
                    lines.Add(paragraph);
                    continue;
                }
                var next=new int[n];
                var score=new int[n+1];
                for(int i=n-1;i>=0;i--){
                    score[i]=int.MaxValue;
                    for(int j=i+1;j<=n&&j<=i+width;j++){
                        int delta=j-i-(width-3);
                        int cost=score[j]+delta*delta;
                        if(j<n){
                            char end=paragraph[starts[j-1]],begin=paragraph[starts[j]];
                            if("，。！？、：；…)]）】》」』”’!?.,:;".IndexOf(begin)>=0||
                               "([（【《「『“‘".IndexOf(end)>=0)cost+=1000;
                            else if("，、：；,; ".IndexOf(end)>=0)cost+=6;
                            else if("。！？…」』”!?".IndexOf(end)<0)cost+=56;
                        }
                        if(cost<score[i]){score[i]=cost;next[i]=j;}
                    }
                }
                for(int i=0;i<n;i=next[i]){
                    int stop=next[i]==n?paragraph.Length:starts[next[i]];
                    lines.Add(paragraph.Substring(starts[i],stop-starts[i]).Trim());
                }
            }
            return lines;
        }

        byte[] DrawPoem(string title,string body,string stamp,int route){
            const int width=1080,height=1600,layer=28;
            const string paper="FFFAF4",rose="B3576D",rule="E7B7AF";
            var prior=RenderTexture.active;
            var target=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
            var press=new GameObject("Poem press",typeof(Camera));
            Texture2D png=null;
            try{
                var cam=press.GetComponent<Camera>();
                cam.enabled=false;cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=C("F9E1E2");cam.cullingMask=1<<layer;
                cam.orthographic=true;cam.orthographicSize=height/2f;cam.aspect=(float)width/height;
                cam.nearClipPlane=.1f;cam.farClipPlane=8;cam.allowHDR=false;cam.allowMSAA=false;
                var card=RectOf(cam.transform,"Poem",0,0,width,height);
                var sheet=card.gameObject.AddComponent<Canvas>();
                sheet.renderMode=RenderMode.WorldSpace;sheet.worldCamera=cam;
                card.localPosition=Vector3.forward*4;card.sizeDelta=new Vector2(width,height);
                void Box(float x,float y,float w,float h,string color,float radius=0){
                    Shape(RectOf(card,"Paper",x,y,w,h),color,radius);
                }
                void Bloom(float x,float y,float scale,string color){
                    var flower=RectOf(card,"Blossom",x,y,40,40);
                    Shape(flower,color,0,"flower");flower.localScale=Vector3.one*scale;
                }
                void Write(string value,float x,float y,float w,float h,int size,string color,
                           TextAnchor alignment=TextAnchor.MiddleCenter,float spacing=1){
                    var line=Label(card,"",x,y,w,h,size,color,alignment);
                    line.font=ReadingFont;line.supportRichText=false;
                    line.lineSpacing=spacing;line.text=value;
                    line.verticalOverflow=VerticalWrapMode.Truncate;
                    line.resizeTextForBestFit=true;
                    line.resizeTextMinSize=Mathf.Min(22,size);line.resizeTextMaxSize=size;
                }
                Box(0,-6,1004,1512,"ECCBCE",22);
                Box(0,0,1004,1512,paper,22);
                Box(0,0,962,1470,rule,12);
                Box(0,0,958,1466,paper,11);
                Bloom(-390,649,1.46f,"D77D93");
                Bloom(-352,673,.59f,"EFB5BF");
                Write("小粉 · 言叶",-213,648,239,66,37,"92495E",TextAnchor.MiddleLeft);
                Write(stamp,156,648,507,87,29,"915F62",TextAnchor.MiddleRight);
                Box(0,579,822,2,rule);
                Write(title,0,473,838,154,67,"733549");
                Box(-111,374,141,2,rule);Box(111,374,141,2,rule);
                Bloom(0,374,.75f,"DD92A0");
                // Fit the stanza as a whole. Unity's best-fit on unbroken
                // Chinese prose otherwise shrinks an entire page to one line.
                var rows=PoemLines(body);
                int longest=1;
                foreach(var row in rows)longest=Mathf.Max(longest,new StringInfo(row).LengthInTextElements);
                float advance=Mathf.Min(146f,688f/rows.Count);
                int size=Mathf.Min(59,796/longest,Mathf.FloorToInt(advance*.69f));
                for(int i=0;i<rows.Count;i++){
                    float y=-28+((rows.Count-1)*.5f-i)*advance;
                    Write(rows[i],0,y,826,advance,size,"52353D");
                }
                Box(0,-432,822,2,rule);
                Texture2D thumb=null;
                if(route>=0&&route<tripKeys.Length)
                    thumb=routeThumbs[route]?routeThumbs[route]:Resources.Load<Texture2D>("Travel/"+tripKeys[route]+"_thumb");
                if(thumb){
                    // Match the ticket's original photograph, never the player's
                    // imported picture, and do not disturb the active travel stage.
                    float scale=Mathf.Min(306f/thumb.width,182f/thumb.height);
                    float w=thumb.width*scale,h=thumb.height*scale;
                    Box(254,-580,w+30,h+30,"EADBD0",4);
                    Box(254,-574,w+30,h+30,"FFFFFF",4);
                    var image=RectOf(card,"View",254,-574,w,h).gameObject.AddComponent<RawImage>();
                    image.texture=thumb;image.raycastTarget=false;
                    Box(254,-559+h*.5f,107,26,"F0C5B5DA",2);
                    Write(tripSeasons[route],-190,-515,396,56,30,rose,TextAnchor.MiddleLeft);
                    Write(tripTitles[route],-190,-595,396,95,50,"783F4B",TextAnchor.MiddleLeft);
                }else{
                    Bloom(-107,-554,.74f,"EFB5BF");Bloom(107,-554,.74f,"EFB5BF");
                    Box(0,-554,118,118,rose,59);Box(0,-554,112,112,paper,56);
                    Bloom(0,-554,2,"D87A90");
                    Write("小粉",0,-664,440,66,36,rose);
                }
                foreach(var part in card.GetComponentsInChildren<Transform>())part.gameObject.layer=layer;
                Canvas.ForceUpdateCanvases();
                RenderTripCamera(cam,target);
                RenderTexture.active=target;
                png=new Texture2D(width,height,TextureFormat.RGB24,false);
                png.ReadPixels(new Rect(0,0,width,height),0,0,false);
                return png.EncodeToPNG();
            }finally{
                RenderTexture.active=prior;
                RenderTexture.ReleaseTemporary(target);
                press.SetActive(false);
                if(Application.isPlaying){
                    if(png)Destroy(png);
                    Destroy(press);
                }else{
                    if(png)DestroyImmediate(png);
                    DestroyImmediate(press);
                }
            }
        }
    }
}
