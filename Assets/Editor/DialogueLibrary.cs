#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PinkCompanion.EditorTools {
    // Text is edited in one place. Only the compiled preset goes into the player.
    public static class DialogueLibrary {
        const string Folder="Assets/Editor/Dialogue/";
        static readonly string[] files={"Everyday","FollowUps","Stories","BathTalk","Lakeside"};
#pragma warning disable CS0649
        [Serializable] class Source {public Row[] entries;}
        [Serializable] class Row {
            public string title,reply,group,opens,action,mood,icon,greeting;
            public string[] more,bedroom;
            public int room,shelf;
            public float duration;
            public DialogueOption Build(){
                if(!Enum.TryParse<CompanionAction>(action,out var act)||!Enum.TryParse<CompanionExpression>(mood,out var exp))
                    throw new InvalidDataException("Unknown dialogue animation "+title);
                return new DialogueOption(title,reply,act,exp,icon,duration>0?duration:2.35f,opens??"",group??"",room){
                    shelf=shelf,alternatives=more??Array.Empty<string>(),bedroomReplies=bedroom??Array.Empty<string>(),nextGreeting=greeting??""
                };
            }
        }
#pragma warning restore CS0649

        [MenuItem("Tools/PinkCompanion/Refresh dialogue")]
        public static void Rebuild(){
            var preset=AssetDatabase.LoadAssetAtPath<DialogueData>("Assets/Data/DefaultDialoguePreset.asset");
            Sync(preset,true);AssetDatabase.SaveAssets();
        }
        public static void Sync(DialogueData preset,bool force=false){
            var sources=files.Select(f=>File.ReadAllText(Folder+f+".json")).ToArray();
            string stamp=Hash128.Compute(string.Join("\n",sources)).ToString();
            if(force||preset.sourceStamp!=stamp||preset.options==null){
                var entries=sources.SelectMany(s=>JsonUtility.FromJson<Source>(s).entries).Select(r=>r.Build()).ToList();
                Check(entries);
                preset.options=entries;preset.sourceStamp=stamp;EditorUtility.SetDirty(preset);
            }else Check(preset.options);
        }
        static void Need(bool valid,string reason){
            if(!valid)throw new InvalidDataException("Dialogue: "+reason);
        }
        public static IEnumerable<string> Lines(DialogueOption it){
            yield return it.replyText;
            foreach(var line in it.alternatives)yield return line;
            foreach(var line in it.bedroomReplies)yield return line;
            if(!string.IsNullOrEmpty(it.nextGreeting))yield return it.nextGreeting;
        }
        public static void Check(List<DialogueOption> all){
            foreach(var e in all){
                Need(!string.IsNullOrWhiteSpace(e.buttonLabel)&&e.room>=0&&e.room<=6,"bad choice "+e.buttonLabel);
                foreach(string line in Lines(e)){
                    Need(!string.IsNullOrWhiteSpace(line)&&!line.Replace("{熊}","").Replace("{饮料}","").Contains("{"),"bad reply "+e.buttonLabel);
                }
            }
            for(int room=1;room<=6;room++){
                var pool=all.Where(e=>e.room==0||e.room==room).ToList();
                Need(pool.Count(x=>x.action==CompanionAction.Walk)==2,"walk controls");
                pool.RemoveAll(e=>e.action==CompanionAction.Walk);
                var roots=pool.Where(e=>string.IsNullOrEmpty(e.group)).ToList();
                var pages=roots.Where(e=>e.shelf<=1).ToList();
                Need(pages.Count==(room==3||room==4?60:48)&&pages.Skip(39).Take(3).All(e=>e.shelf==1),"topic count and story order");
                var stories=roots.Where(e=>e.shelf>0).ToList();
                for(int shelf=1;shelf<=stories.Count/3;shelf++)Need(stories.Count(e=>e.shelf==shelf)==3,"story collection "+shelf);
                var visited=new HashSet<DialogueOption>();
                int endings=0;
                void Visit(DialogueOption node,bool story){
                    Need(visited.Add(node),"repeated path or cycle at "+node.buttonLabel);
                    if(string.IsNullOrEmpty(node.opens)){if(story)endings++;return;}
                    var children=pool.Where(e=>e.group==node.opens&&e.room==node.room).ToList();
                    Need(children.Count==3&&children.Select(e=>e.buttonLabel).Distinct().Count()==3,"invalid branch "+node.opens);
                    foreach(var child in children)Visit(child,story);
                }
                foreach(var r in roots)Visit(r,r.shelf>0);
                Need(endings==81,"expected 81 story endings");
                Need(visited.Count==pool.Count,"unreachable choices in room "+room);
                Debug.Log($"CHECK dialogue room {room} reachable={visited.Count} stories={stories.Count} endings={endings}");
            }
            Debug.Log($"CHECK library {all.Count} entries, {all.Sum(e=>e.alternatives.Length)} alternate replies, {all.Sum(e=>e.bedroomReplies.Length)} room replies");
        }
    }
}
#endif
