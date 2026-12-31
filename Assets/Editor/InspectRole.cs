using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
namespace PinkCompanion.EditorTools {
 public static class InspectRole {
   public static void Run(){
      const string path="Assets/Models/VRoidRebuild2/YingHui_VRoid_refined_20261226.vrm";
      Debug.Log("ROLE MToon "+Shader.Find("VRM10/MToon10"));
      AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
      var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);
      Debug.Log("ROLE root "+source);
      foreach(var r in source.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
         Debug.Log($"DETAIL {r.name} {r.sharedMesh.name} bounds={r.bounds} local={r.localBounds} enabled={r.enabled}");
         foreach(var m in r.sharedMaterials)Debug.Log($"DETAIL {m.name} {m.shader.name} tex={m.mainTexture} tint={m.color}");
      }
      foreach(var t in source.GetComponentsInChildren<Transform>(true)){
        Debug.Log($"ROLE {t.name} parent={t.parent} pos={t.position:F4} local={t.localRotation:F3} scale={t.localScale:F2}");
      }
      foreach(var r in source.GetComponentsInChildren<SkinnedMeshRenderer>())Debug.Log($"ROLE mesh {r.name} {r.sharedMesh.name} {r.sharedMesh.blendShapeCount} {r.sharedMaterial.name} {r.sharedMaterial.mainTexture} readable={r.sharedMesh.isReadable}");
   }
 }
}
