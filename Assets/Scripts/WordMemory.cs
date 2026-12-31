using System;
using System.Collections.Generic;
using UnityEngine;

namespace PinkCompanion {
    public partial class CompanionUI {
        [Serializable] sealed class Leaf {
            public string title,stamp,body,key,choice;
            public int route=-1;
        }
        [Serializable] sealed class WordNotebook {
            public List<Leaf> favorites=new List<Leaf>();
            public List<Leaf> history=new List<Leaf>();
            public List<Leaf> trips=new List<Leaf>();
            public List<string> recent=new List<string>();
            public string pomNickname,lastEcho,nextPage;
            public int ticketStep,terminal,stamp;
        }
        const string LeafKey="pink.leaves.120";
        WordNotebook leaves;
        WordNotebook Notebook {
            get {
                if(leaves!=null)return leaves;
                if(saveHouse&&PlayerPrefs.HasKey(LeafKey)){
                    try{leaves=JsonUtility.FromJson<WordNotebook>(PlayerPrefs.GetString(LeafKey));}
                    catch(ArgumentException){leaves=null;}
                }
                if(leaves?.history==null||leaves.favorites==null||leaves.trips==null||leaves.recent==null)leaves=new WordNotebook();
                return leaves;
            }
        }
        void CommitLeaves(){
            if(!saveHouse||leaves==null)return;
            PlayerPrefs.SetString(LeafKey,JsonUtility.ToJson(leaves));
            PlayerPrefs.Save();
        }
        string LeafStamp(string place)=>DateTime.Now.ToString("yyyy.MM.dd  HH:mm")+"   ·   "+place;
        void RememberVisit(int route,string body){
            if(route<0||route>=tripTitles.Length||string.IsNullOrEmpty(body))return;
            var list=Notebook.trips;
            list.Insert(0,new Leaf{route=route,title=tripTitles[route],body=body,stamp=LeafStamp("旅行")});
            if(list.Count>36)list.RemoveAt(list.Count-1);
            CommitLeaves();
        }
        void RememberTalk(string title,string body,string key="",string choice="",int route=-1){
            var list=Notebook.history;
            if(list.Count>0&&list[0].body==body&&list[0].choice==choice)return;
            if(key=="first/xf22"&&choice.StartsWith("叫",StringComparison.Ordinal))Notebook.pomNickname=choice.Substring(1);
            if(key=="first/xf22"&&choice=="让它自己选")Notebook.pomNickname=null;
            list.Insert(0,new Leaf{title=title,body=body,key=key,choice=choice,route=route,
                stamp=LeafStamp(route>=0?tripTitles[route]:rooms[Studio.RoomId])});
            if(list.Count>30)list.RemoveAt(list.Count-1);
            CommitLeaves();
        }
        // Recall a particular choice only when it really occurred. Reading a follow-up
        // or viewing archived care dialogue must never start a new health event.
        bool RecallScene(out string line){
            line=null;
            var book=Notebook;
            for(int i=0;i<Mathf.Min(book.history.Count,6);i++){
                var leaf=book.history[i];
                string id=leaf.key+"/"+leaf.choice;
                if(id==book.lastEcho)continue;
                line=id switch{
                    "first/xf01/押左边"=>"你押的那滴雨，后来拐到我这边来了。",
                    "first/xf01/右边穿了跑鞋"=>"右边那滴雨跑掉了。窗台上留了两只小鞋印。",
                    "first/xf01/等它们合流"=>"那两滴雨后来碰到一起了。这下算谁赢呀？",
                    "first/xf02/让它坐中间"=>"中间的位置还留着呢。给谁？当然是抱枕呀。",
                    "first/xf04/它要去看海"=>"你说，溪里那片叶子漂到海边了没有？",
                    "first/xf13/给第一场雪"=>"写给初雪的那封信，要用一片叶子当邮票吗？",
                    "first/xf16/那就不讲"=>"刚才那一会儿，咱们都没说话。我还挺喜欢的。",
                    "first/xf21/借我半个春天"=>"借走的半个春天，你放在哪儿了？",
                    "home/verse0/口袋"=>"你写的那个口袋，要是再大一点，就装得下整个春天了。",
                    "home/verse1/车票"=>"还记得那半张车票吗？我想把另一半画给你。",
                    "home/verse2/雨"=>"我们写的那艘叶子船，今天又多了一位小乘客。",
                    "home/verse3/脚印"=>"你一提脚印，我就想起那首会走路的诗。",
                    _=>null
                };
                if(line==null)continue;
                book.lastEcho=id;CommitLeaves();return true;
            }
            if(book.trips.Count==0)return false;
            var trip=book.trips[0];
            string visit="trip/"+trip.stamp+"/"+trip.route;
            if(book.lastEcho==visit)return false;
            line=trip.route switch{
                0=>"那天在鸟居旁边，我数了好久，也没数完一根树枝上的花。",
                1=>"有时候一闭眼睛，我还能听见海边那班电车。",
                2=>"再去一次向日葵小径吧。这回换我认出你。",
                3=>"还记得那座红叶桥吗？我想看看它春天的样子。",
                4=>"那天雪地里的灯，像不像一颗一颗的橘子？",
                _=>"上回你挑的那张风景照，我还想再看一眼。"
            };
            book.lastEcho=visit;CommitLeaves();return true;
        }
        // Vary subjects and gestures within equally suitable scenes.
        static readonly string[] motifs={"花","雨","雪","灯","叶","风","月","枕","毛球"};
        static int Similarity(WordScene scene,WordScene previous){
            if(previous==null)return 0;
            int penalty=scene.style==previous.style?5:0;
            if(!scene.KeepPose&&scene.Action==previous.Action)penalty+=6;
            foreach(var m in motifs)if(scene.Text.Contains(m)&&previous.Text.Contains(m)){penalty+=9;break;}
            return penalty;
        }
        void RecentlyRead(WordScene scene){
            var recent=Notebook.recent;
            recent.Remove(scene.Key);recent.Insert(0,scene.Key);
            if(recent.Count>96)recent.RemoveAt(recent.Count-1);
        }
        int WordRoute(WordScene s)=>Array.IndexOf(tripTitles,s.place);
        bool FitsHere(WordScene s){
            if(s.Key.StartsWith("#care/",StringComparison.Ordinal))return !Traveling&&CareSeconds>0;
            int route=WordRoute(s);
            if(Traveling)return InTripStage&&route==TripRoute;
            if(route>=0||s.category=="旅行")return false;
            bool atPlace=s.place==rooms[Studio.RoomId]||(s.place switch{
                "不限" or "通用"=>true,
                "沙发"=>SittingTogether,
                "客厅" or "茶几" or "玄关" or "门厅" or "走廊"=>Studio.Level,
                "书桌"=>SeatAtDesk||Studio.Bedroom&&!SeatedNow,
                "卧室" or "书架" or "储物柜"=>Studio.Bedroom,
                "阳台" or "窗边" or "飘窗"=>Studio.RoomId==0,
                "厨房" or "餐桌"=>Studio.Kitchen,
                "洗漱台" or "卫生间门口"=>Studio.Bath,
                _=>false
            });
            if(!atPlace)return false;
            if(s.season!="不限"&&s.season[0]!=seasonNames[SeasonIndex][0])return false;
            if(s.category=="健康"){
                return s.state switch{
                    "花粉过敏"=>Allergic,
                    "暑热未开空调"=>AirMode==0&&Heat>=60,
                    "生理期已喝温水"=>Period&&Comforted,
                    "感冒待休养"=>Cold&&AirMode==2&&!Recovering,
                    "连续吃了布丁"=>TiredOfFood&&care.meal==(int)MealKind.Pudding,
                    "生理期"=>Period&&!Comforted,
                    "感冒"=>Cold,
                    "暑热"=>Heat>=60&&AirMode==0,
                    _=>false
                };
            }
            if(QuietCare&&!Comforted&&(!SeatedNow||care.episode!=CareEvent.None))return false;
            if(s.category=="毛球")return PomMode;
            // Place and category carry the context in letters3. Its state
            // describes tone, so it does not replace the activity gate.
            if(s.category=="夜间清醒生活")return AwakeEvening;
            if(s.category=="电脑与电视")return s.place=="书桌"?SeatAtDesk:SittingTogether&&TVOn;
            if(s.category=="沙发与居家陪伴")return s.place!="沙发"||SittingTogether;
            if(s.category=="连续剧情"||s.category=="共同回忆")return true;
            if(s.category=="朋友与来访")return false;
            if(s.state=="听雨")return RainAmount>.18f;
            if(s.state=="沙发抱枕")return SofaHugging||SofaPillowVisible;
            if(s.state=="听歌")return music.HasLibrary && !music.Muted&&music.Volume>.01f;
            if(s.state=="沙发"||s.state=="沙发聊天")return SittingTogether;
            if(s.state=="玩电脑"||s.state=="台式电脑")return SeatAtDesk;
            if(s.state=="看电视")return SittingTogether&&TVOn;
            if(s.state=="夜晚"||s.state=="夜间清醒")return AwakeEvening||!Observing&&Studio.Brightness<.6f;
            if(s.state=="准备睡觉")return Night||RestMode&&controller.Furniture==2;
            return s.state=="平常"||s.state=="看花"||s.state=="整理床铺"||s.state=="观察杯口"||s.category=="心情";
        }
        WordScene CurrentCareScene(){
            // These replies describe what she still needs. The existing care menu is
            // the only place this conversation can lead to an actual care action.
            string quiet=Comforted?"嗯。刚刚好，咱们先坐一会儿。":
                Period?"我先捂一会儿肚子。你在这儿就好。":
                Cold?"我把手缩回袖子里了。今天想早点睡。":
                Allergic?"我想离花远一点。你看，鼻尖还红着呢。":"我先坐一会儿，等凉风过来。";
            return new WordScene{
                id="now",Key="#care/"+care.episode,category="健康",title=Comforted?"再歇一会儿":"想请你帮个忙",
                place=rooms[Studio.RoomId],season=seasonNames[SeasonIndex].Substring(0,1),style="此刻",state="照顾",
                Text=CareRequest(),KeepPose=true,Mood=Comforted?CompanionExpression.Smile:CompanionExpression.Concern,
                choices=new[]{
                    new WordChoice{label="现在感觉呢",Text=HealthLine(0)},
                    new WordChoice{label="我坐你旁边",Text=quiet},
                    new WordChoice{label="还想要什么",Text=Comforted?ComfortLine(2):CareRequest()}
                }
            };
        }
        // The four lines below are separate pieces. Each chosen image completes one poem.
        static readonly string[] PoemBeginnings={"袖口留了点春天","风吹过空站台","那片叶子没赶上船","第一场雪落下来"};
        static readonly string[][] Images={
            new[]{"花瓣","口袋","小路"},new[]{"车票","海","汽水"},
            new[]{"桥","月亮","雨"},new[]{"路灯","手套","脚印"}};
        static readonly string[][] PoemEnds={
            new[]{"抬手时\n它学会了飞","偷偷往里藏\n口袋也开了花","一路走一路漏\n身后就有了花径"},
            new[]{"半张旧车票\n先我一步出发","铁轨尽头\n海又蓝了一遍","瓶口的泡泡\n替我说了再见"},
            new[]{"就从桥上\n走到你那边","等到天黑\n又来了一艘弯的","雨滴坐上它\n它自己成了船"},
            new[]{"路灯下\n夜有了形状","你摊开手\n就接住了冬天","回头一看\n小路学会了走路"}};
        WordScene ComposePoem(int i){
            var s=new WordScene{id="verse"+i,Key="home/verse"+i,title=new[]{"袖口","空站台","小船","初雪"}[i],
                category="共写",state="选一个意象",season=seasonNames[i].Substring(0,1),place="不限",style="三行诗",
                Text=PoemBeginnings[i],KeepPose=true,Mood=CompanionExpression.Smile,choices=new WordChoice[3]};
            for(int k=0;k<3;k++)s.choices[k]=new WordChoice{label=Images[i][k],Text=s.Text+"\n"+PoemEnds[i][k]};
            return s;
        }

        // A second, specific turn for each branch in the first book. External authors use choice.next.
        static readonly string[] Continuations={
            "我还押它|那我帮你盯着弯道，跑直线的交给你。;鞋湿了怎么办|它本来就湿漉漉的，估计不怕。;一人一个名字|那我写左边那个，你给右边那滴签名。",
            "挤一挤吧|不挤。正好够两个人，还有一只圆肚子。;它更喜欢你|那我把它转过来，公平一点。;交换一下|好，轮到你抱有小花的那面了。",
            "定格在这里|别动，连手指间那道细细的光也留下。;车开走了|没关系，下一班开到我手上。;那我只数二|你看，我又笑早了。",
            "我替你问|要是听见了，回来拍给我听。;船会沉吗|小石头只送一程，到浅滩就下去。;不用跑|好，我慢慢系。你也等等我。",
            "换另一只手|两只一起吧，太阳还分得过来。;枕我这边|那你可别动，我一笑就会滑下去。;我帮你看时间|那我只管闭眼。好像已经过去一秒了。",
            "慢慢来|好，我先拿袖口挡一下。;坐哪边|离窗远一点吧，我还能看得见。;漂亮|对，就是这两个字。总算说完了。",
            "看见遥控器了|按一下雪花那个键好吗？;歇口气|嗯，我们还是让空调来吹吧。;帮我指一下|靠窗的枕头旁边，白色的那个。",
            "要不要靠一下|嗯，腰后面垫一点就行。;这边暖和|脚也收进去吧，别漏了一只。;我不动了|可以动的。只要别抽走这条毯子就好。",
            "留一盏小灯|好。等我睡着了再关。;那我坐床边|听见翻书声也没关系，我喜欢听。;约好了|嗯，今天就先说晚安。",
            "对角切开|你记得呀，我最喜欢先吃尖尖。;再加点什么|一点脆脆的生菜就好。;先歇几天|好。等我哪天想它了，再告诉你。",
            "往前一点|它都快贴到镜头上啦。;小芽你好|它冲你点头了。也可能是风。;轻轻吹一下|往左飞了。快，趁现在拍吧。",
            "我不走|那我再闭十秒。你可别偷偷换位置。;还差一点|我头顶再借朵花，够高了吧？;它说早安|原来是这样。早安呀，旁边那朵。",
            "会褪色吗|那就把今天的颜色写在背面。;风念得快吗|今天不急，它连逗号都停了好久。;地址怎么写|写冬天第一扇结霜的窗。应该能到。",
            "再高一点|小心，再高就荡出灯光了。;要不要关上|再留一条缝吧，让最后几片也出来。;看到了|啊，在灯罩边上打了个转。",
            "那我不做了|嗯……其实刚才那个挺像的。;休战一会儿|好，先把笑憋完，刚才的事还得讲。;我听着|我说到一半你就猜结尾了。这次让我自己说完。",
            "好|那就先听听窗外吧。;这样呢|嗯，刚刚好。;一起歇着|你也可以先闭上眼睛。",
            "下次我来切|那我负责把两块叠起来检查。;你先挑|那我要草莓快掉出来的这一半。;当然算|那我今天可以得意一小会儿了。",
            "你自己数|好。一，二……我好像又数快了。;再试一次|这次我让鼓先走一步。;还听见什么|你刚才轻轻吸了一口气。",
            "真小啊|刚好够一只蚂蚁撑伞。;再等一阵云|这杯还热着呢，马上就有了。;给你留着|指尖碰到热气了。真的有点像下雨。",
            "留个提示|那就把第一个字藏在枕头底下。;有几只耳朵|靠我这边的一只，靠梦那边的也算一只。;梦里见|你慢一点来，我得先睡着。",
            "被你藏哪了|嘘，一说出来就不灵了。;分到了吗|嗯，你那里有一片，我这里还留着花香。;风看见了吗|它没告诉我，只把袖口吹得鼓鼓的。",
            "年糕回来|听到了吗？先答应的是我的肚子。;试着叫它|弹——簧！尾音还真跑回来了。;要是停中间|那就先叫它小圆，等它想好了再改。",
            "往左梳|好了，这回像刚睡醒的你。;梳好了|好乖呀。等它再滚一圈，我们又有事做了。;在头顶|你帮我看着，我一抬眼它就躲起来。",
            "小声点|嗯，最后这声晚安我放在心里说。;再数抱枕|三个……第四个留到明天吧。;我会记得|好，那我可以放心睡了。"
        };
        static bool ExtraTurn(WordScene s,int choice,out string label,out string line){
            label=line=null;
            if(choice<0||s.PackId!=WordPacks.Packs[0].id||!s.id.StartsWith("xf",StringComparison.Ordinal)||
                !int.TryParse(s.id.Substring(2),out int i)||i<1||i>Continuations.Length)return false;
            string[] pair=Continuations[i-1].Split(';')[choice].Split('|');
            label=pair[0];line=pair[1];return true;
        }
    }
}
