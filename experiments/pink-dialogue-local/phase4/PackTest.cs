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
    // Optional regression test against local pre-review copies, in a new, isolated store.
    static void Upgrade(WordPack first, string third, string before, string after){
        var root = Path.GetFullPath(Path.Combine("stores", Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(root);
        var packs=WordPackStore.Load(root,first);
        var baseline=WordPackCodec.Read(third,"phase3.json");
        var old=WordPackCodec.Read(before,Path.GetFileName(before));
        var current=WordPackCodec.Read(after,Path.GetFileName(after));
        Require(old.id==current.id && old.version=="0.1.0" && current.version=="0.1.1","upgrade id/version");
        packs=WordPackStore.Install(root,packs,baseline);
        packs=WordPackStore.Install(root,packs,old);
        WordPackStore.Switch(root,old,false);
        packs=WordPackStore.Load(root,first);
        bool identical=old.hash==current.hash;
        Require(identical==(old.id=="pink_gemma_phase4_04"),"unexpected unchanged batch");
        if(identical){
            try{
                WordPackStore.Install(root,packs,current);
                throw new Exception("unchanged copy accepted");
            }catch(InvalidDataException){}
        }else{
            packs=WordPackStore.Install(root,packs,current);
            try{
                WordPackStore.Install(root,packs,WordPackCodec.Read(before,Path.GetFileName(before)));
                throw new Exception("downgrade accepted");
            }catch(InvalidDataException){}
        }
        packs=WordPackStore.Load(root,first);
        var result=packs.Single(x=>x.id==current.id);
        Require(packs.Count==3 && !result.enabled && result.hash==current.hash &&
                result.version==(identical?old.version:current.version),"upgrade state");
        Require(packs.Single(x=>x.id==baseline.id).hash==baseline.hash,"changed phase3");
        WordPackStore.Remove(root,result);
        WordPackStore.Remove(root,baseline);
        Require(WordPackStore.Load(root,first).Count==1,"cleanup");
        Directory.Delete(root);
        Console.WriteLine($"PASS {current.id} {(identical?"same-scenes-skipped":"upgrade/downgrade-blocked")} disabled-kept phase3-unchanged");
    }
    static void Main(string[] args) {
        WordPackChecks.Run();
        if(args.Length==0)return;
        var first=WordPackCodec.Parse(File.ReadAllText("First.json"),"First.json",true);
        if(args[0]=="--upgrade"){
            Require(args.Length==14,"expected phase3 and two sets of six files");
            for(int i=0;i<6;i++) Upgrade(first,args[1],args[i+2],args[i+8]);
            return;
        }
        RunGroup(first,args[0],new[]{args[1]},125);
        RunGroup(first,args[0],args.Skip(2).ToArray(),25);
    }
}
