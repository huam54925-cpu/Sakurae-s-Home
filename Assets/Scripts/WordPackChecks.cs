#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace PinkCompanion.EditorTools {
    public static class WordPackChecks {
        static void Need(bool ok,string context){
            if(!ok)throw new InvalidOperationException("Word packs: "+context);
        }
        static void Reject(Action input,string context){
            try{input();}catch(InvalidDataException){return;}
            throw new InvalidOperationException("Accepted invalid "+context);
        }
        const string A="{\"id\":\"leaf\",\"title\":\"灯影\",\"lines\":[\"灯光漫下来\",\"落在你的书页上\"],"+
            "\"choices\":[{\"label\":\"读下去\",\"lines\":[\"好。\"],\"next\":\"book\"},{\"label\":\"等等\",\"lines\":[\"怎么啦？\"]},"+
            "{\"label\":\"我来念\",\"lines\":[\"那我听着。\"]}],\"presentation\":{\"mood\":\"Smile\",\"action\":\"Walk\"}}";
        const string B="{\"id\":\"book\",\"title\":\"书里的花\",\"lines\":[\"这是花瓣？\"],"+
            "\"choices\":[{\"label\":\"回去\",\"lines\":[\"等一等。\"],\"next\":\"leaf\"},{\"label\":\"是呀\",\"lines\":[\"好软呀。\"]},"+
            "{\"label\":\"在猜吗\",\"lines\":[\"嗯。\"]}],\"presentation\":{\"mood\":\"Magic\",\"action\":\"Nod\"}}";
        const string FileName="words.json";
        const string Pack="{\"packId\":\"lamp\",\"version\":\"1.0.0\",\"scenes\":["+A+","+B+"]}";

        public static void CheckExternal(string path){
            var incoming=WordPackCodec.Read(path,"pack.json");
            var keys=new HashSet<string>();
            int lines=0,links=0;
            foreach(var s in incoming.scenes){keys.Add(s.Key);lines+=1+s.choices.Length;}
            foreach(var s in incoming.scenes)foreach(var c in s.choices){
                if(string.IsNullOrEmpty(c.NextKey))continue;
                Need(keys.Contains(c.NextKey),"continuation "+c.NextKey);
                links++;
            }
            Debug.Log($"EveningTest external dialogue {incoming.id} scenes={keys.Count} lines={lines} links={links} PASS");
        }
        public static void Run(){
            string text=Resources.Load<TextAsset>("Words/First").text;
            var first=WordPackCodec.Parse(text,FileName,true);
            Need(first.builtin&&first.scenes.Length==24&&first.scenes[0].Key=="first/xf01","starter");
            var second=WordPackCodec.Parse(Pack,FileName);
            var a=second.scenes[0];var b=second.scenes[1];
            Need(a.choices[0].NextKey==b.Key&&b.choices[0].NextKey==a.Key&&a.choices[1].NextKey=="","next, cycle, leaf");
            Need(a.Text=="灯光漫下来\n落在你的书页上"&&a.KeepPose&&a.Mood==CompanionExpression.Smile,"lines and pose");
            Need(b.Action==CompanionAction.Nod&&b.Mood==CompanionExpression.Neutral,"presentation allowlist");
            var row=WordPackCodec.Parse("\uFEFF"+A+"\n\n"+B,"word.jsonl");
            Need(row.hash==second.hash,"jsonl canonical");
            var note=WordPackCodec.Parse("春天\n春天\n夏日","清凉.txt");
            Need(note.scenes.Length==2&&note.scenes[1].choices.Length==0,"txt");
            Reject(()=>WordPackCodec.Parse(Pack.Replace("lamp","../upper"),FileName),"path id");
            Reject(()=>WordPackCodec.Parse(Pack.Replace("\"book\"","\"leaf\""),FileName),"duplicate id");
            Reject(()=>WordPackCodec.Parse(A,"test.jsonl"),"dangling next");
            Reject(()=>WordPackCodec.Parse(Pack.Replace("等等","读下去"),FileName),"duplicate choice");
            Reject(()=>WordPackCodec.Parse(Pack.Replace("1.0.0","invalid"),FileName),"version");
            Reject(()=>WordPackCodec.Parse(Pack.Replace("等等","<b>等</b>"),FileName),"markup");
            Reject(()=>WordPackCodec.Parse(Pack.Replace("等等",new string('长',9)),FileName),"long button");
            Reject(()=>WordPackCodec.Parse("{\"scenes\":[{\"id\":\"start\",\"title\":\"好\",\"lines\":[\"好\"],\"choices\":[]}]}",FileName),"missing options");
            Reject(()=>WordPackCodec.Parse("\ud800","test.txt"),"invalid surrogate");
            Reject(()=>WordPackCodec.Parse(new string('风',61),"test.txt"),"long text");
            Reject(()=>WordPackCodec.Parse("[]","test.exe"),"wrong extension");
            string folder=Path.Combine(Application.temporaryCachePath,"word-check-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try{
                var file=Path.Combine(folder,"test.jsonl.gz");
                using(var f=File.Create(file))using(var gz=new GZipStream(f,CompressionMode.Compress))
                using(var writer=new StreamWriter(gz,new UTF8Encoding(false)))writer.Write(A+"\n"+B);
                Need(WordPackCodec.Read(file,"test.jsonl.gz").hash==row.hash,"gzip");
                File.WriteAllBytes(file,new byte[]{255,255});
                Reject(()=>WordPackCodec.Read(file,"test.txt"),"UTF-8");
                var packs=new List<WordPack>{first};
                Reject(()=>WordPackStore.Install(folder,packs,WordPackCodec.Parse(text,"任意名字.json")),"built-in duplicate");
                packs=WordPackStore.Install(folder,packs,second);
                Reject(()=>WordPackStore.Install(folder,packs,row),"jsonl duplicate");
                WordPackStore.Switch(folder,second,false);
                var next=WordPackCodec.Parse(Pack.Replace("1.0.0","1.0.1").Replace("灯影","暖灯"),FileName);
                packs=WordPackStore.Install(folder,packs,next);
                Need(packs.Count==2&&!next.enabled,"update preserves disabled");
                Reject(()=>WordPackStore.Install(folder,packs,second),"rollback");
                var main=Path.Combine(folder,"pack_lamp.json");
                File.Move(main,main+".previous");
                packs=WordPackStore.Load(folder,first);
                Need(packs.Count==2&&packs[1].version=="1.0.1"&&!packs[1].enabled,"recover interrupted update");
                WordPackStore.Switch(folder,packs[1],true);
                Need(WordPackStore.Load(folder,first)[1].enabled,"toggle restored");
                packs=WordPackStore.Install(folder,packs,note);
                Need(WordPackStore.Load(folder,first).Count==3,"txt persistence");
                WordPackStore.Remove(folder,note);
                WordPackStore.Remove(folder,next);
                Need(WordPackStore.Load(folder,first).Count==1,"delete");
            }finally{
                foreach(string f in Directory.GetFiles(folder))File.Delete(f);
                Directory.Delete(folder);
            }
            Debug.Log("CHECK Words: built-in 24 + 72, linked choices, JSON/JSONL/GZip/TXT, validation, duplicate, update, recovery and remove passed");
        }
    }
}
#endif
