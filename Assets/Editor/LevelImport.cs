#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
namespace PinkCompanion.EditorTools {
    class FlatTextures : AssetPostprocessor {
        void OnPreprocessTexture(){
            if(!assetPath.StartsWith("Assets/Level/orig_"))return;
            var t=(TextureImporter)assetImporter;
            t.maxTextureSize=assetPath.Contains("164.png")||assetPath.Contains("068.png")||assetPath.Contains("131.png")?1024:512;
            t.mipmapEnabled=true;t.wrapMode=TextureWrapMode.Repeat;t.anisoLevel=3;
            var a=t.GetPlatformTextureSettings("Android");
            a.overridden=true;a.name="Android";a.maxTextureSize=t.maxTextureSize;
            a.format=TextureImporterFormat.ETC2_RGBA8;
            t.SetPlatformTextureSettings(a);
        }
    }
    static class LevelImport {
#pragma warning disable CS0649
        [Serializable] class Piece{public string name;public float[] min,max;public int node,material,vertices,indices;}
        [Serializable] class Paint{public string name,texture;public float[] color;}
        [Serializable] class Catalog{public Piece[] meshes;public Paint[] materials;}
#pragma warning restore CS0649
        class Part{
            public readonly List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();
            public readonly List<Vector2> uv=new List<Vector2>();
            public readonly List<int> ids=new List<int>();
        }
        static bool BathroomPart(Piece p){
            float x=(p.min[0]+p.max[0])*.5f,z=(p.min[2]+p.max[2])*.5f;
            return p.node==117||p.node==122||p.node==160||(x>11.2f&&x<15&&z> -1.68f&&z<2.78f);
        }
        static bool Use(Piece p,bool kitchen){
            if(p.node==422||p.node==103||p.node==289||p.material==200||p.material==198||p.material==196)return false;
            if(p.node==119||p.node==123||p.node==162)return true;
            float x=(p.min[0]+p.max[0])*.5f;
            if(p.name.StartsWith("Bedroom")&&x>4)return false;
            return kitchen?x< -5.16f:x>=-5.16f&&x<4.28f;
        }
        public static void Import(CompanionStudio studio){
            var data=JsonUtility.FromJson<Catalog>(File.ReadAllText("Source/Level/info.json"));
            studio.level=Create(false,data,new Vector3(1.82f,0,-1.40f),out studio.levelBounds);
            studio.kitchen=Create(true,data,new Vector3(-7.96f,0,.70f),out studio.kitchenBounds);
            studio.bath=Create(false,data,new Vector3(12.75f,0,.52f),out studio.bathBounds,true);
            studio.bathSpot=new Vector3(0,0,-1.09f);
            studio.levelSpot=new Vector3(.72f,0,-.84f);
            studio.kitchenSpot=new Vector3(-1.37f,0,.05f);
        }
        static GameObject Create(bool kitchen,Catalog catalog,Vector3 origin,out Bounds area,bool bath=false){
            string label=bath?"RoseBath":kitchen?"Kitchen":"Lounge";
            var root=new GameObject(label);
            Vector3 Place(Vector3 v){v-=origin;v.x=-v.x;return v;}
            area=new Bounds(Place(kitchen?new Vector3(-7.8f,1.5f,1.5f):new Vector3(-.5f,1.5f,.4f)),kitchen?new Vector3(5,3,9):new Vector3(9,3,8.8f));
            if(bath)area=new Bounds(Place(new Vector3(13.10f,1.5f,.50f)),new Vector3(3.60f,3,4));
            using var reader=new BinaryReader(File.OpenRead("Source/Level/level.bin"));
            var batches=new Dictionary<int,Part>();
            int count=reader.ReadInt32();
            for(int i=0;i<count;i++){
                int nv=reader.ReadInt32(),ni=reader.ReadInt32(),id=reader.ReadInt32(),node=reader.ReadInt32();
                var p=catalog.meshes[i];
                if(p.node!=node||id!=p.material||nv!=p.vertices||ni!=p.indices)throw new InvalidDataException(p.name);
                if(bath?!BathroomPart(p):!Use(p,kitchen)){reader.BaseStream.Position+=nv*32+ni*4;continue;}
                if(!batches.TryGetValue(id,out Part batch))batches[id]=batch=new Part();
                int index=batch.v.Count;
                for(int v=0;v<nv;v++){
                    batch.v.Add(Place(new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle())));
                    batch.n.Add(new Vector3(-reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle()));
                    batch.uv.Add(new Vector2(reader.ReadSingle(),1-reader.ReadSingle()));
                }
                for(int j=0;j<ni;j+=3){
                    int a=reader.ReadInt32(),b=reader.ReadInt32(),c=reader.ReadInt32();
                    batch.ids.Add(index+a);batch.ids.Add(index+c);batch.ids.Add(index+b);
                }
            }
            int triangles=0;
            foreach(var pair in batches){
                var b=pair.Value;var paint=catalog.materials[pair.Key];var index=pair.Key;
                string prefix="Assets/Level/"+label+index.ToString("D3");
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(prefix+".asset");
                if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,prefix+".asset");}
                mesh.Clear();mesh.indexFormat=b.v.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16;
                mesh.SetVertices(b.v);mesh.SetNormals(b.n);mesh.SetUVs(0,b.uv);mesh.SetTriangles(b.ids,0);
                mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);triangles+=b.ids.Count/3;
                string path=(bath?"Assets/Level/RoseBathPaint":"Assets/Level/Paint")+index.ToString("D3")+".mat";
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(!mat){mat=new Material(Shader.Find("Pink/Apartment"));AssetDatabase.CreateAsset(mat,path);}
                if(!string.IsNullOrEmpty(paint.texture)){
                    mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(paint.texture);
                    if(!mat.mainTexture)throw new Exception("Missing texture "+paint.texture+" "+paint.name);
                }
                string name=paint.name.ToLowerInvariant();
                float blush=name.Contains("sofa")||name.Contains("wall")||name.Contains("curtain")||name.Contains("rug")||name.Contains("carpet")||name.Contains("kitchen")?.48f:.17f;
                if(bath){
                    blush=index==189?.78f:index==190?.51f:index==71?.46f:index==8||index==174?.85f:index==5?.26f:.31f;
                    if(name.Contains("plant")||name.Contains("duck")||name.Contains("ivy"))blush=.073f;
                }
                bool cut=name.Contains("cutout")||name.Contains("plant")||name.Contains("lace")||name.Contains("fade");
                mat.SetFloat("_Blush",blush);mat.SetFloat("_Mask",cut?1:0);mat.SetFloat("_Day",index==138?1:0);
                var color=paint.color;
                mat.color=new Color(color[0],color[1],color[2],1).gamma;
                if(bath){
                    mat.color*=index==189?new Color(1.09f,.925f,.974f):
                        index==8||index==174?new Color(1.08f,.81f,.93f):new Color(1.044f,1.008f,1.026f);
                }
                EditorUtility.SetDirty(mat);
                var piece=new GameObject(paint.name,typeof(MeshFilter),typeof(MeshRenderer));
                piece.transform.SetParent(root.transform,false);
                piece.GetComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=piece.GetComponent<MeshRenderer>();renderer.sharedMaterial=mat;
                renderer.receiveShadows=false;renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
            Debug.Log($"CHECK {label} batches={batches.Count} triangles={triangles}");
            root.SetActive(false);return root;
        }
    }
}
#endif
