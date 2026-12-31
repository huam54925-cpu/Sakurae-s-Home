using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;

namespace PinkCompanion {
    public partial class CompanionUI {
        public Material quiltMaterial;
        public float QuiltAmount {get;private set;}
        const int QX=54,QZ=44,QStride=QX+1,QCount=QStride*(QZ+1);
        const float FootEnd=-1.068f,FarEdge=-.857f,EdgeWidth=1.33f;
        Text quiltButton;
        GameObject quilt;
        Mesh quiltMesh,quiltBake;
        MeshRenderer quiltRenderer;
        Vector3[] quiltPoints;
        float[] quiltH;
        List<Vector3> quiltBody;
        MaterialPropertyBlock quiltBlock;
        CharacterCompanionController quiltOwner;
        bool covered;
        float neckEnd,baseChest,quiltTime;
        static readonly int BreathId=Shader.PropertyToID("_QuiltBreath");

        void BuildQuilt(){
            quiltButton=Pill(safe,"盖被子",244,-148,165,58,ToggleQuilt,"FFFAF2F7","A33965",24,"cloud",true);
            quiltButton.transform.parent.gameObject.SetActive(false);
        }
        bool InBed=>controller&&Studio.Bedroom&&controller.Furniture==2&&controller.RestTarget==2&&controller.Lying>.99f;
        public void ToggleQuilt(){
            if(!InBed)return;
            covered=!covered;
            quiltButton.text=covered?"掀被子":"盖被子";
        }
        void ReleaseExtras(){
            if(quilt)Destroy(quilt);
            if(quiltMesh)Destroy(quiltMesh);
            if(quiltBake)Destroy(quiltBake);
        }

        void CreateQuilt(){
            quilt=new GameObject("Rose quilt",typeof(MeshFilter),typeof(MeshRenderer));
            quilt.layer=2;
            quiltRenderer=quilt.GetComponent<MeshRenderer>();
            quiltRenderer.sharedMaterial=quiltMaterial;
            quiltRenderer.shadowCastingMode=ShadowCastingMode.Off;
            quiltRenderer.receiveShadows=false;
            quiltRenderer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            quiltMesh=new Mesh{name="Cotton shell"};quiltMesh.MarkDynamic();
            quiltBake=new Mesh{name="Rest garment surface"};quiltBake.MarkDynamic();
            quilt.GetComponent<MeshFilter>().sharedMesh=quiltMesh;
            quiltBlock=new MaterialPropertyBlock();
            quiltPoints=new Vector3[QCount*2];
            quiltBody=new List<Vector3>(16384);
            quiltH=new float[QCount];
            var uv=new Vector2[QCount*2];
            var tris=new List<int>(12*(QX*QZ+QX+QZ));
            void Face(int a,int b,int c,int d){
                tris.Add(a);tris.Add(b);tris.Add(c);
                tris.Add(c);tris.Add(b);tris.Add(d);
            }
            for(int j=0;j<=QZ;j++)for(int i=0;i<=QX;i++){
                int a=j*QStride+i,b=a+QCount;
                uv[a]=uv[b]=new Vector2((float)i/QX,(float)j/QZ);
                if(j<QZ&&i<QX){
                    Face(a,a+QStride,a+1,a+1+QStride);
                    Face(b,b+1,b+QStride,b+1+QStride);
                }
                if(i<QX&&j==0)Face(a,a+1,b,b+1);
                if(i<QX&&j==QZ)Face(a,b,a+1,b+1);
                if(j<QZ&&i==0)Face(a,b,a+QStride,b+QStride);
                if(j<QZ&&i==QX)Face(a,a+QStride,b,b+QStride);
            }
            quiltMesh.vertices=quiltPoints;quiltMesh.uv=uv;
            quiltMesh.SetTriangles(tris,0,false);
        }

        // The bed uses actor-local X from feet to pillow. Capture the posed
        // garment once on settling, including any post-meal displacement.
        void FitQuilt(){
            var root=controller.transform;
            quilt.transform.SetPositionAndRotation(root.position,root.rotation);
            quiltOwner=controller;
            Vector3 Local(string bone)=>root.InverseTransformPoint(controller.Bone(bone).position);
            baseChest=Local("upperChest").y;
            neckEnd=Mathf.Clamp(Mathf.Min(Local("neck").x-.038f,Local("head").x-.124f),.26f,.53f);
            var mesh=controller.dress;
            mesh.BakeMesh(quiltBake);
            quiltBake.GetVertices(quiltBody);
            var world=mesh.localToWorldMatrix;
            var local=root.worldToLocalMatrix;
            float dx=(neckEnd-FootEnd)/QX,dz=EdgeWidth/QZ;
            for(int a=0;a<QCount;a++)quiltH[a]=0;
            for(int i=0;i<quiltBody.Count;i++){
                var p=local.MultiplyPoint3x4(controller.MealPoint(world.MultiplyPoint3x4(quiltBody[i])));
                if(p.x>neckEnd+.044f||p.x<FootEnd||p.y<0)continue;
                int col=Mathf.Clamp(Mathf.RoundToInt((p.x-FootEnd)/dx),0,QX);
                int row=Mathf.Clamp(Mathf.RoundToInt((p.z-FarEdge)/dz),0,QZ);
                int k=row*QStride+col;
                quiltH[k]=Mathf.Max(quiltH[k],p.y+.061f);
            }
            // Bidirectional slope limits let the cotton span creases, elbows and
            // the gap between calves without following individual mesh triangles.
            void Drape(int a,int b,int step,float drop){
                for(int k=a+step;k!=b+step;k+=step)quiltH[k]=Mathf.Max(quiltH[k],quiltH[k-step]-drop);
            }
            for(int j=0;j<=QZ;j++){
                int a=j*QStride;
                Drape(a,a+QX,1,dx*.86f);Drape(a+QX,a,-1,dx*.86f);
            }
            for(int i=0;i<=QX;i++){
                int b=i+QZ*QStride;
                Drape(i,b,QStride,dz*1.16f);Drape(b,i,-QStride,dz*1.16f);
            }
            for(int pass=0;pass<2;pass++){
                for(int j=1;j<QZ;j++)for(int i=1;i<QX;i++){
                    int k=j*QStride+i;
                    quiltH[k]=.5f*quiltH[k]+.125f*(quiltH[k+1]+quiltH[k-1]+quiltH[k+QStride]+quiltH[k-QStride]);
                }
            }
        }

        void SpreadQuilt(){
            float fraction=Mathf.SmoothStep(0,1,QuiltAmount);
            float draw=Mathf.Lerp(.025f,1,fraction);
            float lift=.134f*Mathf.Sin(Mathf.PI*fraction);
            for(int j=0;j<=QZ;j++){
                float v=(float)j/QZ;
                float z=FarEdge+v*EdgeWidth;
                float overhang=Mathf.SmoothStep(0,1,(z-.272f)/.20f);
                for(int i=0;i<=QX;i++){
                    float u=(float)i/QX;
                    int a=j*QStride+i;
                    float s=u*draw;
                    float x=Mathf.Lerp(FootEnd,neckEnd,s);
                    int k=Mathf.Min((int)(s*QX),QX-1);
                    int row=j*QStride;
                    float height=Mathf.Lerp(quiltH[row+k],quiltH[row+k+1],s*QX-k);
                    float rim=Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v));
                    float loft=Mathf.SmoothStep(0,1,rim*28);
                    float fold=Mathf.Sin(28*z+3*Mathf.Sin(6*x))*.009f+Mathf.Sin(37*x+5*z)*.004f;
                    float hem=.016f*Mathf.Sin(Mathf.PI*Mathf.Clamp01((1-u)*10));
                    float y=.043f+height+fold+hem+lift*u*u;
                    y-=.161f*overhang*(1-Mathf.Clamp01(height*6));
                    var top=new Vector3(x,y,z-.055f*overhang);
                    quiltPoints[a]=top;
                    quiltPoints[a+QCount]=top-Vector3.up*(.011f+.02f*loft);
                }
            }
            quiltMesh.vertices=quiltPoints;
            quiltMesh.RecalculateNormals();quiltMesh.RecalculateBounds();
        }

        void QuiltTick(float dt){
            if(!quiltButton)return;
            bool ready=InBed;
            var panel=(RectTransform)quiltButton.transform.parent;
            if(panel.gameObject.activeSelf!=ready)panel.gameObject.SetActive(ready);
            if(ready)panel.anchoredPosition=new Vector2(244,(Observing||RestMode)&&tipLeft>0?-225:-148);
            if(!ready&&covered){covered=false;quiltButton.text="盖被子";}
            float was=QuiltAmount;
            QuiltAmount=Mathf.MoveTowards(was,covered?1:0,dt*(ready?1.48f:3.6f));
            if(!controller||controller.Furniture!=2||!Studio.Bedroom)QuiltAmount=0;
            if(QuiltAmount<=0){
                if(quilt&&quilt.activeSelf)quilt.SetActive(false);
                quiltOwner=null;
                return;
            }
            if(!quilt)CreateQuilt();
            if(quiltOwner!=controller){FitQuilt();SpreadQuilt();}
            else if(was!=QuiltAmount)SpreadQuilt();
            if(!quilt.activeSelf)quilt.SetActive(true);
            quiltTime+=dt;
            float breath=controller.transform.InverseTransformPoint(controller.Bone("upperChest").position).y-baseChest;
            quiltBlock.SetFloat(BreathId,Mathf.Clamp(breath,-.01f,.018f)+.004f*Mathf.Sin(1.6f*quiltTime));
            quiltRenderer.SetPropertyBlock(quiltBlock);
        }
    }
}
