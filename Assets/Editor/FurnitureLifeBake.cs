#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PinkCompanion.EditorTools {
    // Split only at import. The original room assets are left untouched, and
    // no readable mesh or source-node metadata is needed by the player.
    public static class FurnitureLifeBake {
#pragma warning disable CS0649
        [Serializable] class Piece {public float[] min,max;public int node,material,vertices,indices;}
        [Serializable] class Catalog {public Piece[] meshes;}
#pragma warning restore CS0649
        static bool Kitchen(Piece p){
            if(p.node==422||p.node==103||p.node==289)return false;
            return p.node==119||p.node==123||p.node==162||(p.min[0]+p.max[0])*.5f< -5.16f;
        }
        public static void Build(CompanionStudio studio,RoomFloor.Grid bed,RoomFloor.Grid kitchen){
            var root=studio.kitchen.transform;
            var catalog=JsonUtility.FromJson<Catalog>(File.ReadAllText("Source/Level/info.json"));
            void Split(int material,Predicate<int> moving,string name,Vector3 pivot){
                string file="Assets/Level/Kitchen"+material.ToString("D3");
                Mesh src=AssetDatabase.LoadAssetAtPath<Mesh>(file+".asset");
                var original=root.GetComponentsInChildren<MeshFilter>(true).Single(m=>m.sharedMesh==src);
                int v=0,i=0;
                var verts=src.vertices;var normals=src.normals;var uv=src.uv;var tris=src.triangles;
                var parts=new[]{new List<int>(),new List<int>()};
                var ids=new[]{new List<int>(),new List<int>()};
                foreach(var p in catalog.meshes){
                    if(p.material!=material||!Kitchen(p))continue;
                    int k=moving(p.node)?1:0,offset=parts[k].Count-v;
                    for(int end=v+p.vertices;v<end;v++)parts[k].Add(v);
                    for(int end=i+p.indices;i<end;i++)ids[k].Add(tris[i]+offset);
                }
                if(v!=verts.Length||i!=tris.Length||parts[1].Count==0)throw new InvalidDataException(file);
                Mesh Save(int k){
                    string path=file+(k==1?"Moving":"Fixed")+".asset";
                    var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}
                    mesh.Clear();
                    mesh.indexFormat=parts[k].Count>65000?IndexFormat.UInt32:IndexFormat.UInt16;
                    mesh.vertices=parts[k].Select(j=>verts[j]-(k==1?pivot:Vector3.zero)).ToArray();
                    mesh.normals=parts[k].Select(j=>normals[j]).ToArray();
                    mesh.uv=parts[k].Select(j=>uv[j]).ToArray();
                    mesh.SetTriangles(ids[k],0);mesh.RecalculateBounds();
                    EditorUtility.SetDirty(mesh);return mesh;
                }
                var parent=root.Find(name);
                if(!parent){
                    parent=new GameObject(name).transform;
                    parent.SetParent(root,false);parent.localPosition=pivot;
                }
                var obj=new GameObject("Moving"+material,typeof(MeshFilter),typeof(MeshRenderer));
                obj.transform.SetParent(parent,false);
                obj.GetComponent<MeshFilter>().sharedMesh=Save(1);
                var r=obj.GetComponent<MeshRenderer>();
                r.sharedMaterial=original.GetComponent<MeshRenderer>().sharedMaterial;
                r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
                if(parts[0].Count==0)UnityEngine.Object.DestroyImmediate(original.gameObject);
                else original.sharedMesh=Save(0);
            }
            var hinge=new Vector3(1.69f,0,-2.48f);
            Split(66,n=>n==121||n==125,"FridgeHinge",hinge);
            Split(73,n=>n==134||(n>=352&&n<=361),"FridgeHinge",hinge);
            Split(94,n=>n==176,"DiningChair",DeskLayout.Dining);
            Split(101,n=>n==209,"CupboardHinge",new Vector3(-1.12f,0,-2.635f));
            ReserveWardrobe(bed);
        }
        public static void ReserveWardrobe(RoomFloor.Grid bed){
            // The original workstation is part of the raster. Only the extra wardrobe needs a footprint.
            var inverse=Quaternion.Inverse(DeskLayout.BedRotation);
            for(int iz=0;iz<bed.rows;iz++)for(int ix=0;ix<bed.width;ix++){
                int index=iz*bed.width+ix;
                var p=inverse*new Vector3(bed.x0+(ix+.5f)/RoomFloor.CellsPerMetre,0,bed.z0+(iz+.5f)/RoomFloor.CellsPerMetre);
                void Block(Vector3 center,float w,float d,byte h){
                    float x=Mathf.Abs(p.x-center.x)-w*.5f,z=Mathf.Abs(p.z-center.z)-d*.5f;
                    if(x<RoomFloor.Clearance&&z<RoomFloor.Clearance)bed.allowed[index]=0;
                    if(x>0||z>0)return;
                    bed.bottom[index]=0;
                    if(bed.top[index]<h)bed.top[index]=h;
                }
                Block(DeskLayout.Wardrobe,.88f,.48f,181);
            }
        }
    }
}
#endif