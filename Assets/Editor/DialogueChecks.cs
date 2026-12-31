#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion.EditorTools {
    public static class DialogueChecks {
        static void Need(bool ok,string why){
            if(!ok)throw new InvalidOperationException("Dialogue UI: "+why);
        }
        public static void Run(CompanionUI ui,Action<int> step,Action<string> save){
            int room=ui.DialogueRoom;
            string prefix=room==1?"":"Room";
            var caption=ui.canvas.transform.Find("Safe area/Conversation/Reply").GetComponent<Text>();
            void Capture(string name,int frames){
                step(frames);save(prefix+name);
            }
            Need(ui.Pages==(room==3||room==4?20:16),"topic count");
            Need(ui.music.Current==new[]{0,0,1,1,0,3,4}[room],"room music");
            ui.GoPage(1);ui.Choose(2);Capture("DailyChat",60);
            string heard=ui.Reply;
            ui.Choose(0);Capture("Listen",70);
            ui.PreviousPage();Need(heard==ui.Reply&&ui.PendingChoices==3,"return after reply");
            ui.GoPage(1);ui.Choose(2);Need(heard!=ui.Reply,"cycle answers");
            ui.GoPage(13);
            for(int k=0;k<3&&ui.StoryVolume!=1;k++)ui.NextVolume();
            Need(ui.StoryVolume==1&&ui.music.Current==2,"first collection and story music");
            Capture("Stories",20);
            ui.NextVolume();Capture("Books2",20);
            Need(ui.Answer(0)=="借伞的猫","second collection");
            ui.Choose(0);Capture("StoryChoice",62);
            ui.Choose(0);Capture("StoryFollow",66);
            string middle=ui.Reply;
            ui.Choose(2);Capture("StoryEnd",75);
            ui.PreviousPage();Need(ui.PendingChoices==3&&ui.Reply==middle,"rewind ending");
            ui.GoPage(13);ui.NextVolume();Capture("Books3",30);
            ui.NextVolume();Need(ui.StoryVolume==1,"wrap collection");

            int count=0,storyEnds=0,lines=0;
            foreach(var raw in ui.data.options.SelectMany(DialogueLibrary.Lines)){
                var text=raw.Replace("{饮料}","热可可").Replace("{熊}","小队长");
                var wrapped=CompanionUI.WrapReply(text);
                var parts=wrapped.Split('\n');
                Need(wrapped.Replace("\n","")==text&&parts.Length<=3,"wrap "+text);
                Need(parts.All(p=>p.Length>0&&p.Length<=22&&!"，。！？；、：）」』》】”’…".Contains(p[0].ToString())),"line break "+text);
                lines++;
            }
            void Visit(int choice,int depth){
                string before=ui.Reply,prev=ui.Answer(choice);
                Need(depth<8&&!string.IsNullOrEmpty(prev),"invalid choice");
                ui.Choose(choice);ui.RevealLine();count++;
                Need(!ui.controller.Moving&&caption.text.Replace("\n","")==ui.Reply,"reply "+prev);
                var box=caption.rectTransform.rect;
                Need(caption.preferredHeight<=box.height+1&&caption.preferredWidth<=box.width+1,"overflow "+caption.text);
                bool branch=ui.PendingChoices==3;
                if(branch)for(int k=0;k<3;k++)Visit(k,depth+1);
                else if(ui.IsStoryPage)storyEnds++;
                if(depth>0||branch){
                    ui.PreviousPage();
                    if(depth>0)Need(ui.Reply==before&&ui.PendingChoices==3&&ui.Answer(choice)==prev,"history "+prev);
                }
            }
            for(int page=0;page<ui.Pages;page++){
                ui.GoPage(page);
                int volumes=ui.IsStoryPage?3:1;
                for(int v=1;v<=volumes;v++){
                    for(int j=0;j<3;j++)Visit(j,0);
                    if(ui.IsStoryPage)ui.NextVolume();
                }
            }
            int expected=ui.data.options.Count(r=>r.action!=CompanionAction.Walk&&(r.room==0||r.room==room));
            Need(count==expected&&storyEnds==81,"traversal "+count+" "+storyEnds);
            ui.GoPage(0);
            Debug.Log($"CHECK dialogue UI room={room} clicks={count} storyEnds={storyEnds} lines={lines} return+wrap passed");
        }
    }
}
#endif
