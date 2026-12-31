using System;
using UnityEngine;

namespace PinkPark.Seasons
{
    [Serializable] public class ParkRoutes {public ParkCourse[] courses;}
    [Serializable] public class ParkStep
    {
        public string to, action, feet, focus, ease;
        public float seconds, lift;
        [NonSerialized] public string leftTarget,rightTarget;
        internal Vector3 Target(ParkLife park){
            if(leftTarget==null){
                int cut=to.IndexOf('+');
                leftTarget=cut<0?to:to.Substring(0,cut);
                rightTarget=cut<0?null:to.Substring(cut+1);
            }
            var p=park.Anchor(leftTarget).position;
            return rightTarget==null ? p : .5f*(p+park.Anchor(rightTarget).position);
        }
    }
    public struct ParkSample
    {
        public Vector3 position,forward;
        public ParkStep step;
        public float fraction;
        public int index;
        public bool complete;
    }
    [Serializable] public class ParkCourse
    {
        public string id,start,condition;
        public float duration,length;
        public ParkStep[] steps;
        // No movement is applied to a live actor. The existing locomotion/IK driver owns the pose.
        public ParkSample Sample(ParkLife park,float elapsed)
        {
            float t=Mathf.Max(0,elapsed);
            int i=0;
            while(i<steps.Length-1 && t>=steps[i].seconds){t-=steps[i].seconds; i++;}
            var step=steps[i];
            float u=elapsed>=duration?1:Mathf.Clamp01(t/step.seconds);
            var p=i==0?park.Anchor(start).position:steps[i-1].Target(park);
            var q=step.Target(park);
            float s=u;
            // Start at rest and reach 4/3 average speed. Brake from twice the mean speed.
            if(step.ease=="build")s=(5*u*u-2*u*u*u)/3;
            if(step.ease=="out")s=1-(1-u)*(1-u);
            var position=Vector3.Lerp(p,q,s);
            var heading=q-p;
            if(step.ease=="ring"){
                // The first and last steps are stationary. Interpolate the cyclic sequence of run markers.
                var a=steps[i==1?steps.Length-3:i-2].Target(park);
                var d=steps[i==steps.Length-2?1:i+1].Target(park);
                var b1=(q-a)*.5f;
                var b2=2*a-5*p+4*q-d;
                var b3=3*p-a-3*q+d;
                position=p+u*b1+.5f*u*u*(b2+u*b3);
                heading=b1+u*b2+1.5f*u*u*b3;
            }
            if(!string.IsNullOrEmpty(step.focus))heading=park.Anchor(step.focus).position-position;
            if(heading.sqrMagnitude<.00001f){
                for(int j=i-1;j>=0 && heading.sqrMagnitude<.00001f;j--)
                    heading=q-(j==0?park.Anchor(start).position:steps[j-1].Target(park));
            }
            var up=park.transform.up;
            heading=Vector3.ProjectOnPlane(heading,up);
            if(heading.sqrMagnitude<.00001f)heading=park.Anchor(start).TransformDirection(Vector3.up);
            return new ParkSample{
                position=position+park.transform.TransformVector(Vector3.up)*(4*step.lift*u*(1-u)),
                forward=heading.normalized, step=step, fraction=u,index=i, complete=elapsed>=duration
            };
        }
    }
}
