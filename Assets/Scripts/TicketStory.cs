using UnityEngine;

namespace PinkCompanion {
    public partial class CompanionUI {
        string Destination=>Notebook.terminal==0?"海边":"我们家";
        string TicketStamp=>Notebook.stamp==0?"一朵小花":"一颗星星";
        int TicketMode=>Notebook.ticketStep is 1 or 2?6+3*Notebook.terminal+(Notebook.ticketStep==1?0:1+Notebook.stamp):4;
        WordScene SeatStory(){
            if(!SeatedNow||CareSeconds>0||care.episode!=CareEvent.None||Traveling)return null;
            int step=Notebook.ticketStep;
            if(step==1?!SeatAtDesk:!SittingTogether||step>2)return null;
            var s=new WordScene{
                Key="#ticket/"+step,category="约定",state="平常",place=rooms[Studio.RoomId],season="不限",
                style="一张车票  ·  "+(step+1)+" / 3",KeepPose=true,Mood=CompanionExpression.Curious
            };
            WordChoice Pick(string text,string reply)=>new WordChoice{label=text,Text=reply};
            switch(step){
                case 0:
                    s.title="沙发靠窗那一排";
                    s.Text="你往里坐一点。好啦，沙发现在是一节车厢。等我画两张票，咱们坐到哪一站？";
                    s.choices=new[]{
                        Pick("去海边","那我要靠窗。待会儿去卧室开电脑，我来画海，你来盖章。"),
                        Pick("就叫我们家","才坐下就到站啦？那我画一扇亮着灯的窗。待会儿来卧室的电脑旁帮我盖章吧。"),
                        Pick("先坐一会儿","好，车还没发。你可以靠着我打个盹儿。")};break;
                case 1:
                    s.title="画板上的终点站";
                    s.Text=(Notebook.terminal==0?"你看，我给海面加了点儿金色。":"窗子里的黄光，像不像咱们的台灯？")+"两张票还缺一个章。你挑吧。";
                    s.choices=new[]{
                        Pick("盖一朵花","好，花瓣有点歪。下次咱们回沙发上检票，认准这朵歪歪的小花。"),
                        Pick("盖一颗星","这颗星星有一角跑到票外面去了。先别剪，回沙发上检票的时候有用。"),
                        Pick("让我再看看","我给你留着这块空白。等你想好了，咱们再盖。")};break;
                default:
                    s.title="请出示车票";
                    s.Text="终点站是「"+Destination+"」，票角有"+TicketStamp+"。"+(Notebook.stamp==0?"两张花瓣歪得一模一样。":"看，把票并起来，星星就完整了。")+"到站啦，票根怎么办？";
                    s.choices=new[]{
                        Pick("夹进书里","我挑了还没读到的那一页。哪天翻到它，我们就再坐一趟。"),
                        Pick("一人一张","这张给你。下次碰面的时候，记得拿出来对暗号。"),
                        Pick("再坐一站","那就先不下车。把脚收上来，下一站叫再待五分钟。")};break;
            }
            return s;
        }
        void AnswerTicket(WordScene s,int answer){
            int step=Notebook.ticketStep;
            if(s.Key!="#ticket/"+step||SeatStory()==null)return;
            bool later=answer==2&&step<2;
            if(!later){
                if(step==0)Notebook.terminal=answer;
                if(step==1)Notebook.stamp=answer;
                Notebook.ticketStep++;
                if(step==2)WriteDiary("沙发列车 · "+Destination,"我们把沙发当成一节车厢，画了两张去「"+Destination+"」的票。票上有"+TicketStamp+"。你说「"+s.choices[answer].label+"」。"+s.choices[answer].Text);
                if(SeatAtDesk){
                    stationGame=false;TickStation(elapsedDay);
                    activityText.text="盖好了，回沙发上检票吧。";
                }else if(SeatAtTV)activityText.text=step==0?"过会儿去卧室把票画出来吧。":"两张车票，咱们一人一张。";
                CommitLeaves();
            }
            FinishLine(s,s.choices[answer].label,s.choices[answer].Text);
            wordScene=null;deck.Remove(s);
            wordStatus.text=later?"下次坐下聊天，还可以继续。":step==0?"下一站  ·  卧室的台式电脑":step==1?"下一站  ·  客厅沙发":"这一趟旅行，写进日记了。";
            Option(0,SeatAtDesk?"看看画板":"坐一会儿",CloseWords,true);
            Option(1,"聊点别的",()=>TurnWord(0));Option(2,"收藏",SaveLeaf);
        }
    }
}
