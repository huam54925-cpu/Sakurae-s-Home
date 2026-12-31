using UnityEngine;
using UnityEngine.UI;
namespace PinkCompanion {
    // Preserve the authored colours (including selection changes) so switching
    // back never needs to recreate the controls or rebuild a conversation.
    public sealed class SakuraLabel : Text {
        protected override void OnPopulateMesh(VertexHelper vh){
            base.OnPopulateMesh(vh);
            if(!SakuraInk.Dark)return;
            var v=new UIVertex();
            for(int i=0;i<vh.currentVertCount;i++){
                vh.PopulateUIVertex(ref v,i);
                v.color=SakuraInk.Ink(v.color);
                vh.SetUIVertex(v,i);
            }
        }
    }
    static class SakuraInk {
        internal static bool Dark;
        internal static Color Ink(Color c){
            if(!Dark||c.grayscale>.82f)return c;
            if(c.g>c.r+.04f)return new Color(.68f,.95f,.86f,c.a);
            if(c.b>c.r+.035f)return new Color(.86f,.83f,1,c.a);
            if(c.r>c.g+.18f)return new Color(1,.765f,.835f,c.a);
            return new Color(1,.937f,.94f,c.a);
        }
        internal static Color Paper(Color c){
            if(!Dark||c.a<.17f||c.grayscale<.62f)return c;
            float a=Mathf.Max(c.a,.89f);
            if(c.g>c.r+.02f)return new Color(.16f,.29f,.30f,a);
            if(c.b>c.r+.018f)return new Color(.245f,.22f,.35f,a);
            if(c.r-c.g>.07f)return new Color(.34f,.202f,.294f,a);
            return new Color(.162f,.137f,.222f,Mathf.Max(.91f,c.a));
        }
    }
}
