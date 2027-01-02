using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using PinkCompanion;
using PinkCompanion.EditorTools;

internal static class PackTest {
    static void Require(bool ok, string message){
        if (!ok) throw new Exception(message);
    }
    static void RunGroup(WordPack first, string baseline, string[] files, int perFile){
        var folder = Path.GetFullPath(Path.Combine("stores", Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(folder);
        var packs = WordPackStore.Load(folder, first);
        var original = WordPackCodec.Read(baseline, "baseline.json");
        Require(original.version == "1.0.1", "baseline");
        packs = WordPackStore.Install(folder,packs,original);
        var ids = new HashSet<string>();
        var installed = new List<WordPack>();
        foreach (var file in files) {
            WordPackChecks.CheckExternal(file);
            var pack = WordPackCodec.Read(file,Path.GetFileName(file));
            Require(pack.scenes.Length == perFile && pack.id != original.id, "identity or size");
            foreach (var scene in pack.scenes) {
                Require(ids.Add(scene.id) && scene.choices.Length == 3 && scene.KeepPose &&
                        scene.Action == CompanionAction.None && scene.lines.Length == 1,scene.id);
                foreach (var c in scene.choices) Require(String.IsNullOrEmpty(c.NextKey) && c.lines.Length==1,c.id);
            }
            packs=WordPackStore.Install(folder,packs,pack);
            WordPackStore.Switch(folder,pack,false);
            packs=WordPackStore.Load(folder,first);
            var reloaded=packs.Single(x=>x.id==pack.id);
            Require(!reloaded.enabled && reloaded.hash==pack.hash, "reload disabled");
            WordPackStore.Switch(folder,reloaded,true);
            packs=WordPackStore.Load(folder,first);
            Require(packs.Single(x=>x.id==pack.id).enabled,"reload enabled");
            try{
                WordPackStore.Install(folder,packs,WordPackCodec.Read(file,Path.GetFileName(file)));
                throw new Exception("accepted duplicate");
            }catch(InvalidDataException){}
            installed.Add(pack);
            Console.WriteLine($"PASS {pack.id} load/install/disable/reload/enable/reject-duplicate");
        }
        Require(ids.Count==perFile*files.Length && packs.Count==2+files.Length, "count");
        foreach(var pack in installed) {
            WordPackStore.Remove(folder,pack);
            Require(!WordPackStore.Load(folder,first).Any(x=>x.id==pack.id), "remove");
            var snapshot=WordPackStore.Load(folder,first);
            WordPackStore.Install(folder,snapshot,pack);
            Require(WordPackStore.Load(folder,first).Single(x=>x.id==pack.id).hash==pack.hash, "reinstall");
            WordPackStore.Remove(folder,pack);
        }
        packs=WordPackStore.Load(folder,first);
        Require(packs.Count==2 && packs.Single(x=>x.id==original.id).hash==original.hash, "baseline changed");
        WordPackStore.Remove(folder,original);
        Require(WordPackStore.Load(folder,first).Count==1,"clean store");
        Directory.Delete(folder);
        Console.WriteLine($"PASS {files.Length} files · uninstall/reinstall/uninstall · original 1.0.1 unchanged");
    }
    static void Main(string[] args) {
        WordPackChecks.Run();
        if(args.Length==0)return;
        var first=WordPackCodec.Parse(File.ReadAllText("First.json"),"First.json",true);
        RunGroup(first,args[0],new[]{args[1]},125);
        RunGroup(first,args[0],args.Skip(2).ToArray(),25);
    }
}
