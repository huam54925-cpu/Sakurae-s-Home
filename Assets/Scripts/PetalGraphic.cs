using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    // Shapes for the conversation card. All geometry is generated at UI layout time.
    [ExecuteAlways,RequireComponent(typeof(CanvasRenderer))]
    public class PetalGraphic : MaskableGraphic {
        public override Texture mainTexture=>Texture2D.whiteTexture;
        public string glyph="box";
        public float radius=20;
        public float borderWidth,topGloss;
        public Color borderColor=Color.white;
        public bool fixedTint;
        VertexHelper vh;
        int Add(Vector2 p, Color32 c){int n=vh.currentVertCount;vh.AddVert(p,c,Vector2.zero);return n;}
        void Disk(float x,float y,float r,Color c,int seg=26){
            int a=Add(new Vector2(x,y),c);
            for(int i=0;i<=seg;i++){
                float u=i*2*Mathf.PI/seg;
                int b=Add(new Vector2(x+r*Mathf.Cos(u),y+r*Mathf.Sin(u)),c);
                if(i!=0)vh.AddTriangle(a,b,b-1);
            }
        }
        void Line(float x,float y,float x1,float y1,float width,Color c){
            var p=new Vector2(x,y);var q=new Vector2(x1,y1);
            var n=Vector2.Perpendicular((q-p).normalized)*width*.5f;
            int a=Add(p+n,c);Add(q+n,c);Add(q-n,c);Add(p-n,c);
            vh.AddTriangle(a,a+1,a+2);vh.AddTriangle(a,a+2,a+3);
            Disk(x,y,width*.5f,c,10);Disk(x1,y1,width*.5f,c,10);
        }
        void Box(Rect box,float rad,Color c,bool glass=false){
            float r=Mathf.Min(rad,Mathf.Min(box.width,box.height)*.5f);
            int a=Add(box.center,c);
            float w=glass?Mathf.Min(r,borderWidth):0;
            for(int j=0;j<4;j++){
                float x=(j==0||j==3)?box.xMax-r:box.xMin+r;
                float y=j<2?box.yMax-r:box.yMin+r;
                for(int i=0;i<=12;i++){
                    float u=(j+i/12f)*Mathf.PI*.5f;
                    var point=new Vector2(x+Mathf.Cos(u)*r,y+Mathf.Sin(u)*r);
                    float t=glass&&box.height>0?Mathf.Clamp01(2*(point.y-box.center.y)/box.height):0;
                    int b=Add(point,Color.Lerp(c,new Color(1,1,1,c.a),topGloss*t));
                    if(b>a+1)vh.AddTriangle(a,b,b-1);
                }
            }
            vh.AddTriangle(a,a+1,vh.currentVertCount-1);
            if(w<=0)return;
            // Reuse the same arc centres and inset the inner radius.
            var rim=borderColor;
            if(SakuraInk.Dark)rim.a*=.26f;
            int first=vh.currentVertCount;
            for(int j=0;j<4;j++){
                var center=new Vector2(j==0||j==3?box.xMax-r:box.xMin+r,j<2?box.yMax-r:box.yMin+r);
                for(int i=0;i<=12;i++){
                    float u=(j+i/12f)*Mathf.PI*.5f;
                    var dir=new Vector2(Mathf.Cos(u),Mathf.Sin(u));
                    Add(center+r*dir,rim);Add(center+(r-w)*dir,rim);
                }
            }
            for(int i=first;i<vh.currentVertCount;i+=2){
                int n=i+2==vh.currentVertCount?first:i+2;
                vh.AddTriangle(i,i+1,n);vh.AddTriangle(i+1,n+1,n);
            }
        }
        protected override void OnPopulateMesh(VertexHelper helper){
            vh=helper;vh.Clear();
            if(glyph=="box"){Box(rectTransform.rect,radius,fixedTint?color:SakuraInk.Paper(color),true);return;}
            var c=fixedTint?color:SakuraInk.Ink(color);
            Color white=c.grayscale>.8f?new Color(.44f,.21f,.36f):new Color(1,.99f,.94f);
            switch(glyph){
                case "dot":Disk(0,0,Mathf.Min(rectTransform.rect.width,rectTransform.rect.height)*.47f,c);break;
                case "lock":case "unlock":{
                    float x=glyph=="lock"?0:9;
                    for(int k=0;k<12;k++){
                        float a=k*Mathf.PI/12,b=(k+1)*Mathf.PI/12;
                        Line(x+6*Mathf.Cos(a),4+6*Mathf.Sin(a),x+6*Mathf.Cos(b),4+6*Mathf.Sin(b),2.6f,c);
                    }
                    Line(x-6,4,x-6,1,2.6f,c);
                    if(x==0)Line(6,4,6,1,2.6f,c);
                    Box(new Rect(-10,-12,20,14),3,c);Disk(0,-4.5f,2.2f,white);break;
                }
                case "zoom":
                    for(int i=0;i<32;i++){
                        float a=i*Mathf.PI/16,b=(i+1)*Mathf.PI/16;
                        Line(-3+11*Mathf.Cos(a),3+11*Mathf.Sin(a),-3+11*Mathf.Cos(b),3+11*Mathf.Sin(b),3,c);
                    }
                    Line(5,-5,14,-14,4,c);Line(-8,3,2,3,2.3f,c);Line(-3,-2,-3,8,2.3f,c);break;
                case "settings":
                    for(int i=0;i<3;i++){
                        float y=10-10*i,x=i==1?6:-6;
                        Line(-14,y,14,y,2.7f,c);Disk(x,y,4.8f,c);Disk(x,y,2,white);
                    }
                    break;
                case "phone":
                    Box(new Rect(-11,-17,22,34),5,c);
                    Box(new Rect(-8,-13,16,26),3,white);
                    Line(-3,-10,3,-10,1.7f,c);
                    Disk(0,10,1.5f,c,10);break;
                case "next":
                    Line(-4,9,5,0,3,c);Line(5,0,-4,-9,3,c);break;
                case "prev":
                    Line(4,9,-5,0,3,c);Line(-5,0,4,-9,3,c);break;
                case "plush":
                    for(int j=0;j<13;j++){
                        float a=j*Mathf.PI*2/13;
                        Disk(13*Mathf.Sin(a),13*Mathf.Cos(a),5.2f,c,12);
                    }
                    Disk(0,0,14,c);
                    Disk(-6,2,2.1f,white);Disk(6,2,2.1f,white);
                    Line(-3,-3,0,-5,1.8f,white);Line(0,-5,3,-3,1.8f,white);break;
                case "music":
                    Line(-7,-10,-7,11,3,c);Line(12,-6,12,15,3,c);
                    Line(-7,10,12,14,5,c);Disk(-11,-10,5.7f,c);Disk(8,-6,5.7f,c);break;
                case "book":
                    for(int side=-1;side<=1;side+=2){
                        int start=Add(new Vector2(0,9),c);
                        Add(new Vector2(side*15,13),c);Add(new Vector2(side*15,-8),c);Add(new Vector2(0,-12),c);
                        vh.AddTriangle(start,start+1,start+2);vh.AddTriangle(start,start+2,start+3);
                        Line(side*4,4,side*11,6,1.8f,white);Line(side*4,-1,side*11,1,1.8f,white);
                        Line(0,-16,side*16,-12,2.2f,c);
                    }
                    Line(0,10,0,-11,1.7f,white);break;
                case "menu":
                    for(int i=-1;i<=1;i++){
                        Disk(-11,i*8,2.4f,c);
                        Line(-4,i*8,11,i*8,3,c);
                    }
                    break;
                case "pin":
                    Disk(0,6,12,c);
                    int top=Add(new Vector2(-10,0),c);Add(new Vector2(10,0),c);Add(new Vector2(0,-14),c);
                    vh.AddTriangle(top,top+1,top+2);Disk(0,6,5,new Color(.15f,.45f,.37f));
                    Line(-9,-17,9,-17,2,c);break;
                case "flower":
                    for(int i=0;i<5;i++){float a=i*1.25664f;Disk(11*Mathf.Sin(a),11*Mathf.Cos(a),8.6f,c);}
                    Disk(0,0,7,new Color(1,.8f,.34f));break;
                case "home":
                    Line(-17,1,0,16,5,c);Line(0,16,17,1,5,c);
                    Box(new Rect(-13,-15,26,18),4,c);Box(new Rect(-4,-15,8,12),3,white);break;
                case "view":
                    for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
                        Line(i*15,j*7,i*15,j*15,3.4f,c);Line(i*15,j*15,i*7,j*15,3.4f,c);
                    }
                    Disk(0,4,5,c);Line(-5,-6,5,-6,6,c);break;
                case "swap":
                    Line(-12,6,11,6,3.6f,c);Line(11,6,5,12,3.6f,c);
                    Line(12,-6,-11,-6,3.6f,c);Line(-11,-6,-5,-12,3.6f,c);break;
                case "wave":
                    Disk(0,-6,12,c);
                    for(int i=0;i<4;i++)Line(-9+6*i,-4,-13+6*i,12+(i==1?5:i==2?3:0),5,c);
                    Line(7,-9,15,4,5.5f,c);Line(14,10,17,14,2.8f,c);Line(9,13,10,18,2.8f,c);break;
                case "sun":
                    Disk(0,0,10,c);
                    for(int i=0;i<8;i++){float a=i*.785398f;Line(14*Mathf.Cos(a),14*Mathf.Sin(a),18*Mathf.Cos(a),18*Mathf.Sin(a),3.4f,c);}
                    break;
                case "walk":
                    Box(new Rect(-16,-16,32,33),5,c);
                    for(int i=0;i<2;i++)for(int j=0;j<2;j++)Box(new Rect(-12+i*14,-12+j*14,10,11),1.5f,white);
                    Line(-18,-15,18,-15,4,c);break;
                case "cloud":Disk(-10,-2,8,c);Disk(1,3,12,c);Disk(11,-3,7,c);Line(-10,-6,11,-6,8,c);break;
                case "heart":
                    Disk(-7,5,9,c);Disk(7,5,9,c);
                    int a0=Add(new Vector2(-15,1),c);Add(new Vector2(15,1),c);Add(new Vector2(0,-16),c);
                    vh.AddTriangle(a0,a0+1,a0+2);break;
                case "star":
                    for(int i=0;i<5;i++){float u=i*1.25664f;Line(0,0,13*Mathf.Sin(u),13*Mathf.Cos(u),10,c);}break;
                default: Disk(0,0,16,c);Disk(-6,3,2.5f,white);Disk(6,3,2.5f,white);Line(-5,-5,0,-8,2,white);Line(5,-5,0,-8,2,white);break;
            }
        }
    }
}