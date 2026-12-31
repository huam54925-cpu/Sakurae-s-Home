#if UNITY_EDITOR
using System;
using UnityEngine;
namespace PinkCompanion.EditorTools {
    public static class WordsValidation {
        public static void Play(){
            Environment.SetEnvironmentVariable("PINK_WORDS_ONLY","1");
            WordPackChecks.Run();
            ArmPoseChecks.Verify();
            HouseChecks.Run();
        }
        public static void Verify(){
            int failed=0;
            void Check(Action f){try{f();}catch(Exception e){Debug.LogException(e);failed++;}}
            Check(WordPackChecks.Run);
            Check(ArmPoseChecks.Verify);
            Check(PomChecks.Verify);
            if(failed>0)throw new InvalidOperationException("Failed component checks "+failed);
            Debug.Log("WORDS120 COMPONENTS PASS");
        }
    }
}
#endif
