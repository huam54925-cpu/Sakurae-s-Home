#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Collections.Generic;

namespace PinkCompanion.EditorTools {
    // Preserve rest-space garment boundaries, even on stretched shoulder UVs.
    public class WardrobeCoordinates : AssetPostprocessor {
        void OnPostprocessModel(GameObject model){
            if(assetPath!="Assets/Models/PinkNurseCharacter.fbx")return;
            var sk=model.GetComponentInChildren<SkinnedMeshRenderer>();
            if(!sk)return;
            var mesh=sk.sharedMesh;
            var toRoot=model.transform.worldToLocalMatrix*sk.transform.localToWorldMatrix;
            var pos=mesh.vertices;
            var uv=new List<Vector2>(pos.Length);
            foreach(var p in pos){
                Vector3 r=toRoot.MultiplyPoint3x4(p);
                uv.Add(new Vector2(r.x,r.y));
            }
            mesh.SetUVs(2,uv);
            Debug.Log("CHECK garment range "+uv.Min(x=>x.y)+".."+uv.Max(x=>x.y));
        }
    }
}
#endif