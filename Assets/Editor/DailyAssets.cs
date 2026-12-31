#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Video;
using Object=UnityEngine.Object;

namespace PinkCompanion.EditorTools {
    public static class DailyAssets {
        const string Root="Assets/Daily/";
        static T Load<T>(string path) where T:Object {
            var asset=AssetDatabase.LoadAssetAtPath<T>(path);
            if(!asset)throw new FileNotFoundException("Missing life prop "+path);
            return asset;
        }
        static Material Paint(string id,Texture2D texture){
            string path=Root+"Runtime/"+id+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader=Shader.Find("Pink/Household Item");
            if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,path);}
            mat.shader=shader;mat.mainTexture=texture;
            EditorUtility.SetDirty(mat);
            return mat;
        }
        public static void Build(CompanionUI ui){
            if(!AssetDatabase.IsValidFolder(Root+"Runtime"))AssetDatabase.CreateFolder("Assets/Daily","Runtime");
            ui.phoneWallpaper=Load<Texture2D>(Root+"Screens/PhoneWallpaper_01/PhoneWallpaper_01.png");
            ui.trainClip=Load<VideoClip>(Root+"Screens/SeaTrain_01/SeaTrain_01.mp4");
            if(ui.trainClip.width<640||ui.trainClip.length<1)throw new Exception("Invalid TV video");
            var wallpaper=Paint("PhoneWallpaper",ui.phoneWallpaper);
            var assets=new List<GameObject>();
            foreach(string path in Directory.GetFiles(Root,"*.fbx",SearchOption.AllDirectories).OrderBy(x=>x)){
                string id=Path.GetFileNameWithoutExtension(path);
                string folder=Path.GetDirectoryName(path).Replace('\\','/');
                string atlas=Path.GetFileName(folder);
                var mat=Paint(atlas,Load<Texture2D>(folder+"/"+atlas+"_BaseColor.png"));
                var prefab=new GameObject(id);
                try{
                    var model=Object.Instantiate(Load<GameObject>(path.Replace('\\','/')),prefab.transform,false);
                    model.name="Model";
                    var parts=model.GetComponentsInChildren<MeshRenderer>(true);
                    var b=parts.First().bounds;
                    foreach(var r in parts){
                        r.sharedMaterials=Enumerable.Repeat(r.name=="Screen"?wallpaper:mat,r.GetComponent<MeshFilter>().sharedMesh.subMeshCount).ToArray();
                        b.Encapsulate(r.bounds);
                    }
                    model.transform.localPosition-=new Vector3(b.center.x,b.min.y,b.center.z);
                    if(b.size.magnitude<.019f||b.size.magnitude>2f)throw new Exception("Prop scale "+id+" "+b.size);
                    string output=Root+"Runtime/"+id+".prefab";
                    assets.Add(PrefabUtility.SaveAsPrefabAsset(prefab,output));
                    Debug.Log($"LIFE ITEM {id} size={b.size:F4} parts={parts.Length}");
                }finally{Object.DestroyImmediate(prefab);}
            }
            ui.items=assets.ToArray();
            Debug.Log($"LIFE staged {assets.Count} props and {ui.trainClip.length:F2}s train loop");
        }
    }
}
#endif