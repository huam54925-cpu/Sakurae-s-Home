using System.Collections.Generic;
using UnityEngine;

namespace PinkCompanion {
    public partial class CharacterCompanionController {
        // Keep the VRM spring chains live. Only the renderer sees the corrected
        // bones, so no forces or local shifts can accumulate while seated.
        struct ClothPoint {
            public Transform source, proxy;
            public Vector3 offset;
            public Quaternion orientation;
            public int panel;
        }
        ClothPoint[] seatPoints;
        Transform[] seatOriginal,seatRender;
        bool seatBound,shortSkirt;

        void PrepareSeatedCloth(){
            var joints=dress.bones;
            var mesh=dress.sharedMesh;
            var bind=mesh.bindposes;
            int hip=System.Array.IndexOf(joints,waist);
            var points=new List<ClothPoint>();
            if(hip>=0 && bind.Length==joints.Length){
                var basis=transform.worldToLocalMatrix*dress.localToWorldMatrix;
                Vector3 center=basis.MultiplyPoint3x4(bind[hip].inverse.MultiplyPoint3x4(Vector3.zero));
                for(int i=0;i<joints.Length;i++){
                    Transform t=joints[i];
                    if(!t||!bindWorld.TryGetValue(t,out var q))continue;
                    string key=t.name;
                    // Ignore the unused coat chains at the shins and the body
                    // mesh's hair, shoes, stockings and sleeves.
                    bool shortPanel=key.Contains("_TopsUpperLeg");
                    if(!shortPanel&&!key.Contains("_Skirt"))continue;
                    if(!key.StartsWith("J_Sec_")||key.Contains("_end"))continue;
                    if(seatRender==null){
                        seatOriginal=joints;
                        seatRender=(Transform[])joints.Clone();
                        shortSkirt=shortPanel;
                    }
                    var proxy=new GameObject("Seat "+key){hideFlags=HideFlags.DontSave}.transform;
                    proxy.SetParent(transform,false);
                    seatRender[i]=proxy;
                    points.Add(new ClothPoint{
                        source=t,proxy=proxy,orientation=q,
                        offset=basis.MultiplyPoint3x4(bind[i].inverse.MultiplyPoint3x4(Vector3.zero))-center,
                        panel=key.Contains("Front")?1:key.Contains("Back")?-1:0
                    });
                }
            }
            seatPoints=points.ToArray();
        }

        void FitSeatedCloth(){
            if(Furniture!=1||Sitting<=0){
                if(seatBound){dress.bones=seatOriginal;seatBound=false;}
                return;
            }
            if(seatPoints==null)PrepareSeatedCloth();
            if(seatPoints.Length==0)return;
            var hip=transform.InverseTransformPoint(waist.position);
            var knee=transform.InverseTransformPoint((left.lower.position+right.lower.position)*.5f)-hip;
            float lift=Mathf.Clamp(Mathf.Atan2(knee.y+.04f,Mathf.Max(.15f,knee.z))*Mathf.Rad2Deg,-26,0);
            float depth=Mathf.Clamp(knee.z,.22f,.47f);
            float w=Ease(Sitting);
            // The short hem follows the folded thigh closely. The flared hem
            // already extends forward in bind pose, so it needs less rotation.
            Quaternion front=Quaternion.Euler((shortSkirt?-82f:-47f)-.42f*lift,0,0);
            Quaternion back=Quaternion.Euler(shortSkirt?55f:39f,0,0);
            Quaternion side=Quaternion.Euler(-36f,0,0);
            foreach(var p in seatPoints){
                Vector3 from,to;
                Quaternion turn;
                if(p.panel>0){
                    from=new Vector3(0,-.025f,shortSkirt ? .14f : .155f);
                    to=new Vector3(0,shortSkirt ? .115f : .105f,Mathf.Min(depth*.45f,.144f));
                    turn=front;
                }else if(p.panel<0){
                    from=new Vector3(0,-.025f,-.14f);
                    to=new Vector3(0,shortSkirt ? .009f : -.005f,-.12f);
                    turn=back;
                }else{
                    float sign=Mathf.Sign(p.offset.x);
                    from=new Vector3(.198f*sign,-.025f,.005f);
                    to=new Vector3(.195f*sign,shortSkirt ? .034f : .018f,.03f);
                    turn=side*Quaternion.AngleAxis(sign*25f,Vector3.forward);
                }
                Vector3 pos=transform.TransformPoint(hip+to+turn*(p.offset-from));
                Quaternion rot=transform.rotation*turn*p.orientation;
                p.proxy.SetPositionAndRotation(Vector3.Lerp(p.source.position,pos,w),
                    Quaternion.Slerp(p.source.rotation,rot,w));
            }
            if(!seatBound){dress.bones=seatRender;seatBound=true;}
        }
    }
}
