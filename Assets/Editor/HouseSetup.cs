#if UNITY_EDITOR
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Object=UnityEngine.Object;

namespace PinkCompanion.EditorTools {
    public static partial class PinkCompanionSetup {
        const string HousePath="Assets/Models/House/";
        // Keep the original Unity GUID. tools/import_02.py supplies Outfit 03yoga_change here.
        const string Yoga=HousePath+"YingHui Outfit 02pinkyoga.vrm";
        const string LakeSuit=HousePath+"YingHui Outfit 03take_a_bathe.vrm";
        const string Summer=HousePath+"YingHui VRoid Rebuildsexysummer.vrm";
        const string Winter=HousePath+"YingHui VRoid_wintersweater.vrm";
        const string Soft=HousePath+"YingHui Outfit 02softshirt.vrm";
        const string Petal=HousePath+"YingHui_Outfit01.vrm";
        static T Store<T>(T fresh,string path) where T:Object{
            var stored=AssetDatabase.LoadAssetAtPath<T>(path);
            if(!stored){AssetDatabase.CreateAsset(fresh,path);return fresh;}
            EditorUtility.CopySerialized(fresh,stored);
            Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(stored);return stored;
        }
        // Keep the imported VRM untouched. Give the thin sports top a few
        // millimetres of ease at the shoulder when the arm rolls forward.
        static void FitYogaTop(GameObject actor,SkinnedMeshRenderer body){
            var mesh=Object.Instantiate(body.sharedMesh);
            mesh.name="YogaGarment";
            var p=mesh.vertices;
            var n=mesh.normals;
            var root=actor.transform.worldToLocalMatrix*body.localToWorldMatrix;
            var inverse=root.inverse;
            var slots=body.sharedMaterials;
            Assert(slots.Length==8&&slots[2].mainTexture.name=="Yoga_14","Yoga 03 sports top");
            // Coincident UV seam vertices must share their displacement.
            // Keep their original shading normals, skin weights and UVs.
            var top=mesh.GetTriangles(2).Distinct().ToArray();
            Vector3Int Seam(Vector3 position)=>Vector3Int.RoundToInt(root.MultiplyPoint3x4(position)*1000000f);
            var normals=new Dictionary<Vector3Int,Vector3>();
            foreach(int i in top){
                var key=Seam(p[i]);
                normals.TryGetValue(key,out var sum);
                normals[key]=sum+root.MultiplyVector(n[i]).normalized;
            }
            foreach(int i in top){
                var pos=root.MultiplyPoint3x4(p[i]);
                float side=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.050f,.105f,Mathf.Abs(pos.x)));
                float armhole=side*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.145f,.22f,Mathf.Abs(pos.x))));
                var normal=normals[Seam(p[i])].normalized;
                p[i]+=inverse.MultiplyVector(normal*(.002f+.004f*armhole));
            }
            mesh.vertices=p;
            mesh.RecalculateBounds();
            body.sharedMesh=Store(mesh,"Assets/Data/YogaGarment.asset");
        }
        static void MobileMaterials(GameObject actor,string key){
            // Preserve all exported render states and shader parameters. Share common
            // face maps by content, while retaining each model's own body atlas.
            Texture2D Load(int slot){
                string owner=slot==0||slot==1||slot==2||slot==7||slot==4?"Blush":key;
                return Asset<Texture2D>(HousePath+owner+"_"+slot+".png");
            }
            bool swim=key=="Lake03";
            bool seasonal=key=="Summer"||key=="Winter";
            bool split=swim||key=="Soft"||key=="Yoga"||seasonal;
            int garment=key switch {
                "Rose"=>0,"Yoga"=>1,"Petal"=>2,"Soft"=>3,"Lake03"=>4,
                "Summer"=>5,"Winter"=>6,_=>throw new ArgumentException(key)
            };
            Texture2D Map(int id,bool hairMap=false){
                if(!split)return Load(id);
                // Yoga_18 is the second shoe map. Only hair uses Common02_18/20.
                string owner=id<=10||id==12||hairMap?"Common02":key;
                if(seasonal&&(id==15||id==16))owner="Summer";
                return Asset<Texture2D>(HousePath+owner+"_"+id+".png");
            }
            int[] maps={0,3,4,5,7,8,9,10,11,13,14,15,16,17,18,19};
            var sources=new Dictionary<Material,Material>();
            foreach(var r in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
                var list=r.sharedMaterials;
                for(int i=0;i<list.Length;i++){
                    var src=list[i];
                    if(!sources.TryGetValue(src,out var m)){
                        bool face=r.sharedMesh.name.StartsWith("Face",StringComparison.OrdinalIgnoreCase);
                        bool hair=r.sharedMesh.name.StartsWith("Hair",StringComparison.OrdinalIgnoreCase);
                        int id=face?i:hair?14:8+i;
                        int kind=hair?5:!face?(i==0?3:4):!split?i:i==3?2:i==0||i==4?0:1;
                        if(split)Assert(list.Length==(face?8:hair?1:swim?1:key=="Yoga"?8:key=="Winter"?5:6),"Unexpected slots "+key+"/"+r.name);
                        m=new Material(Shader.Find(kind==1?"Pink/Glints lilToon":"Pink/Wardrobe lilToon")){name=src.name};
                        m.SetFloat("_FabricKind",kind);
                        m.SetFloat("_Garment",garment);
                        var main=Map(split?maps[id]:face?0:3,hair);
                        m.SetTexture("_MainTex",main);
                        m.SetTexture("_OutlineTex",main);
                        m.SetTexture("_ShadowColorTex",split?main:Load(face?7:11));
                        int bump=split?(hair?20:id==8?12:id==3?6:-1):(face?2:5);
                        if(bump>=0)m.SetTexture("_BumpMap",Map(bump,hair));
                        else m.SetFloat("_UseBumpMap",0);
                        m.SetFloat("_BumpScale",face?.42f:kind==4?.88f:.63f);
                        m.SetFloat("_Cull",kind==1||kind>=4||split&&id==3?0:2);
                        if(split){
                            m.SetColor("_ShadowColor",kind==4?new Color(.897f,.79f,.875f):new Color(.954f,.806f,.866f));
                            if(kind==1)m.renderQueue=3000+new[]{0,-3,-2,0,0,-1,0,-3}[i];
                        }
                        m.SetFloat("_ShadowBlur",face?.54f:kind==4?.32f:.39f);
                        m.SetFloat("_ShadowStrength",face?.64f:.87f);
                        m.SetFloat("_ShadowBorder",face?.39f:.472f);
                        m.SetFloat("_OutlineWidth",kind<2?0:face?.036f:kind==5?.059f:.065f);
                        m.SetColor("_OutlineColor",kind==5?new Color(.71f,.47f,.56f):new Color(.68f,.416f,.48f));
                        m.SetColor("_RimColor",new Color(1,.81f,.815f,face?.061f:kind==5?.185f:.115f));
                        if(kind==1){m.SetFloat("_Cutoff",.001f);m.SetFloat("_AsUnlit",.78f);}
                        m=Store(m,HousePath+key+"_"+sources.Count+".mat");
                        sources.Add(src,m);
                    }
                    list[i]=m;
                }
                if((key=="Soft"||key=="Winter")&&r.sharedMesh.name.StartsWith("Body",StringComparison.OrdinalIgnoreCase)){
                    int knitSlot=list.Length;
                    // The exporter bakes the pink stocking into the skin atlas. Separate
                    // its triangles in the bind pose so the sheen follows bent knees.
                    var mesh=Object.Instantiate(r.sharedMesh);
                    var local=actor.transform.worldToLocalMatrix*r.localToWorldMatrix;
                    var vertices=mesh.vertices;
                    var tri=mesh.GetTriangles(0);
                    var skin=new List<int>();var knit=new List<int>();
                    for(int index=0;index<tri.Length;index+=3){
                        var at=(vertices[tri[index]]+vertices[tri[index+1]]+vertices[tri[index+2]])/3;
                        var group=local.MultiplyPoint3x4(at).y<1.055f?knit:skin;
                        group.Add(tri[index]);group.Add(tri[index+1]);group.Add(tri[index+2]);
                    }
                    Assert(knit.Count>1500&&skin.Count>1500,"stocking bind coordinates");
                    mesh.name="Body (merged) "+key;
                    mesh.subMeshCount=knitSlot+1;mesh.SetTriangles(skin,0);mesh.SetTriangles(knit,knitSlot);
                    r.sharedMesh=Store(mesh,"Assets/Data/"+key+"Garment.asset");
                    var stocking=new Material(list[0]){name=key+" • pink knit"};
                    stocking.SetFloat("_FabricKind",6);
                    stocking.SetFloat("_HosierySheen",key=="Winter"?.48f:.34f);
                    stocking.SetFloat("_BumpScale",.29f);
                    stocking.SetFloat("_OutlineWidth",.045f);
                    stocking.SetColor("_RimColor",new Color(.98f,.756f,.826f,.076f));
                    Array.Resize(ref list,knitSlot+1);
                    list[knitSlot]=Store(stocking,HousePath+key+"_Knit.mat");
                    Debug.Log( $"DAYS {key} stocking triangles {knit.Count/3}, skin {skin.Count/3}");
                }
                r.sharedMaterials=list;
                if(key=="Yoga"&&r.sharedMesh.name.StartsWith("Body",StringComparison.OrdinalIgnoreCase))FitYogaTop(actor,r);
            }
            var rig=actor.GetComponent<UniVRM10.Vrm10Instance>();
            var data=Object.Instantiate(rig.Vrm);
            data.name=key+" VRM";
            data.Meta.Thumbnail=null; // The source thumbnail is never shown in this app.
            rig.Vrm=Store(data,HousePath+key+"_Runtime.asset");
            Debug.Log($"HOUSE {key} materials={sources.Count} springs={rig.SpringBone.Springs.Count}");
        }
        static CharacterCompanionController AddMember(CompanionStudio studio, RoomFloor floor,string path,string key,bool resident){
            var obj=CreateCharacter(path,key);
            var c=obj.AddComponent<CharacterCompanionController>();
            c.studio=studio;c.floor=floor;c.mainCamera=studio.lens;c.IsResident=resident;c.SpareOutfit=!resident;
            var layers=obj.GetComponentsInChildren<SkinnedMeshRenderer>();
            c.skin=layers.Single(r=>r.sharedMesh.GetBlendShapeIndex("Fcl_EYE_Close")>=0);
            c.dress=layers.Single(r=>r.sharedMaterials[0].GetFloat("_FabricKind")==3);
            c.hair=layers.Single(r=>r.sharedMesh.name.StartsWith("Hair",StringComparison.OrdinalIgnoreCase));
            FinishMember(c,key);
            if(!resident)c.Stow();
            return c;
        }
        static void FinishMember(CharacterCompanionController c,string key){
            c.walk=Asset<TextAsset>("Assets/Data/WalkAtelier.json");
            c.contact=Shade("Soft shade","72372864",new Vector3(.9f,.55f,1));
            c.leftFoot=Shade("Left contact","572319B7",Vector3.one);
            c.rightFoot=Shade("Right contact","572319B7",Vector3.one);
            c.contact.name=key+" shadow";c.leftFoot.name=key+" L";c.rightFoot.name=key+" R";
            if(!c.IsResident){
                if(key=="Rose")c.dress.sharedMesh=Store(CharacterCompanionController.BuildRestGarment(c.dress,c.transform),"Assets/Data/SeatedDress.asset");
                if(key=="Summer"||key=="Winter"){
                    // Both exports use the same short skirt in body slot 4. The
                    // lower shoe in Summer shifts the entire rig down by 26 mm.
                    var fitted=CharacterCompanionController.BuildRestGarment(c.dress,c.transform,4);
                    c.dress.sharedMesh=Store(fitted,"Assets/Data/Seated"+key+".asset");
                }
                PomBake.Attach(c,MaterialFor("Pom","Pom","FFFFFF"),key);

            }
        }
    }
}
#endif
