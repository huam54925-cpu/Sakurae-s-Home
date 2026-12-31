#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PinkCompanion.EditorTools {
    // Geometry is baked by tools/prepare_lake.py. The runtime receives Unity meshes
    // and three shared shaders only. The source GLB is never opened on Android.
    public static partial class LakeImport {
        const string Folder="Assets/Lake/";
        static Material Paint(string key,string shaderName){
            string path=Folder+key+".mat";
            var shader=Shader.Find(shaderName);
            if(!shader)throw new InvalidOperationException("Lake shader missing "+shaderName);
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material){
                material=new Material(shader);
                AssetDatabase.CreateAsset(material,path);
            }
            material.shader=shader;
            EditorUtility.SetDirty(material);
            return material;
        }

        public static GameObject Build(){
            if(!AssetDatabase.IsValidFolder("Assets/Lake"))AssetDatabase.CreateFolder("Assets","Lake");
            var root=new GameObject("Sakura Lake");
            root.SetActive(false);
            var wood=Paint("Blossom","Pink/Lake Shore");
            var ducks=Paint("Waterfowl","Pink/Lake Shore");
            ducks.SetFloat("_Drift",1);
            var lake=Paint("Ripples","Pink/Lake Ripples");
            var sky=Paint("Daylight","Pink/Lake Sky");
            foreach (var file in new[]{"Shore","Gate"}){
            using var reader=new BinaryReader(File.OpenRead("Source/Lake/"+file+".bin"));
            int count=reader.ReadInt32(),triangles=0;
            for(int i=0;i<count;i++){
                string key=reader.ReadString();
                int nv=reader.ReadInt32(),ni=reader.ReadInt32();
                if(nv<3||nv>=65536||ni%3!=0)throw new InvalidDataException("Invalid lake mesh "+key);
                var vertices=new Vector3[nv];
                var normals=new Vector3[nv];
                var colors=new Color32[nv];
                for(int j=0;j<nv;j++){
                    vertices[j]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    normals[j]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    colors[j]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());
                }
                int[] ids=new int[ni];
                for(int j=0;j<ni;j++)ids[j]=reader.ReadUInt16();
                if(key=="Lake")RefineWater(ref vertices,ref normals,ref colors,ref ids);
                if(key=="Pier")Ladder(ref vertices,ref normals,ref colors,ref ids);
                triangles+=ids.Length/3;
                string path=Folder+key+".asset";
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(!mesh){
                    mesh=new Mesh();
                    AssetDatabase.CreateAsset(mesh,path);
                }
                mesh.Clear();
                mesh.indexFormat=IndexFormat.UInt16;
                mesh.vertices=vertices;
                mesh.normals=normals;
                mesh.colors32=colors;
                mesh.triangles=ids;
                mesh.RecalculateBounds();
                if(key=="Ducklings"||key=="Lake"){
                    var bounds=mesh.bounds;
                    bounds.Expand(key=="Lake"?.18f:2.5f);
                    mesh.bounds=bounds;
                }
                EditorUtility.SetDirty(mesh);
                var part=new GameObject(key,typeof(MeshFilter),typeof(MeshRenderer));
                part.transform.SetParent(root.transform,false);
                part.GetComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial=key=="Sky"?sky:key=="Lake"?lake:key=="Ducklings"?ducks:wood;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=key=="Pier";
                renderer.lightProbeUsage=LightProbeUsage.Off;
                renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            }
            if(reader.BaseStream.Position!=reader.BaseStream.Length)throw new InvalidDataException("Incomplete lake import");
            Debug.Log($"CHECK Sakura Lake {file} batches={count} triangles={triangles}");
            }
            return root;
        }
    }
}
#endif
