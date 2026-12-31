using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace PinkCompanion {
    [Serializable] public sealed class WordChoice {
        public string id,label,next;
        public string[] lines;
        [NonSerialized] public string Text,NextKey;
    }
    [Serializable] public sealed class WordPresentation {
        public string mood,action;
        public bool keepCurrentPose;
    }
    [Serializable] public sealed class WordScene {
        public string id,title,category,place,season,state,style;
        public string[] lines;
        public WordChoice[] choices;
        public WordPresentation presentation;
        [NonSerialized] public string Key,Text,PackId;
        [NonSerialized] public bool KeepPose;
        [NonSerialized] public CompanionExpression Mood;
        [NonSerialized] public CompanionAction Action;
    }
    [Serializable] public sealed class WordPack {
        public string packId,name,version,format;
        public WordScene[] scenes;
        [NonSerialized] public string id;
        [NonSerialized] public bool builtin,enabled;
        [NonSerialized] internal string hash;
    }

    // Only plain data lives here: no Unity objects, commands, file paths or save changes from a pack.
    internal static class WordPackCodec {
        internal const int MaxBytes=16*1024*1024, MaxScenes=12000;
        const string Format="pink.scene-choices.v1", Notes="pink.notes.v1";
        static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
        static readonly string[] Seasons={"春","夏","秋","冬","不限"};

        static void Need(bool condition,string message){
            if(!condition)throw new InvalidDataException(message);
        }
        static string Hash(string text){
            using var digest=SHA256.Create();
            return BitConverter.ToString(digest.ComputeHash(Utf8.GetBytes(text))).Replace("-","").ToLowerInvariant();
        }

        // Count complete Unicode scalar values. Reject invalid pairs, hidden line breaks and rich text.
        static string Field(string value,string field,int limit,string fallback=null){
            if(string.IsNullOrEmpty(value))value=fallback;
            Need(!string.IsNullOrWhiteSpace(value),field+"不能为空。");
            value=value.Trim();
            int count=0;
            for(int i=0;i<value.Length;i++){
                var c=value[i];
                if(char.IsSurrogatePair(value,i))i++;
                else if(char.IsSurrogate(c)||char.IsControl(c)||char.GetUnicodeCategory(c)==UnicodeCategory.Format
                    ||c=='<'||c=='>'||c=='\u2028'||c=='\u2029'||c=='\uFFFD')
                    throw new InvalidDataException(field+"有无法显示的字符。");
                if(++count>limit)throw new InvalidDataException($"{field}最多 {limit} 字。");
            }
            return value;
        }
        static string Id(string raw,string field){
            var value=Field(raw,field,64);
            foreach(char c in value){
                if((c>='0'&&c<='9')||(c>='a'&&c<='z')||(c>='A'&&c<='Z')||c=='-'||c=='_')continue;
                throw new InvalidDataException(field+"只允许英文、数字、短横线和下划线。");
            }
            return value;
        }
        static string Lines(string[] lines){
            Need(lines!=null&&lines.Length>=1&&lines.Length<=3,"台词请写成 1～3 行。");
            for(int i=0;i<lines.Length;i++)lines[i]=Field(lines[i],"台词",lines.Length>1?22:60);
            if(lines.Length>1)Field(string.Concat(lines),"整句",60);
            return string.Join("\n",lines);
        }
        static void Scene(WordScene s,bool note,HashSet<string> ids){
            Need(s!=null,"空白篇目。");
            s.id=Id(s.id,"篇目编号");
            Need(ids.Add(s.id),"编号重复。");
            s.title=Field(s.title,"标题",16);
            s.place=Field(s.place,"地点",20,"不限");
            s.state=Field(s.state,"状态",20,"平常");
            s.season=Field(s.season,"季节",4,"不限");
            Need(Array.IndexOf(Seasons,s.season)>=0,"季节应为春、夏、秋、冬或不限。");
            s.category=Field(s.category,"分类",8,note?"诗笺":"日常");
            s.style=Field(s.style,"语气",12,note?"短句":"口语");
            s.Text=Lines(s.lines);
            if(note)s.choices=Array.Empty<WordChoice>();
            else{
                Need(s.choices!=null&&s.choices.Length==3,"每篇需有三个选项。");
                var labels=new HashSet<string>(StringComparer.Ordinal);
                for(int i=0;i<3;i++){
                    var c=s.choices[i];
                    Need(c!=null,"选项不能为空。");
                    c.id=Id(string.IsNullOrEmpty(c.id)?s.id+"_"+(char)('a'+i):c.id,"选项编号");
                    c.next=string.IsNullOrEmpty(c.next)?"":Id(c.next,"下一篇编号");
                    Need(ids.Add(c.id),"选项编号重复。");
                    c.label=Field(c.label,"按钮",8);
                    Need(labels.Add(c.label),"同篇选项请使用不同文字。");
                    c.Text=Lines(c.lines);
                }
            }
            // Unrecognized names and numeric enum values must never trigger a command or walking.
            var p=s.presentation??new WordPresentation();
            if(!Enum.TryParse(p.mood,true,out s.Mood)||!Enum.IsDefined(typeof(CompanionExpression),s.Mood)
                ||!string.Equals(p.mood,s.Mood.ToString(),StringComparison.OrdinalIgnoreCase))
                s.Mood=CompanionExpression.Neutral;
            if(!Enum.TryParse(p.action,true,out s.Action)||!Enum.IsDefined(typeof(CompanionAction),s.Action)
                ||!string.Equals(p.action,s.Action.ToString(),StringComparison.OrdinalIgnoreCase)
                ||s.Action==CompanionAction.Walk||s.category=="健康"||p.keepCurrentPose)
                s.Action=CompanionAction.None;
            s.KeepPose=s.Action==CompanionAction.None;
            p.mood=s.Mood.ToString();p.action=s.Action.ToString();p.keepCurrentPose=s.KeepPose;
            s.presentation=p;
        }

        // Bound the shape before handing external text to the engine's object deserializer.
        static T Decode<T>(string text) where T:class {
            int depth=0,objects=0;bool quoted=false;
            for(int i=0;i<text.Length;i++){
                char c=text[i];
                if(quoted&&c=='\\'){i++;continue;}
                if(c=='"'){quoted=!quoted;continue;}
                if(quoted)continue;
                if(c=='{'||c=='['){
                    Need(++depth<=8&&++objects<=MaxScenes*12+8,"文件层级过深或内容过多。");
                }else if(c=='}'||c==']')Need(--depth>=0,"括号不匹配。");
                else if(depth==0&&!char.IsWhiteSpace(c))throw new InvalidDataException("JSON 格式不正确。");
            }
            Need(depth==0&&!quoted&&objects>0,"JSON 不完整。");
            try{return JsonUtility.FromJson<T>(text);}
            catch(ArgumentException){throw new InvalidDataException("JSON 格式不正确。");}
        }

        static WordPack Rows(string text,bool note){
            var scenes=new List<WordScene>();
            var notes=note?new HashSet<string>(StringComparer.Ordinal):null;
            using var reader=new StringReader(text);
            string line;
            for(int n=1;(line=reader.ReadLine())!=null;n++){
                if(string.IsNullOrWhiteSpace(line))continue;
                Need(scenes.Count<MaxScenes,"每包最多 12000 篇。");
                Need(line.Length<=(note?256:32768),$"第 {n} 行太长。");
                if(note){
                    line=line.Trim();
                    if(!notes.Add(line))continue;
                    scenes.Add(new WordScene{id="line_"+(scenes.Count+1),title="短句 "+(scenes.Count+1),lines=new[]{line}});
                }else{
                    try{scenes.Add(Decode<WordScene>(line));}
                    catch(InvalidDataException e){throw new InvalidDataException($"第 {n} 行，{e.Message}");}
                }
            }
            return new WordPack{format=note?Notes:Format,scenes=scenes.ToArray()};
        }
        internal static WordPack Parse(string text,string fileName,bool builtin=false,bool saved=false){
            Need(!string.IsNullOrWhiteSpace(text),"文件是空的。");
            if(text[0]=='\uFEFF')text=text.Substring(1);
            string leaf=Path.GetFileName(fileName);
            string ext=leaf.EndsWith(".jsonl.gz",StringComparison.OrdinalIgnoreCase)?".jsonl.gz":Path.GetExtension(leaf).ToLowerInvariant();
            WordPack p;
            switch(ext){
                case ".json":p=Decode<WordPack>(text);break;
                case ".jsonl.gz":case ".jsonl":p=Rows(text,false);break;
                case ".txt":p=Rows(text,true);break;
                default:throw new InvalidDataException("请选择 JSON、JSONL、JSONL.GZ 或 TXT 文件。");
            }
            Need(p!=null&&p.scenes!=null&&p.scenes.Length>0&&p.scenes.Length<=MaxScenes,"请提供 1～12000 篇对话。");
            bool note=p.format==Notes&&(saved||ext==".txt");
            if(string.IsNullOrEmpty(p.format))p.format=Format;
            Need(note||p.format==Format,"暂不支持这个对话包格式。");
            p.version=Field(p.version,"版本",24,"1.0.0");
            Need(Version.TryParse(p.version,out var version)&&version.ToString()==p.version,"版本请使用 1.0.0 这样的数字格式。");
            string baseName=leaf.Substring(0,leaf.Length-ext.Length);
            if(baseName.Length>18)baseName=baseName.Substring(0,char.IsHighSurrogate(baseName[17])?17:18)+"…";
            if(builtin)p.name="言叶初集";
            p.name=Field(p.name,"包名",20,string.IsNullOrWhiteSpace(baseName)?"新言叶":baseName);
            var ids=new HashSet<string>(StringComparer.Ordinal);
            for(int i=0;i<p.scenes.Length;i++){
                try{Scene(p.scenes[i],note,ids);}
                catch(InvalidDataException e){throw new InvalidDataException($"第 {i+1} 篇，{e.Message}");}
            }
            // Canonical scene data deduplicates exports in the four supported file formats.
            p.hash=Hash(JsonUtility.ToJson(new WordPack{scenes=p.scenes}));
            p.builtin=builtin;p.enabled=true;
            p.id=builtin?"first":string.IsNullOrEmpty(p.packId)?"auto_"+p.hash.Substring(0,24):Id(p.packId,"包编号").ToLowerInvariant();
            Need(builtin||p.id!="first","请勿使用内置包的编号。");
            p.packId=p.id;
            ids.Clear();
            foreach(var s in p.scenes){
                s.PackId=p.id;s.Key=p.id+"/"+s.id;
                ids.Add(s.id);
            }
            foreach(var s in p.scenes)foreach(var c in s.choices){
                if(c.next.Length>0&&!ids.Contains(c.next))
                    throw new InvalidDataException("篇目 "+s.id+" 的后续对话不存在。");
                c.NextKey=c.next.Length>0?p.id+"/"+c.next:"";
            }
            return p;
        }
        internal static WordPack Read(string path,string displayName,bool saved=false){
            bool gzip=displayName.EndsWith(".jsonl.gz",StringComparison.OrdinalIgnoreCase);
            using var file=File.OpenRead(path);
            Need(file.Length<=MaxBytes,"文件不能大于 16 MB。");
            using var unzipped=gzip?new GZipStream(file,CompressionMode.Decompress,true):null;
            using var bytes=new MemoryStream();
            var buffer=new byte[32768];int got;
            Stream src=gzip?(Stream)unzipped:file;
            while((got=src.Read(buffer,0,buffer.Length))>0){
                Need(bytes.Length+got<=MaxBytes,"解压后不能超过 16 MB。");
                bytes.Write(buffer,0,got);
            }
            if(gzip){
                Need(file.Length>=18,"压缩文件不完整。");
                file.Seek(-4,SeekOrigin.End);
                using var tail=new BinaryReader(file,Encoding.UTF8,true);
                Need(tail.ReadUInt32()==bytes.Length,"压缩文件已损坏。");
            }
            try{return Parse(Utf8.GetString(bytes.GetBuffer(),0,(int)bytes.Length),displayName,false,saved);}
            catch(DecoderFallbackException){throw new InvalidDataException("请将文件保存为 UTF-8。");}
        }
    }
}
