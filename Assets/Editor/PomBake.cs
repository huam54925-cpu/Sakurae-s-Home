#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using Object=UnityEngine.Object;

namespace PinkCompanion.EditorTools {
    // Build once, so mobile players need neither CPU-readable source meshes
    // nor runtime generation of the existing 57 expression frames.
    static class PomBake {
        
        static float Smooth(float from,float to,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,x));
        static Texture2D Mask(SkinnedMeshRenderer renderer,int slot=0){
            string path=AssetDatabase.GetAssetPath(renderer.sharedMaterials[slot].mainTexture);
            var t=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            if(!ImageConversion.LoadImage(t,File.ReadAllBytes(path)))throw new Exception("Missing alpha "+path);
            return t;
        }
        static bool Visible(Texture2D t,Vector2 uv)=>t.GetPixelBilinear(uv.x,uv.y).a>=.5f;
        internal static void Attach(CharacterCompanionController c,Material mat,string key){
            string AssetPath="Assets/Data/"+key+"Cheeks.asset";
            var p=c.gameObject.AddComponent<PomContact>();
            c.pom=p;p.actor=c;p.plushMaterial=mat;
            Transform root=c.transform;
            var skin=c.skin;
            var mesh=Object.Instantiate(skin.sharedMesh);
            mesh.name="Refined face + cheek contact";
            var points=mesh.vertices;
            var normals=mesh.normals;
            var toRoot=root.worldToLocalMatrix*skin.localToWorldMatrix;
            var toSkin=toRoot.inverse;
            var head=root.InverseTransformPoint(c.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head).position);
            p.faceSides=new byte[points.Length];
            // Face skin only. Leave eyes, tongue, mouth and eyebrows in the VRM rig.
            var surface=new bool[points.Length];
            int faceSlot=mesh.subMeshCount>3?3:2;
            foreach(int idx in mesh.GetTriangles(faceSlot))surface[idx]=true;
            var faceUV=mesh.uv;
            var faceTex=Mask(skin,faceSlot);
            for(int i=0;i<points.Length;i++){
                surface[i]&=Visible(faceTex,faceUV[i]);
                if(!surface[i])p.faceSides[i]=255;
            }
            Object.DestroyImmediate(faceTex);
            for(int sign=-1;sign<=1;sign+=2){
                var d=new Vector3[points.Length];var dn=new Vector3[points.Length];int count=0;float peak=0;
                var centre=new Vector3(.059f*sign,.009f,.047f);
                var inward=new Vector3(-.76f*sign,.08f,-.65f).normalized;
                for(int i=0;i<points.Length;i++){
                    var pos=toRoot.MultiplyPoint3x4(points[i])-head;
                    float x=pos.x*sign;
                    if(!surface[i]||x<.022f||pos.z<.003f||pos.y>.04f||pos.y<-.028f)continue;
                    var q=pos-centre;
                    float s=q.x*q.x/.00053f+q.y*q.y/.00045f+q.z*q.z/.00105f;
                    float mask=Smooth(.022f,.043f,x)*Smooth(.002f,.022f,pos.z)*Smooth(-.028f,-.011f,pos.y)*(1-Smooth(.022f,.039f,pos.y));
                    float w=Mathf.Exp(-.79f*s)*mask;
                    if(w<.004f)continue;
                    if(w>.044f)p.faceSides[i]=(byte)(sign>0?2:1);
                    var normal=toRoot.MultiplyVector(normals[i]).normalized;
                    var delta=inward*(.0105f*w);
                    d[i]=toSkin.MultiplyVector(delta);
                    var grad=Vector3.ProjectOnPlane(new Vector3(q.x/.00053f,q.y/.00045f,q.z/.00105f),normal);
                    var bent=(normal-grad*(.01659f*w)).normalized;
                    dn[i]=toSkin.MultiplyVector(bent-normal);
                    peak=Mathf.Max(peak,delta.magnitude);count++;
                }
                Debug.Log($"CHECK pom cheek side={sign} head={head:F4} vertices={count} depth={peak*1000:F2}mm");
                if(count<10||peak<.006f)throw new Exception("Inspect cheek region for the new rig");
                mesh.AddBlendShapeFrame(sign>0?"Pom_R":"Pom_L",100,d,dn,null);
            }
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(AssetPath);
            if(!saved){AssetDatabase.CreateAsset(mesh,AssetPath);saved=mesh;}
            else{EditorUtility.CopySerialized(mesh,saved);Object.DestroyImmediate(mesh);EditorUtility.SetDirty(saved);}
            skin.sharedMesh=saved;
            var body=c.dress;
            points=body.sharedMesh.vertices;
            toRoot=root.worldToLocalMatrix*body.localToWorldMatrix;
            var weights=body.sharedMesh.boneWeights;
            var bones=body.bones;
            var uv=body.sharedMesh.uv;
            var clothing=new int[points.Length];
            var bodyMaterials=body.sharedMaterials;
            for(int slot=1;slot<body.sharedMesh.subMeshCount;slot++){
                int materialZone=bodyMaterials[slot].GetFloat("_FabricKind")==6?32:16;
                foreach(int i in body.sharedMesh.GetTriangles(slot))clothing[i]=materialZone;
            }
            var regions=new byte[points.Length];
            p.bodyZones=new byte[points.Length];
            for(int i=0;i<points.Length;i++){
                var v=toRoot.MultiplyPoint3x4(points[i]);
                var joint=bones[weights[i].boneIndex0].name;
                bool arm=joint.Contains("Sleeve")||joint.Contains("Arm")||joint.Contains("Hand")||joint.Contains("Thumb")
                    ||joint.Contains("Index")||joint.Contains("Middle")||joint.Contains("Ring")||joint.Contains("Little");
                bool leg=joint.Contains("Leg")||joint.Contains("Foot")||joint.Contains("Toes");
                int zone=arm?3:leg?4:v.y<.88f?4:2;
                regions[i]=(byte)(zone+(v.x>=0?8:0)+clothing[i]);

            }
            // Additional barycentric probes for large triangles. Reject invisible UVs
            // before shipping, so the phone only interpolates the animated positions.
            var samples=new List<PomContact.Patch>();
            for(int slot=0;slot<body.sharedMesh.subMeshCount;slot++){
                var tri=body.sharedMesh.GetTriangles(slot);
                var bodyMap=Mask(body,slot);
                foreach(int index in tri)if(Visible(bodyMap,uv[index]))p.bodyZones[index]=regions[index];
                for(int j=0;j<tri.Length;j+=3){
                    int a=tri[j],b=tri[j+1],d=tri[j+2];
                    float size=Mathf.Max((points[a]-points[b]).magnitude,
                        Mathf.Max((points[b]-points[d]).magnitude,(points[d]-points[a]).magnitude));
                    if(size<.018f && p.bodyZones[a]!=0 && p.bodyZones[b]!=0 && p.bodyZones[d]!=0)continue;
                    if(size<.01f)continue;
                    int n=Mathf.Clamp(Mathf.CeilToInt(size/.016f),2,5);
                    for(int v=0;v<=n;v++) for(int u=0;u<=n-v;u++){
                        if(v==n||u==n||(v==0&&u==0)||v==0&&a>b||u==0&&a>d||u+v==n&&b>d)continue;
                        float x=(float)u/n,y=(float)v/n,z=1-x-y;
                        if(!Visible(bodyMap,uv[a]*z+uv[b]*x+uv[d]*y))continue;
                        samples.Add(new PomContact.Patch{a=a,b=b,c=d,x=x,y=y,code=regions[z>=x&&z>=y?a:x>y?b:d]});
                    }
                }
                Object.DestroyImmediate(bodyMap);
            }
            p.extra=samples.ToArray();
            var hairMap=Mask(c.hair);
            var hair=c.hair.sharedMesh;
            var hairuv=hair.uv;
            p.hairHits=new byte[hairuv.Length];
            for(int i=0;i<hairuv.Length;i++)if(Visible(hairMap,hairuv[i]))p.hairHits[i]=5;
            Object.DestroyImmediate(hairMap);
            Debug.Log($"WARDROBE {key} surface probes body={Array.FindAll(p.bodyZones,b=>b!=0).Length} interpolated={samples.Count} hair={Array.FindAll(p.hairHits,b=>b!=0).Length}");
        }
    }
}
#endif
