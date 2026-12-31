using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    public partial class CompanionUI {
        static readonly int[][] topicSets={
            new[]{0,1,2,5,6,7},new[]{3,4,9,10,11,14},new[]{8,12,13,15},new[]{16,17,18,19}
        };
        readonly Text[] topicTabs=new Text[4];
        int topicSet;
        int TopicSetCount=>Pages>16?4:3;
        public int TopicSection=>topicSet;
        void BuildIndex(){
            indexTray=Tray("Topic index",404);
            Shape(RectOf(indexTray,"Bloom",-287,153,41,41),"D5607D",0,"flower");
            Label(indexTray,"想聊点什么？",-127,154,252,56,28,"9C3958");
            Pill(indexTray,"收起",241,154,134,58,()=>Panel(0),"A83F69","FFFFFF");
            for(int i=0;i<topicTabs.Length;i++){
                int n=i;
                topicTabs[i]=Pill(indexTray,new[]{"常聊","玩乐","心愿和故事","在这里"}[i],0,82,142,54,()=>ShowTopics(n),size:23);
            }
            indexLabels=new Text[titles.Length];
            for(int i=0;i<indexLabels.Length;i++){
                int n=i;
                indexLabels[i]=Pill(indexTray,Topic(i),0,0,193,58,()=>GoPage(n),"F7EAE3",ink);
            }
            Shape(RectOf(indexTray,"Rule",0,-106,590,2),"F5DED4",1);
            SwipePages(indexTray,d=>ShowTopics(Cycle(topicSet,d,TopicSetCount)));
        }
        void OpenTopics(){
            int sectionId=0;
            for(int i=0;i<TopicSetCount;i++)
                if(System.Array.IndexOf(topicSets[i],page)>=0)sectionId=i;
            ShowTopics(sectionId);
        }
        void ShowTopics(int group){
            topicSet=Mathf.Clamp(group,0,TopicSetCount-1);
            float w=622f/TopicSetCount;
            for(int i=0;i<topicTabs.Length;i++){
                var tab=topicTabs[i];
                var box=(RectTransform)tab.transform.parent;
                box.gameObject.SetActive(i<TopicSetCount);
                box.anchoredPosition=new Vector2((i-(TopicSetCount-1)*.5f)*w,82);
                box.sizeDelta=new Vector2(w-9,54);
                tab.rectTransform.sizeDelta=new Vector2(w-18,52);
                if(i==3)tab.text=Studio.Lake?"湖畔四季":"浴室日常";
                MarkTab(tab,i==topicSet);
            }
            foreach(var t in indexLabels)t.transform.parent.gameObject.SetActive(false);
            var options=topicSets[topicSet];
            int cols=options.Length/2;
            w=622f/cols;
            for(int j=0;j<options.Length;j++){
                int index=options[j];
                var label=indexLabels[index];label.text=Topic(index);
                var box=(RectTransform)label.transform.parent;
                box.gameObject.SetActive(index<Pages);
                box.anchoredPosition=new Vector2((j%cols-(cols-1)*.5f)*w,11-j/cols*68);
                box.sizeDelta=new Vector2(w-12,58);
                label.rectTransform.sizeDelta=new Vector2(w-24,55);
                label.color=C(index==page?"92244F":ink);
                box.GetComponent<PetalGraphic>().color=C(index==page?"F8CFDB":"F7EFE7");
            }
        }
    }
}
