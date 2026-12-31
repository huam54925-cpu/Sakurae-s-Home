using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using System.Threading;
using UnityEngine.Android;
using UnityEngine.Scripting;
#endif

namespace PinkCompanion {
    public static class WordPacks {
        static List<WordPack> packs;
        static List<WordScene> active;
        static Dictionary<string,WordScene> index;
        static string folder;
        static int revision;
        static bool busy;
        public static IReadOnlyList<WordPack> Packs {get{Warmup();return packs;}}
        public static IReadOnlyList<WordScene> Active {get{Warmup();return active;}}
        public static int Revision {get{Warmup();return revision;}}
        public static bool Busy {get{Warmup();return busy;}}
        public static WordScene Find(string key){
            Warmup();
            return key!=null&&index.TryGetValue(key,out var s)?s:null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset(){
            packs=null;active=null;index=null;busy=false;revision=0;
        }
        // Read only a small Resources asset synchronously. Android's APK assets are not ordinary files.
        public static void Warmup(){
            if(packs!=null)return;
            var first=Resources.Load<TextAsset>("Words/First");
            if(!first)throw new InvalidOperationException("Missing built-in Words/First");
            var builtin=WordPackCodec.Parse(first.text,"First.json",true);
            folder=Path.Combine(Application.persistentDataPath,"WordPacks");
            builtin.enabled=WordPackStore.IsEnabled(folder,builtin);
            Reindex(new List<WordPack>{builtin});
            if(Directory.Exists(folder))ReadSaved(folder,packs);
        }
        static async void ReadSaved(string root,List<WordPack> previous){
            busy=true;
            try{
                var result=await Task.Run(()=>WordPackStore.Load(root,previous[0]));
                if(packs==previous)Reindex(result);
            }catch(Exception e){
                Debug.LogWarning("Word library: "+e.GetType().Name);
            }finally{if(root==folder)busy=false;}
        }
        static void Reindex(List<WordPack> snapshot){
            var list=new List<WordScene>();
            var byKey=new Dictionary<string,WordScene>(StringComparer.Ordinal);
            foreach(var pack in snapshot){
                if(!pack.enabled)continue;
                foreach(var s in pack.scenes){list.Add(s);byKey.Add(s.Key,s);}
            }
            packs=snapshot;active=list;index=byKey;revision++;
        }
        public static string SetEnabled(WordPack pack,bool value){
            if(Busy)return "请稍候，正在整理言叶。";
            if(pack==null||!packs.Contains(pack))return "请重新选择对话包。";
            try{
                WordPackStore.Switch(folder,pack,value);
                Reindex(new List<WordPack>(packs));
                return value?"已启用。":"已停用。";
            }catch(Exception){return "暂时无法保存，请稍后再试。";}
        }
        public static string Remove(WordPack pack){
            if(Busy)return "请稍候，正在整理言叶。";
            if(pack==null||!packs.Contains(pack))return "请重新选择对话包。";
            if(pack.builtin)return "内置言叶可停用，不能删除。";
            try{
                WordPackStore.Remove(folder,pack);
                var next=new List<WordPack>(packs);
                next.Remove(pack);Reindex(next);
                return "已移除，原文件未改动。";
            }catch(Exception){return "暂时无法移除，请稍后再试。";}
        }

        // All public calls and callbacks run on the Unity main thread.
        public static void Pick(Action<string> done){
            if(done==null)throw new ArgumentNullException(nameof(done));
            if(Busy){done("请稍候，正在整理言叶。");return;}
#if UNITY_EDITOR
            string path=UnityEditor.EditorUtility.OpenFilePanelWithFilters("导入言叶","",
                new[]{"对话包","json,jsonl,gz,txt"});
            if(string.IsNullOrEmpty(path)){done(null);return;}
            busy=true;
            Import(path,Path.GetFileName(path),false,done);
#elif UNITY_ANDROID
            busy=true;
            try{
                pending=new Response(done);
                using var picker=new AndroidJavaClass("com.pinkcompanion.words.WordPicker");
                picker.CallStatic("pick",AndroidApplication.currentActivity,pending);
            }catch(Exception e){
                Debug.LogWarning("Word picker: "+e.GetType().Name);
                pending=null;busy=false;
                done("无法打开文件选择器，请稍后再试。");
            }
#else
            done("请在安卓设备或 Unity 编辑器中导入。");
#endif
        }
        static async void Import(string path,string name,bool temporary,Action<string> done){
            var previous=packs;
            string root=folder;
            string message;
            try{
                var next=await Task.Run(()=>{
                    var pack=WordPackCodec.Read(path,name);
                    return WordPackStore.Install(root,previous,pack);
                });
                if(packs!=previous)return;
                Reindex(next);
                var imported=next[next.Count-1];
                message="导入成功，共 "+imported.scenes.Length+" 篇。"+(imported.enabled?"":"仍为停用状态。");
            }catch(InvalidDataException e){message=e.Message;}
            catch(Exception e){
                Debug.LogWarning("Word import: "+e.GetType().Name);
                message="导入失败，请检查文件和剩余空间。";
            }finally{
                if(temporary)WordPackStore.TryDelete(path);
                if(root==folder)busy=false;
            }
            done(message);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static Response pending;
        [Preserve] sealed class Response:AndroidJavaProxy {
            readonly SynchronizationContext main=SynchronizationContext.Current;
            readonly Action<string> done;
            internal Response(Action<string> done):base("com.pinkcompanion.words.WordPicker$Callback"){this.done=done;}
            [Preserve] public void onWords(string path,string name){
                main.Post(_=>{
                    if(pending!=this)return;
                    pending=null;
                    if(path=="cancel"||path=="error"||path=="size"||string.IsNullOrEmpty(path)){
                        busy=false;
                        done(path=="cancel"?null:path=="size"?"文件不能大于 16 MB。":"无法读取，请试试本机文件。");
                    }else Import(path,name,true,done);
                },null);
            }
        }
#endif
    }

    // Rendered pages hold immutable scene references. Stage and validate a complete replacement
    // before publishing a new list so even an already visible conversation stays coherent.
    internal static class WordPackStore {
        const int MaxInstalled=32,MaxTotal=24000;
        static string FileFor(string folder,WordPack pack)=>Path.Combine(folder,"pack_"+pack.id+".json");
        static string Disabled(string folder,WordPack pack)=>FileFor(folder,pack)+".off";
        internal static bool IsEnabled(string folder,WordPack pack)=>!File.Exists(Disabled(folder,pack));
        internal static void TryDelete(string path){
            try{File.Delete(path);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
        internal static void Switch(string folder,WordPack pack,bool on){
            Directory.CreateDirectory(folder);
            var flag=Disabled(folder,pack);
            if(on)File.Delete(flag);
            else using(File.Create(flag)){}
            pack.enabled=on;
        }
        internal static void Remove(string folder,WordPack pack){
            if(pack.builtin)throw new InvalidOperationException();
            string path=FileFor(folder,pack);
            File.Delete(path+".previous");
            File.Delete(path);
            TryDelete(Disabled(folder,pack));
        }
        internal static List<WordPack> Load(string folder,WordPack first){
            var result=new List<WordPack>{first};
            if(!Directory.Exists(folder))return result;
            foreach(var backup in Directory.GetFiles(folder,"pack_*.json.previous")){
                var file=backup.Substring(0,backup.Length-".previous".Length);
                if(!File.Exists(file))File.Move(backup,file);
                else TryDelete(backup);
            }
            var files=Directory.GetFiles(folder,"pack_*.json");
            Array.Sort(files,StringComparer.Ordinal);
            foreach(var path in files){
                try{
                    var item=WordPackCodec.Read(path,Path.GetFileName(path),true);
                    if(path!=FileFor(folder,item))continue;
                    item.enabled=IsEnabled(folder,item);
                    result=Merged(result,item);
                }catch(Exception e)when(e is IOException||e is InvalidDataException||e is ArgumentException||e is UnauthorizedAccessException){
                    // Quarantine a damaged copy by skipping it; never rewrite it on startup.
                }
            }
            return result;
        }
        static List<WordPack> Merged(List<WordPack> current,WordPack incoming){
            int same=-1,total=incoming.scenes.Length;
            for(int i=0;i<current.Count;i++){
                var p=current[i];
                if(p.hash==incoming.hash)throw new InvalidDataException(p.builtin?"已经收录在内置言叶中。":"这份对话包已经导入过了。");
                if(p.id==incoming.id){
                    if(p.builtin||new Version(incoming.version).CompareTo(new Version(p.version))<=0)
                        throw new InvalidDataException("同编号的版本需要高于 "+p.version+"。");
                    same=i;incoming.enabled=p.enabled;
                }else if(!p.builtin)total+=p.scenes.Length;
            }
            if(same<0&&current.Count-1>=MaxInstalled)throw new InvalidDataException("已达到 32 个外部包。");
            if(total>MaxTotal)throw new InvalidDataException("外部言叶合计最多 24000 篇。");
            var next=new List<WordPack>(current);
            // The reader jumps to the last page after a successful import, even for an update.
            if(same>=0)next.RemoveAt(same);
            next.Add(incoming);
            return next;
        }
        internal static List<WordPack> Install(string folder,List<WordPack> current,WordPack pack){
            var next=Merged(current,pack);
            var json=JsonUtility.ToJson(pack);
            if(Encoding.UTF8.GetByteCount(json)>WordPackCodec.MaxBytes)
                throw new InvalidDataException("整理后文件超过 16 MB，请分成小包。");
            Directory.CreateDirectory(folder);
            string path=FileFor(folder,pack),backup=path+".previous",stage=path+".staging";
            try{
                File.WriteAllText(stage,json,new UTF8Encoding(false));
                if(File.Exists(path)){
                    File.Delete(backup);
                    File.Move(path,backup);
                }
                try{File.Move(stage,path);}
                catch{
                    if(File.Exists(backup)&&!File.Exists(path))File.Move(backup,path);
                    throw;
                }
                TryDelete(backup);
                return next;
            }finally{TryDelete(stage);}
        }
    }
}
