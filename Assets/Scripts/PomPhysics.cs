using System.Collections.Generic;
using UnityEngine;

namespace PinkCompanion {
    public sealed partial class PomContact {
        // The pointer drives a spring anchor. Only this solver advances the ball,
        // so animated mesh collision and the visible centre share one clock.
        const float Mass=.057f,Frequency=43f;
        readonly List<Vector3> cloud=new List<Vector3>(2048);
        Rigidbody proxy;
        SphereCollider sphere;
        Vector3 centre,velocityWorld,closest,worldNormal,shear,rollAngle;
        float releaseTime;
        bool placed;
        public Vector3 WorldVelocity=>velocityWorld;
        public float WorldRadius=>sphere?sphere.radius:0;
        public float LoadNewtons {get;private set;}
        public float MaxOverlap {get;private set;}
        public Vector3 WorldNormal=>worldNormal;
        public Vector3 SurfaceDrag=>shear;
        public SphereCollider CollisionSphere=>sphere;
        float Indentation=>HitKind==ShawlKind?.008f:HitKind==3?.0055f:HitKind==4?.0045f:HitKind==6?.0037f:HitKind==2?.002f:.001f;
        float Friction=>HitKind==ShawlKind?.58f:HitKind==5?.48f:HitKind==4?.39f:HitKind==6?.20f:.29f;

        void MakeProxy(){
            var world=new GameObject("Pom • collision shell");
            world.layer=2; // Ignore UI picking rays.
            sphere=world.AddComponent<SphereCollider>();
            sphere.radius=radius;
            proxy=world.AddComponent<Rigidbody>();
            proxy.isKinematic=true;
            proxy.useGravity=false;
            proxy.mass=Mass;
            toy.transform.SetParent(world.transform,false);
        }

        void ResetPhysics(bool enabled){
            cloud.Clear();placed=false;LoadNewtons=MaxOverlap=0;
            centre=velocityWorld=closest=Vector3.zero;
            shear=rollAngle=surfaceVelocity=trackedPoint=Vector3.zero;
            trackedLayer=trackedIndex=0;releaseTime=0;
            worldNormal=Vector3.back;
            if(proxy)proxy.gameObject.SetActive(enabled);
        }

        // Resolve the deepest sample on a local patch. The sphere normal here
        // comes from the actual world-space contact, including during sliding.
        float Nearest(out Vector3 point){
            float d2=float.MaxValue;
            point=Vector3.zero;
            for(int i=0;i<cloud.Count;i++){
                Vector3 p=cloud[i];
                float next=(centre-p).sqrMagnitude;
                if(next<d2){point=p;d2=next;}
            }
            return Mathf.Sqrt(d2);
        }

        void Integrate(Ray ray,float r,float dt){
            bool pressing=Held&&Zone!=0&&cloud.Count!=0;
            float shell=Mathf.Clamp(Push,-.085f,1)*squash*.88f;
            sphere.radius=r*(1-shell);
            float core=sphere.radius;
            float compliance=Indentation*Mathf.Clamp01(Push);
            float dock=Mathf.Max(.16f,Vector3.Dot(actor.transform.position-ray.origin,ray.direction)-.315f);
            // Moving the anchor beyond the stop presses into the compliant layer,
            // while the collision shell remains outside the sampled surface.
            // Lift towards the camera before drifting back to the idle dock.
            // Otherwise the return spring can drag the toy through a sleeve.
            if(!Held&&releaseTime>0){
                dock=Mathf.Min(dock,freeDepth-r*.75f);
                releaseTime=Mathf.Max(0,releaseTime-dt);
            }
            float desired=pressing?freeDepth+r*(.18f+.55f*goal):dock;
            Vector3 anchor=ray.GetPoint(Mathf.Max(.16f,desired));
            if(!placed){centre=ray.GetPoint(dock);placed=true;}
            float impulse=0;
            float left=Mathf.Min(.1f,dt);
            var plane=contactRay.direction;
            Vector3 guide=pressing?normal:-ray.direction;
            worldNormal=Vector3.Slerp(worldNormal,guide,1-Mathf.Exp(-dt*(pressing?21:12))).normalized;
            while(left>.000001f){
                float h=Mathf.Min(left,1f/144f);left-=h;
                float k=Held?Frequency:22f;
                // Semi-implicit Euler, with the hand acting as a damped spring.
                Vector3 accel=(anchor-centre)*(k*k)-velocityWorld*(1.68f*k);
                velocityWorld=Vector3.ClampMagnitude(velocityWorld+accel*h,4.1f);
                // A pressed patch resists motion relative to its own material.
                // Viscous slip near rest and a load-limited impulse at speed
                // prevent the sphere from sticking to a turning limb.
                if(pressing&&LoadNewtons>.001f){
                    Vector3 slip=Vector3.ProjectOnPlane(velocityWorld-surfaceVelocity,worldNormal);
                    float grip=Friction*Mathf.Clamp01(Push);
                    var resistance=slip*(1-Mathf.Exp(-h*grip*48));
                    velocityWorld-=Vector3.ClampMagnitude(resistance,grip*LoadNewtons*h/Mass);
                }
                centre+=velocityWorld*h;
                if(pressing){
                    // Conservative sweep stop prevents fast swipes through a thin
                    // sleeve. Resolve again against 3D points for oblique contact.
                    float beyond=Vector3.Dot(centre-contactRay.origin,plane)-freeDepth-(r-core)-compliance;
                    if(beyond>0){
                        centre-=plane*beyond;
                        float speed=Mathf.Max(0,Vector3.Dot(velocityWorld,plane));
                        impulse+=Mass*speed;
                        velocityWorld-=plane*speed;
                    }
                    for(int pass=0;pass<3;pass++){
                        float d=Nearest(out var surface);
                        if(d>core-compliance+.001f)break;
                        var n=d>.00001f?(centre-surface)/d:-plane;
                        if(Vector3.Dot(n,plane)>-.04f)n=-plane;
                        float correction=core-d-compliance;
                        if(correction<=0)break;
                        centre+=n*correction;
                        float speed=Mathf.Max(0,-Vector3.Dot(velocityWorld,n));
                        impulse+=Mass*speed;
                        velocityWorld+=n*(1.08f*speed);
                    }
                }
                float floorY=actor.transform.position.y+core;
                if(centre.y<floorY){centre.y=floorY;velocityWorld.y=Mathf.Abs(velocityWorld.y)*.30f;}
            }
            float separation=pressing?Nearest(out closest):float.MaxValue;
            MaxOverlap=pressing?Mathf.Max(0,core-separation):0;
            float gap=Mathf.Max(0,separation-core);
            float touch=pressing?1-Mathf.SmoothStep(0,1,gap/(r*.34f)):0;
            float measured=dt>.00001f?impulse/dt:LoadNewtons;
            float compression=Mathf.Max(0,Vector3.Dot(anchor-centre,ray.direction));
            float elastic=Mass*Frequency*Frequency*Mathf.Min(compression,r*.75f);
            LoadNewtons=Mathf.Lerp(LoadNewtons,touch*Mathf.Min(8,Mathf.Max(elastic,measured)),1-Mathf.Exp(-37*dt));
            float stress=Mathf.Clamp01(LoadNewtons/(Mass*Frequency*Frequency*r*.38f));
            float target=touch*goal*Mathf.Lerp(.15f,1f,stress);
            float remaining=dt;
            while(remaining>0){
                float h=Mathf.Min(remaining,1f/120);
                peak+=((target-Push)*570-peak*29)*h;Push+=peak*h;
                remaining-=h;
            }
            Push=Mathf.Clamp(Push,-.085f,1.04f);
            if(pressing&&touch>0){
                var direction=(centre-closest).normalized;
                if(Vector3.Dot(direction,plane)<-.04f)
                    worldNormal=Vector3.Slerp(worldNormal,direction,1-Mathf.Exp(-dt*33)).normalized;
                // Keep the shader dimple inside the supporting patch even if
                // the pointer has already slipped onto a neighbouring triangle.
                if((hit-closest).sqrMagnitude<r*r)hit=Vector3.Lerp(hit,closest,.62f);
            }
            var relative=Vector3.ProjectOnPlane(velocityWorld-surfaceVelocity,worldNormal);
            var dragTarget=Vector3.ClampMagnitude(relative/.52f,1)*touch;
            shear=Vector3.Lerp(shear,dragTarget,1-Mathf.Exp(-(touch>0?31:16)*dt));
            shear=Vector3.ProjectOnPlane(shear,worldNormal);
            // A limited rolling arc keeps the embroidered face readable. The
            // nap settles before the heavier toy finishes rocking back.
            var rollTarget=Vector3.Cross(worldNormal,shear)*(19*Mathf.Clamp01(Push));
            rollAngle=Vector3.Lerp(rollAngle,rollTarget,1-Mathf.Exp(-(touch>0?21:12)*dt));
            proxy.transform.position=centre;
            proxy.position=centre;
        }
    }
}
