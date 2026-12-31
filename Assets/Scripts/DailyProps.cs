using UnityEngine;
using System.Collections.Generic;

namespace PinkCompanion {
    public partial class CompanionUI {
        public Material programme,ceramic;
        GameObject screen,tea;
        Transform spoon;
        public bool TVOn=>screen&&screen.activeInHierarchy;
        public bool MakingTea=>tea&&tea.activeInHierarchy;
        static readonly Vector3 Table=new Vector3(.015f,.928f,-.775f);
        Mesh cupMesh;
        void SetDayProps(bool tv,bool brewing){
            if(tv&&!screen){
                screen=GameObject.CreatePrimitive(PrimitiveType.Quad);screen.name="Evening ferry";
                if(screen.TryGetComponent<MeshCollider>(out var screenCollider))screenCollider.enabled=false;
                screen.transform.SetParent(Studio.level.transform,true);
                screen.transform.SetPositionAndRotation(new Vector3(2.325f,1.355f,-2.061f),Quaternion.Euler(0,180,0));
                screen.transform.localScale=new Vector3(1.301f,.739f,1);
                screen.GetComponent<MeshRenderer>().sharedMaterial=programme;
            }
            if(brewing&&!tea)MakeCup();
            if(screen){
                if(!tv)TrainTV(false);
                screen.SetActive(tv);
                if(tv)TrainTV(true);
            }
            if(tea)tea.SetActive(brewing);
        }
        void MakeCup(){
            tea=new GameObject("Tea break");tea.transform.SetParent(Studio.kitchen.transform,true);
            tea.transform.position=Table;
            GameObject Item(string label,PrimitiveType shape,Vector3 pos,Vector3 size,string tint,Transform parent=null){
                var o=GameObject.CreatePrimitive(shape);
                if(o.TryGetComponent<Collider>(out var itemCollider))itemCollider.enabled=false;
                else if(o.TryGetComponent<CapsuleCollider>(out var tube))tube.enabled=false;
                else if(o.TryGetComponent<SphereCollider>(out var tip))tip.enabled=false;
                o.name=label;o.transform.SetParent(parent?parent:tea.transform,false);
                o.transform.localPosition=pos;o.transform.localScale=size;
                var mesh=o.GetComponent<MeshRenderer>();
                mesh.sharedMaterial=ceramic;
                var block=new MaterialPropertyBlock();
                block.SetColor("_Color",C(tint));mesh.SetPropertyBlock(block);
                return o;
            }
            Item("Saucer",PrimitiveType.Cylinder,new Vector3(0,.004f,0),new Vector3(.19f,.004f,.19f),"FFEBD2");
            var pot=Item("Rose cup",PrimitiveType.Cylinder,Vector3.zero,Vector3.one,"E98595");
            const int n=36;
            var profile=new[]{new Vector2(.036f,.008f),new Vector2(.047f,.027f),new Vector2(.058f,.105f),
                new Vector2(.056f,.109f),new Vector2(.052f,.106f),new Vector2(.049f,.078f)};
            var vs=new List<Vector3>();var ids=new List<int>();
            for(int row=0;row<profile.Length;row++)for(int i=0;i<n;i++){
                float a=i*2*Mathf.PI/n;
                var v=profile[row];
                vs.Add(new Vector3(v.x*Mathf.Cos(a),v.y,v.x*Mathf.Sin(a)));
                if(row==0)continue;
                int u=row*n+i,w=row*n+(i+1)%n;
                ids.AddRange(new[]{u-n,u,w,w,w-n,u-n});
            }
            cupMesh=new Mesh{name="Glazed lip"};
            cupMesh.SetVertices(vs);cupMesh.SetTriangles(ids,0);cupMesh.RecalculateNormals();
            pot.GetComponent<MeshFilter>().sharedMesh=cupMesh;
            Item("Tea",PrimitiveType.Cylinder,new Vector3(0,.085f,0),new Vector3(.1f,.003f,.1f),"AD5127");
            for(int i=0;i<=10;i++){
                float a=(i/10f-.5f)*Mathf.PI;
                var arc=Item("Handle",PrimitiveType.Capsule,new Vector3(.049f+.03f*Mathf.Cos(a),.06f+.03f*Mathf.Sin(a),0),new Vector3(.009f,.009f,.009f),"E98595");
                arc.transform.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg);
            }
            spoon=new GameObject("Teaspoon").transform;spoon.SetParent(tea.transform,false);
            Item("Steel",PrimitiveType.Cylinder,new Vector3(0,.085f,0),new Vector3(.006f,.085f,.006f),"C7C8DA",spoon);
            Item("Tip",PrimitiveType.Sphere,new Vector3(0,.011f,0),new Vector3(.018f,.029f,.006f),"CDCCDC",spoon);
            spoon.localPosition=new Vector3(0,.042f,0);
        }
        void StirSpoon(){
            if(!MakingTea)return;
            var hand=controller.Bone("rightHand");
            Vector3 toHand=hand.position-spoon.position;
            var dir=Vector3.RotateTowards(Vector3.up,toHand.normalized,.42f,0);
            spoon.rotation=Quaternion.FromToRotation(Vector3.up,dir);
        }
    }
}
