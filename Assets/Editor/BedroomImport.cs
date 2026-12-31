#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using System.IO;
namespace PinkCompanion.EditorTools {
    public static class BedroomImport {
        const string Folder="Assets/Bedroom/";
        // Both supplied doorways are open to empty space. Finish them with
        // recessed panels in the original room basis, batched by paint colour.
        static void Doors(Transform parent){
            var wood=new System.Collections.Generic.List<CombineInstance>();
            var frame=new System.Collections.Generic.List<CombineInstance>();
            var brass=new System.Collections.Generic.List<CombineInstance>();
            var inset=new System.Collections.Generic.List<CombineInstance>();
            var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);
            var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var px=new Vector3(.475f,0,-.8799858f);
            var pz=new Vector3(-.8799858f,0,-.475f);
            foreach(float side in new[]{-1f,1f}){
                Vector3 center=.255f*(.53f*px+(side<0?-10.8f:9.19f)*pz);
                Quaternion face=Quaternion.LookRotation(-side*pz,Vector3.up);
                void Add(System.Collections.Generic.List<CombineInstance> list,float x,float y,float z,float w,float h,float d,bool round=false){
                    var item=new CombineInstance();
                    item.mesh=(round?ball:cube).GetComponent<MeshFilter>().sharedMesh;
                    item.transform=Matrix4x4.TRS(center+face*new Vector3(x,y,z),face,new Vector3(w,h,d));
                    list.Add(item);
                }
                Add(wood,0,.851f,-.055f,.825f,1.702f,.077f);
                foreach(float sign in new[]{-1f,1f}){
                    Add(frame,.412f*sign,.875f,.022f,.062f,1.75f,.069f);
                    Add(wood,.447f*sign,.87f,.013f,.014f,1.74f,.041f);
                }
                Add(frame,0,1.73f,.023f,.92f,.072f,.074f);
                Add(wood,0,1.775f,.017f,.94f,.021f,.082f);
                foreach(float y in new[]{.41f,1.27f}){
                    Add(frame,0,y,-.01f,.607f,.59f,.021f);
                    Add(inset,0,y,0,.57f,.552f,.015f);
                    Add(wood,0,y,.009f,.53f,.515f,.018f);
                }
                Add(brass,.34f,.844f,.006f,.054f,.168f,.054f);
                Add(brass,.34f,.87f,.055f,.068f,.068f,.068f,true);
                Add(brass,.288f,.87f,.061f,.129f,.025f,.028f);
            }
            Object.DestroyImmediate(cube);Object.DestroyImmediate(ball);
            void Batch(System.Collections.Generic.List<CombineInstance> list,string key,string tint){
                string path=Folder+"Doors"+key;
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path+".asset");
                if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path+".asset");}
                mesh.Clear();mesh.CombineMeshes(list.ToArray());
                var colors=new Color32[mesh.vertexCount];System.Array.Fill(colors,new Color32(255,255,255,255));
                mesh.colors32=colors;EditorUtility.SetDirty(mesh);
                var mat=AssetDatabase.LoadAssetAtPath<Material>(path+".mat");
                if(!mat){mat=new Material(Shader.Find("Pink/Bedroom"));AssetDatabase.CreateAsset(mat,path+".mat");}
                ColorUtility.TryParseHtmlString("#"+tint,out var color);mat.color=color;EditorUtility.SetDirty(mat);
                var go=new GameObject("Doors "+key,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);
                go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=mat;
            }
            Batch(wood,"Paint","F8D3CF");Batch(frame,"Casing","FFEBDE");Batch(brass,"Handles","BF8149");Batch(inset,"Trim","BF8684");
        }
        static int[] ClearSleepingArea(Vector3[] vertices,int[] triangles){
            var inverse=Quaternion.Inverse(DeskLayout.BedRotation);
            var cushion=new bool[vertices.Length];
            int count=0;
            for(int i=0;i<vertices.Length;i++){
                Vector3 p=inverse*(vertices[i]-CharacterCompanionController.BedCentre);
                cushion[i]=p.x>-.16f&&p.x<.45f&&p.y>-.02f&&p.y<.12f&&p.z>-.65f&&p.z<-.015f;
                if(cushion[i])count++;
            }
            if(count!=902)throw new InvalidDataException("Check the new bedroom cushion bounds before baking.");
            var keep=new System.Collections.Generic.List<int>();
            for(int i=0;i<triangles.Length;i+=3){
                bool cut=cushion[triangles[i]];
                if(cut!=cushion[triangles[i+1]]||cut!=cushion[triangles[i+2]])
                    throw new InvalidDataException("Partial cushion triangle");
                if(!cut){keep.Add(triangles[i]);keep.Add(triangles[i+1]);keep.Add(triangles[i+2]);}
            }
            Debug.Log("BED removed two throw cushions, "+(triangles.Length-keep.Count)/3+" triangles");
            return keep.ToArray();
        }
        // A single rounded wood surface replaces the workbench port and metal
        // tray. Its finished height supports the original vase.
        static void FinishWritingTable(ref Vector3[] pos,ref Vector3[] normals,ref Vector2[] uv,ref Color32[] colors,ref int[] triangles){
            const int cornerSteps=6,ring=4*(cornerSteps+1);
            const float radius=.042f,hx=.447f,hz=.837f;
            const int center=ring*5,boxes=10;
            int ti=0,vi=center+1;
            pos=new Vector3[vi+24*boxes];normals=new Vector3[pos.Length];
            uv=new Vector2[pos.Length];colors=new Color32[pos.Length];
            triangles=new int[ring*27+36*boxes];
            var x=new Vector3(.475f,0,-.8799858f);var z=new Vector3(-.8799858f,0,-.475f);
            var origin=-1.3183f*x+.36675f*z;
            pos[center]=-1.151f*x+.947f*z+.7045f*Vector3.up;normals[center]=Vector3.up;
            colors[center]=new Color(.68f,.68f,.68f,1);
            for(int j=0;j<4;j++){
                float inset=j==0?.007f:j==3?.008f:0;
                float y=j switch{0=>.671f,1=>.678f,2=>.697f,_=>.7045f};
                for(int i=0;i<ring;i++){
                    int corner=i/(cornerSteps+1),k=j*ring+i;
                    float angle=(corner+(i%(cornerSteps+1))/(float)cornerSteps)*.5f*Mathf.PI;
                    var outward=x*Mathf.Cos(angle)+z*Mathf.Sin(angle);
                    var pivot=x*((corner==0||corner==3?1:-1)*(hx-radius))+z*((corner<2?1:-1)*(hz-radius));
                    pos[k]=origin+pivot+outward*(radius-inset)+Vector3.up*y;
                    normals[k]=j==3?Vector3.up:outward;
                    colors[k]=j==3?Color.white:new Color(.86f,.86f,.86f,1);
                    int next=j*ring+(i+1)%ring;
                    // The room exporter reverses the winding below.
                    if(j==3){
                        // A small contact shadow under the vase.
                        pos[k+ring]=Vector3.MoveTowards(pos[center],pos[k],.116f);
                        normals[k+ring]=Vector3.up;colors[k+ring]=Color.white;
                        triangles[ti++]=center;triangles[ti++]=next+ring;triangles[ti++]=k+ring;
                        triangles[ti++]=k;triangles[ti++]=next+ring;triangles[ti++]=next;
                        triangles[ti++]=k;triangles[ti++]=k+ring;triangles[ti++]=next+ring;
                    }
                    else{
                        triangles[ti++]=k;triangles[ti++]=k+ring;triangles[ti++]=next;
                        triangles[ti++]=next;triangles[ti++]=k+ring;triangles[ti++]=next+ring;
                    }
                }
            }
            // Reuse the table's material and collider, without the old front
            // sockets, cable guides or industrial feet.
            var vertices=pos;var tint=colors;var dirs=normals;var indices=triangles;
            void Wood(float dx,float dy,float dz,float width,float height,float depth,float light){
                Vector3 centerPoint=origin+dx*x+dy*Vector3.up+dz*z;
                void Face(Vector3 normal,Vector3 edge,Vector3 side){
                    var mid=centerPoint+.5f*normal;
                    for(int i=0;i<4;i++){
                        vertices[vi+i]=mid+((i&1)-.5f)*edge+((i>>1)-.5f)*side;
                        dirs[vi+i]=normal.normalized;
                        tint[vi+i]=new Color(light,light,light,1);
                    }
                    indices[ti++]=vi;indices[ti++]=vi+2;indices[ti++]=vi+1;
                    indices[ti++]=vi+1;indices[ti++]=vi+2;indices[ti++]=vi+3;
                    vi+=4;
                }
                var a=width*x;var b=depth*z;var c=height*Vector3.up;
                Face(a,b,c);Face(-a,c,b);Face(b,c,a);Face(-b,a,c);Face(c,a,b);Face(-c,b,a);
            }
            Wood(0,.641f,0,.852f,.062f,1.622f,.85f);
            Wood(0,.666f,0,.879f,.014f,1.65f,.72f);
            foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){
                Wood(.378f*i,.307f,.766f*j,.053f,.614f,.053f,.97f);
                Wood(.378f*i,.054f,.766f*j,.055f,.026f,.055f,.75f);
            }
            if(ti!=triangles.Length||vi!=pos.Length)throw new InvalidDataException("Writing table topology");
        }
        static void CleanWorkArea(int id,Vector3[] points,Color32[] colors,ref int[] faces){
            var x=new Vector3(.475f,0,-.8799858f);var z=new Vector3(-.8799858f,0,-.475f);
            if(id==2){
                // The tape on the old electronics tray shares a mesh with
                // cosmetics on the neighbouring cabinet. Keep the latter.
                var keep=new System.Collections.Generic.List<int>();
                bool Tape(int i)=>Vector3.Dot(points[i],z)<1.25f;
                for(int i=0;i<faces.Length;i+=3){
                    var cut=Tape(faces[i]);
                    if(Tape(faces[i+1])!=cut||Tape(faces[i+2])!=cut)throw new InvalidDataException("Joined tray geometry");
                    if(!cut){keep.Add(faces[i]);keep.Add(faces[i+1]);keep.Add(faces[i+2]);}
                }
                if(faces.Length-keep.Count!=146*3)throw new InvalidDataException("Check tray component");
                faces=keep.ToArray();return;
            }
            // Remove the baked dark patches from the retired monitor and PSU.
            for(int i=0;i<points.Length;i++){
                float u=Vector3.Dot(points[i],x),v=Vector3.Dot(points[i],z),y=points[i].y;
                bool floor=id==61||id==37;
                if(u>-.34f||v< -1.83f||v>1.48f||!floor&&(y>1.43f||v<-.78f))continue;
                float fade=Mathf.InverseLerp(-.34f,-.75f,u)*Mathf.InverseLerp(1.48f,1.13f,v);
                if(!floor)fade*=Mathf.InverseLerp(1.43f,1.07f,y);
                float shade=floor?(u<-.87f&&v>-.55f&&v<1.22f?.81f:.96f):y<.64f?.85f:.97f;
                byte value=(byte)Mathf.RoundToInt(Mathf.Lerp(colors[i].r,Mathf.Max(colors[i].r,shade*255),fade));
                colors[i]=new Color32(value,value,value,255);
            }
        }
        // Part01 combines the keyboard, mouse, monitor, headphones and other
        // props. These bounds contain only the two disconnected input meshes.
        static int BringControlsForward(Vector3[] pos){
            var rot=DeskLayout.BedRotation;
            int count=0;
            for(int i=0;i<pos.Length;i++){
                var p=Quaternion.Inverse(rot)*pos[i];
                if(p.x<2.88f||p.x>3.11f||p.y<.683f||p.y>.74f||p.z>2.31f)continue;
                bool mouse=p.z<1.66f;
                pos[i]+=rot*new Vector3(mouse?-.166f:-.158f,0,mouse?-.017f:0);
                count++;
            }
            return count;
        }
        public static void UpdateWorkstation(){
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"Part01.asset");
            var pos=mesh.vertices;
            if(BringControlsForward(pos)!=3021)throw new InvalidDataException("Unexpected workstation geometry");
            mesh.vertices=pos;mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssets();
        }
        public static GameObject Create(){
            var root=new GameObject("Pink Bedroom");
            using var reader=new BinaryReader(File.OpenRead("Source/BedroomMesh.bin"));
            int groups=reader.ReadInt32(),removed=0;
            for(int g=0;g<groups;g++){
                int id=reader.ReadInt32(), tex=reader.ReadInt32(),alpha=reader.ReadInt32();
                int n=reader.ReadInt32(), count=reader.ReadInt32();
                Vector3 ReadVector()=>new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                var pos=new Vector3[n];var normals=new Vector3[n];var colors=new Color32[n];var uv=new Vector2[n];
                for(int j=0;j<n;j++){
                    pos[j]=ReadVector();normals[j]=ReadVector();uv[j]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                    byte ao=(byte)Mathf.RoundToInt(reader.ReadSingle()*255);colors[j]=new Color32(ao,ao,ao,255);
                }
                var indices=new int[count];for(int j=0;j<count;j++)indices[j]=reader.ReadInt32();
                // Separate material groups of the old machine. Exclude the
                // equipment and all of its cables before mesh/collider creation.
                if(id is 38 or 44 or 49 or 50 or 51 or 52 or 54){
                    removed+=indices.Length/3;continue;
                }
                if(id is 2 or 37 or 61 or 67 or 68)CleanWorkArea(id,pos,colors,ref indices);
                if(id==1)BringControlsForward(pos);
                if(id==55)FinishWritingTable(ref pos,ref normals,ref uv,ref colors,ref indices);
                // Part 14 also contains the sofa cushions. Only the two loose
                // cushions inside the sleeping surface should leave the baked room.
                if(id==14)indices=ClearSleepingArea(pos,indices);
                // GLB-to-Unity basis has a negative determinant.
                for(int j=0;j<indices.Length;j+=3)(indices[j+1],indices[j+2])=(indices[j+2],indices[j+1]);
                string prefix=Folder+"Part"+id.ToString("D2");
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(prefix+".asset");
                if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,prefix+".asset");}
                mesh.Clear();mesh.vertices=pos;mesh.normals=normals;mesh.uv=uv;mesh.colors32=colors;mesh.triangles=indices;
                mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
                var mat=AssetDatabase.LoadAssetAtPath<Material>(prefix+".mat");
                if(!mat){mat=new Material(Shader.Find("Pink/Bedroom"));AssetDatabase.CreateAsset(mat,prefix+".mat");}
                bool cut=alpha==1 && id!=31;
                if(id==31)tex=28;
                if(tex>=0){
                    string image=Folder+tex.ToString("D2")+".png";
                    var importer=(TextureImporter)AssetImporter.GetAtPath(image);
                    int max=(id==67||id==61||id==3||id==32||id==33||id==58||id==37||id==28||id==30||id==41||id==35)?1024:512;
                    var platform=importer.GetPlatformTextureSettings("Android");
                    var wrap=id==61||id==67||id==68?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
                    if(!platform.overridden||importer.maxTextureSize!=max||importer.wrapMode!=wrap||importer.alphaIsTransparency!=cut||importer.mipMapsPreserveCoverage!=cut){
                        importer.wrapMode=wrap;importer.mipmapEnabled=true;importer.anisoLevel=4;
                        importer.alphaIsTransparency=cut;importer.mipMapsPreserveCoverage=cut;importer.alphaTestReferenceValue=.42f;importer.filterMode=FilterMode.Trilinear;importer.maxTextureSize=max;
                        platform.name="Android";platform.overridden=true;platform.maxTextureSize=max;
                        platform.format=cut?TextureImporterFormat.ETC2_RGBA8:TextureImporterFormat.ETC2_RGB4;
                        importer.SetPlatformTextureSettings(platform);importer.SaveAndReimport();
                    }
                    mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(image);
                    if(!mat.mainTexture)throw new FileNotFoundException(image);
                }
                string tone=tex>=0||id==39?"FFFFFF":id==56?"C27767":id==55?"F9D9C4":id==36?"F4DBBD":id==20?"E7B5B2":"564456";
                ColorUtility.TryParseHtmlString("#"+tone,out var c);mat.color=c;
                mat.SetFloat("_Cutout",cut?1:0);
                mat.SetFloat("_Prop",id==61||id==67||id==68||id==69||id==28||id==29||id==37?0:1);
                mat.SetFloat("_Glow",id==31||id==39?1:id==0||id==13||id==30?.48f:0);
                EditorUtility.SetDirty(mat);
                var part=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
                part.transform.SetParent(root.transform,false);
                part.GetComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=part.GetComponent<MeshRenderer>();renderer.sharedMaterial=mat;
                renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                if(id==67||id==68||id==58||id==3||id==22||id==32||id==55||id==41||id==12||id==59||id==73||id==1||id==63){
                    part.layer=8;part.AddComponent<MeshCollider>().sharedMesh=mesh;
                }
            }
            if(removed!=30968)throw new InvalidDataException("Review the bedroom electronics groups for this source mesh.");
            Debug.Log("BED excluded obsolete equipment, batteries, cables and floor unit: "+removed+" triangles");
            Doors(root.transform);
            root.SetActive(false);
            return root;
        }
    }
}
#endif