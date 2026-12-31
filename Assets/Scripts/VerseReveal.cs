using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    // Lay out the complete text once. A centred poem must stay still as each glyph appears.
    public sealed class VerseReveal : BaseMeshEffect {
        int shown=int.MaxValue;
        public void Set(string line,int end){
            int count=end;
            if(end>=line.Length)count=int.MaxValue;
            else for(int i=0;i<end;i++)
                if(char.IsWhiteSpace(line[i])||char.IsLowSurrogate(line[i]))count--;
            if(count==shown)return;
            shown=count;graphic.SetVerticesDirty();
        }
        public override void ModifyMesh(VertexHelper mesh){
            if(!IsActive()||shown>=mesh.currentVertCount/4)return;
            var v=UIVertex.simpleVert;
            for(int i=shown*4;i<mesh.currentVertCount;i++){
                mesh.PopulateUIVertex(ref v,i);v.color.a=0;mesh.SetUIVertex(v,i);
            }
        }
    }
}
