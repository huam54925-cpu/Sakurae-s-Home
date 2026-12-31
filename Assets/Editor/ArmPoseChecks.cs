#if UNITY_EDITOR
using System;
using UnityEngine;
using UnityEditor.SceneManagement;

namespace PinkCompanion.EditorTools {
    public static class ArmPoseChecks {
        // Run with -batchmode -executeMethod PinkCompanion.EditorTools.ArmPoseChecks.Verify -quit.
        // Never save the sampled poses back to the authored scene.
        public static void Verify(){
            if(!Application.isBatchMode || Application.isPlaying)throw new InvalidOperationException("Use EditMode batch");
            EditorSceneManager.OpenScene("Assets/Scenes/PinkCompanionMain.unity");
            var ui=UnityEngine.Object.FindAnyObjectByType<CompanionUI>();
            var outfits=new[]{ui.rose,ui.yoga,ui.petal,ui.soft,ui.lakeSuit,ui.summer,ui.winter};
            float peak=0,peakSpeed=0;
            foreach(var actor in outfits){
                actor.gameObject.SetActive(true);
                actor.Initialize();
                var wrists=new[]{actor.Bone("rightHand"),actor.Bone("leftHand")};
                Quaternion[] Read()=>new[]{wrists[0].localRotation,wrists[1].localRotation};
                var idle=Read();
                var previous=Read();
                Vector3 Palm(int i){
                    string side=i==0?"right":"left";
                    var f=actor.Bone(side+"MiddleProximal").position-wrists[i].position;
                    var t=actor.Bone(side+"IndexProximal").position-actor.Bone(side+"LittleProximal").position;
                    return actor.transform.InverseTransformDirection(Vector3.Cross(f,t).normalized)*(i==0?1:-1);
                }
                void Sample(CompanionAction action,int hz,Vector3 expected,bool both){
                    actor.React(action,CompanionExpression.Neutral,1,true);
                    for(int frame=1;frame<=hz;frame++){
                        actor.Tick(1f/hz);
                        for(int i=0;i<2;i++){
                            var joint=wrists[i].localRotation;
                            float speed=Quaternion.Angle(previous[i],joint)*hz;
                            float travel=Quaternion.Angle(idle[i],joint);
                            previous[i]=joint;
                            if(!float.IsFinite(travel+speed)||speed>485||travel>74)
                                throw new InvalidOperationException($"{actor.name} {action} hand {i} at {frame}/{hz}, angle {travel} speed {speed}");
                            peak=Mathf.Max(peak,travel);
                            peakSpeed=Mathf.Max(peakSpeed,speed);
                            if(frame>=.84f*hz&&(i==0||both)){
                                var palm=Palm(i);
                                var want=i==0?expected:Vector3.Reflect(expected,Vector3.right);
                                if(!float.IsFinite(palm.x)||Vector3.Dot(palm,want)<.52f)
                                    throw new InvalidOperationException($"{actor.name} {action} palm {i} at {frame}/{hz}: {palm} vs {want}");
                            }
                        }
                    }
                }
                foreach(int hz in new[]{30,60}){
                    // Interrupt one held pose with another. The second wave must
                    // have the same palm facing despite the different entry pose.
                    Sample(CompanionAction.Wave,hz,Vector3.forward,false);
                    Sample(CompanionAction.Heart,hz,Vector3.forward,true);
                    Sample(CompanionAction.Think,hz,Vector3.left,false);
                    Sample(CompanionAction.Hair,hz,Vector3.left,false);
                    Sample(CompanionAction.Clasp,hz,Vector3.left,true);
                    Sample(CompanionAction.Peace,hz,Vector3.forward,false);
                    Sample(CompanionAction.Yawn,hz,Vector3.back,false);
                    Sample(CompanionAction.Wave,hz,Vector3.forward,false);
                }
                actor.gameObject.SetActive(false);
            }
            Debug.Log($"ARM PASS {outfits.Length} rigs, 30/60 Hz, peak wrist from idle {peak:F1}, peak wrist speed {peakSpeed:F1} deg/s");
        }
    }
}
#endif
