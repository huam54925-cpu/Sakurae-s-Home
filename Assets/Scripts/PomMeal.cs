using UnityEngine;

namespace PinkCompanion {
    // Only the active controller advances the meal. Outfit changes copy the pose
    // but share this clock, without allocating any per-outfit blendshape meshes.
    public partial class CompanionStudio {
        internal float mealSeconds=45f;
        internal float mealStart;
        internal float mealAmount;
    }

    public partial class CharacterCompanionController {
        public float Fullness=>studio?studio.mealAmount:0;
        MaterialPropertyBlock mealBlock;
        Vector3 mealOrigin,mealForward,mealRight,mealUp;
        float mealOffset;
        static readonly int MealCentreId=Shader.PropertyToID("_MealCentre");
        static readonly int MealForwardId=Shader.PropertyToID("_MealForward");
        static readonly int MealUpId=Shader.PropertyToID("_MealUp");

        public void FinishMeal(){
            if(!studio)return;
            studio.mealStart=studio.mealAmount;
            studio.mealSeconds=0;
        }

        public void MealTick(float dt){
            if(!studio||!dress||!gameObject.activeInHierarchy)return;
            if(studio.mealSeconds>=45&&mealOffset==0)return;
            float t=studio.mealSeconds=Mathf.Min(45,studio.mealSeconds+Mathf.Max(0,dt));
            studio.mealAmount=Mathf.SmoothStep(studio.mealStart,1,t/1.3f)*
                (1-Mathf.SmoothStep(0,1,(t-9f)/36f));
            // Tie the rounded profile to the spine rather than to world height.
            // The same displacement field is used for all garment layers.
            var lower=Bone("spine");
            var upper=Bone("chest");
            var axis=lower.rotation*Quaternion.Inverse(bindWorld[lower]);
            mealUp=(upper.position-lower.position).normalized;
            mealForward=Vector3.ProjectOnPlane(axis*Vector3.forward,mealUp).normalized;
            mealRight=Vector3.Cross(mealUp,mealForward);
            mealOrigin=Vector3.Lerp(lower.position,upper.position,.355f);
            mealOffset=.031f*studio.mealAmount*(1-.23f*Sitting-.26f*Lying);
            if(mealBlock==null)mealBlock=new MaterialPropertyBlock();
            dress.GetPropertyBlock(mealBlock);
            mealBlock.SetVector(MealCentreId,new Vector4(mealOrigin.x,mealOrigin.y,mealOrigin.z,mealOffset));
            mealBlock.SetVector(MealForwardId,mealForward);
            mealBlock.SetVector(MealUpId,mealUp);
            dress.SetPropertyBlock(mealBlock);
        }

        // BakeMesh does not include GPU vertex displacement. Match the shader
        // for the collision surface, so the ball meets the visible garment.
        public Vector3 MealPoint(Vector3 position){
            if(mealOffset<=0)return position;
            Vector3 q=position-mealOrigin;
            float z=Vector3.Dot(q,mealForward);
            if(z<=.006f||z>=.23f)return position;
            float x=Vector3.Dot(q,mealRight)/.183f,y=Vector3.Dot(q,mealUp)/.166f;
            float edge=Mathf.Max(0,1-x*x-y*y);
            float depth=Mathf.SmoothStep(0,1,(z-.006f)/.047f)*(1-Mathf.SmoothStep(0,1,(z-.18f)/.05f));
            return position+mealForward*(edge*edge*depth*mealOffset);
        }
    }
}