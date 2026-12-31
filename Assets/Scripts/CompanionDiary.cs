using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace PinkCompanion {
    public enum DiaryHealth { Pollen, Heat, Period, Cold, Recovered, Upset }

    public partial class CompanionUI {
        const string DiaryKey="home.diary.v1";
        const int DiaryLimit=120;
        [Serializable] sealed class DiaryPage {
            public string stamp,title,body;
        }
        [Serializable] sealed class DiaryBook {
            public List<DiaryPage> pages=new List<DiaryPage>();
        }
        DiaryBook diary;
        // Picking a line must not affect meals, weather, or the next activity.
        readonly System.Random diaryRandom=new System.Random();
        DiaryBook Diary=>diary??=ReadDiary(saveHouse?PlayerPrefs.GetString(DiaryKey,""):"");
        static DiaryBook ReadDiary(string json){
            if(string.IsNullOrEmpty(json))return new DiaryBook();
            DiaryBook book;
            try{book=JsonUtility.FromJson<DiaryBook>(json);}
            catch(ArgumentException){return new DiaryBook();}
            if(book?.pages==null)return new DiaryBook();
            var pages=book.pages;
            pages.RemoveAll(p=>p==null||string.IsNullOrEmpty(p.stamp)||string.IsNullOrEmpty(p.title)||string.IsNullOrEmpty(p.body));
            if(pages.Count>DiaryLimit)pages.RemoveRange(DiaryLimit,pages.Count-DiaryLimit);
            return book;
        }
        public int DiaryCount=>Diary.pages.Count;
        DiaryPage DiaryAt(int i)=>i>=0&&i<DiaryCount?Diary.pages[i]:null;
        public string DiaryTitle(int i)=>DiaryAt(i)?.title??"";
        public string DiaryBody(int i)=>DiaryAt(i)?.body??"";
        public string DiaryStamp(int i)=>DiaryAt(i)?.stamp??"";

        // Called at event boundaries only. Reminders, animation loops and UI reads never write.
        void WriteDiary(string title,params string[] lines){
            var pages=Diary.pages;
            int pick=diaryRandom.Next(lines.Length);
            // Avoid repeating the last line for this topic even across restarts.
            foreach(var page in pages){
                if(page.title!=title)continue;
                if(page.body==lines[pick])pick=(pick+1+diaryRandom.Next(lines.Length-1))%lines.Length;
                break;
            }
            string stamp=DateTime.Now.ToString("yyyy.MM.dd  HH:mm",CultureInfo.InvariantCulture)+"  ·  "+seasonNames[SeasonIndex];
            pages.Insert(0,new DiaryPage{stamp=stamp,title=title,body=lines[pick]});
            if(pages.Count>DiaryLimit)pages.RemoveAt(DiaryLimit);
            if(!saveHouse)return;
            PlayerPrefs.SetString(DiaryKey,JsonUtility.ToJson(diary));
            PlayerPrefs.Save();
        }

        void RecordTripArrival(int route){
            string title="旅行 · "+tripTitles[route];
            switch(route){
                case 0:WriteDiary(title,
                    "走到鸟居下，我才发现肩上搭了片花瓣。一路带着它，算不算多了个旅伴？",
                    "想数数飘过鸟居的花瓣，数到第七片就乱了。我决定从头再来。",
                    "我在樱花树下悄悄许了个愿。写在这里会不会就不灵了？还是先保密吧。");break;
                case 1:WriteDiary(title,
                    "绿电车从海边经过，我忽然很想知道，坐到终点会看到什么样的风景。",
                    "本来要等电车的。我看海看得出了神，差点忘记该往哪边看了。",
                    "我想坐在靠海的那一排，给你留个窗边的位子。回程就换我靠窗啦。");break;
                case 2:WriteDiary(title,
                    "今天钻进了一片向日葵里。我偷偷踮了踮脚，还是有好多朵比我高。",
                    "这条小路两边挤满了向日葵。我挑了半天，最喜欢那朵歪着脑袋的。",
                    "我也学向日葵仰起脸来。眯着眼睛想，原来晒太阳是这么舒服的事。");break;
                case 3:WriteDiary(title,
                    "我站在桥上，看一片红叶漂进桥洞。忍不住又跑到另一头去等它。",
                    "溪水里也有一座红叶桥。风一吹，桥晃了晃，连我的影子都跟着晃。",
                    "想把这里的水声带回家。以后翻到这页，我就闭上眼睛听一会儿。");break;
                case 4:WriteDiary(title,
                    "雪地里那些小灯隔得刚刚好。走出一团暖光，就能看见下一盏了。",
                    "小镇好安静，我都舍不得大声说话。真想把手也凑到灯光里暖一暖。",
                    "看着雪里的灯，我忽然想，等我们回家，也在窗边留一盏小灯吧。");break;
                case 5:WriteDiary(title,
                    "你从相册里挑了一张照片，我也站到里面去了。好想听听这张照片的故事。",
                    "今天的旅行从你的相册出发。我试着找了找，你当时最想让我看到哪里呢？",
                    "第一次这样跟着你的目光看风景。把今天夹进这张照片里，留着以后慢慢看。");break;
            }
        }
        public void RecordTripPhoto(bool postcard){
            string place=TripRoute>=0&&TripRoute<tripTitles.Length?tripTitles[TripRoute]:"旅行";
            if(postcard)WriteDiary("明信片 · "+place,
                "相册里多了一张明信片。要是可以寄出去，我想把它寄给明年的我们。",
                "我喜欢明信片边上那点空白。想写上一句，今天和你一起到过这里。",
                "拍好明信片啦。等攒够一小叠，我就把它们按走过的顺序排在一起。");
            else WriteDiary("照片 · "+place,
                "快门响了，我还保持着刚才的姿势。下次想试试不看镜头，看看你。",
                "把这一刻收进相册啦。以后哪天想回来，翻到这张就行。",
                "刚拍完就想再看一遍。要是把这张设成手机壁纸，每次点亮都能想起今天。");
        }

        public void RecordHealth(DiaryHealth status){
            switch(status){
                case DiaryHealth.Pollen:WriteDiary("健康 · 花粉过敏",
                    "刚才一连打了几个喷嚏，脸颊也热起来了。下回看花，我得记着带手帕。",
                    "花粉一飘，鼻尖就痒痒的。我才说了半句话，后半句就变成了一个大喷嚏。",
                    "摸了摸脸，两边都烫烫的。好像又对花粉过敏了，我想找块软软的手帕。");break;
                case DiaryHealth.Heat:WriteDiary("健康 · 暑热",
                    "额头上的汗把刘海粘成了一小绺。我现在只想听到空调滴的一声。",
                    "今天屋里好闷，我给自己扇了半天风，连手心也热了。遥控器放哪儿了呢？",
                    "我发现天气一热，连说话都容易着急。想吹会儿凉风，再慢慢跟你说。");break;
                case DiaryHealth.Period:WriteDiary("健康 · 生理期",
                    "生理期到了，小肚子一阵阵发紧。我想抱着靠枕安静坐会儿。",
                    "今天总忍不住把手放在小腹上。生理期这几天，我打算把脚步放慢一点。",
                    "肚子闷闷地疼，才想起是生理期了。想捧杯温水，把手心也一起暖一暖。");break;
                case DiaryHealth.Cold:WriteDiary("健康 · 冬泳后感冒",
                    "冬天的湖水比我想的凉多了。上岸后鼻子堵堵的，想回卧室开暖气睡一觉。",
                    "游完泳就开始打喷嚏，看来是感冒了。今天想把被角掖好，安安稳稳睡上一天。",
                    "从湖里出来，连说话都带了鼻音。我有点想念卧室里那床暖和的被子了。");break;
                case DiaryHealth.Recovered:WriteDiary("健康 · 好些了",
                    "不舒服的那阵子总算过去了。现在有心思想一想，待会儿去做点什么呢？",
                    "我先在这里画个小小的笑脸。身体舒服多了，连写字也轻快起来。",
                    "今天最开心的事，是终于能舒舒服服地坐下来，把前面几页日记再读一遍。");break;
                case DiaryHealth.Upset:WriteDiary("心情 · 想换口味",
                    "又是一样的点心。我本来挺喜欢它的，可连着吃了好几顿，还是有点委屈。",
                    "我盯着盘子看了一会儿。明明有好多好吃的，下一顿能不能让我挑呀？",
                    "喜欢的东西也想隔几天再吃。今天鼓起勇气说出来了，我想换个口味。");break;
            }
        }

        public void RecordMeal(MealKind food){
            switch(food){
                case MealKind.Sandwich:WriteDiary("日常 · 三明治",
                    "三明治里的番茄总想从另一头溜走。这次我用手指悄悄挡住了它。",
                    "一口咬下去，面包边酥酥的。我把夹心最厚的那个角留在了最后。",
                    "我琢磨着下次把三明治切成小三角。这样就能先吃掉两个尖尖的角了。");break;
                case MealKind.Pudding:WriteDiary("日常 · 布丁",
                    "我轻轻推了一下盘子，布丁跟着晃了好几下。差点舍不得下勺。",
                    "今天把草莓留到了最后，酸酸甜甜的一口，刚好接住布丁的甜味。",
                    "吃布丁的时候，我拿勺子沿着边缘挖了一圈。中间剩下一座小小的岛。");break;
                case MealKind.Noodles:WriteDiary("日常 · 汤面",
                    "第一口面有点烫。我低头吹了好久，热气扑在鼻尖上，好香呀。",
                    "最喜欢碗底那几口汤。面都吃完了，我还捧着碗坐了一会儿。",
                    "夹起一根好长的面条，举高了还没看到头。我偷偷给它许了个小愿望。");break;
            }
        }

        public void RecordActivity(DayTask job){
            // Meals and recovery have their own commits. Walking and cancelled jobs have none.
            string title="日常 · "+JobName(job);
            switch(job){
                case DayTask.Drink:WriteDiary(title,
                    "我用两只手捧着杯子，小口小口喝了温水。连指尖都暖了起来。",
                    "水温刚好，我一口气喝掉了半杯。放下杯子才发现，自己正笑着呢。",
                    "今天这杯温水喝得很慢。杯壁贴着手心，暖意一直留到了写日记的时候。");break;
                case DayTask.Air:
                    if(AirMode==1)WriteDiary("日常 · 开冷气",
                        "空调响了一声，凉风终于来了。我抬起头，让风把贴在额前的刘海吹开。",
                        "我按下遥控器，等着第一缕凉风。风吹到肩膀上的那一刻，真想叹口气呀。",
                        "屋里慢慢凉下来了。我决定多待一会儿，听听空调轻轻的嗡嗡声。");
                    else if(AirMode==2)WriteDiary("日常 · 开暖气",
                        "暖风从空调里吹出来了。我把手摊开，先让手指头暖一暖。",
                        "打开暖气，卧室一点点暖和起来。我开始期待钻进被窝的那一刻了。");
                    else WriteDiary("日常 · 关空调",
                        "关了空调，屋里一下安静了。原来窗外一直有风呀。",
                        "看着空调的风口慢慢合上，我也跟着打了个小小的哈欠。");
                    break;
                case DayTask.Hug:WriteDiary(title,
                    "把抱枕抱在肚子前面，手臂刚好能围一圈。我想再这样待一会儿。",
                    "我把下巴轻轻搁在抱枕上，连呼吸也慢了下来。今天很需要这个抱抱。",
                    "抱枕被我搂得扁扁的，稍微松一点手，它又悄悄鼓了起来。");break;
                case DayTask.Wrap:WriteDiary(title,
                    "我把毯子搭在肩上，又把两边往中间拢了拢。软软的，像被抱住一样。",
                    "毯子落在背上，刚好挡住了那点凉意。今天就让我多披一会儿吧。",
                    "披上毯子，我忍不住摸了摸它的边。原来一小圈绒毛就能让人这么安心。");break;
                case DayTask.Tissue:WriteDiary(title,
                    "把手帕叠成小方块，轻轻按了按鼻尖。我打算下次出门也带上它。",
                    "用手帕擦过鼻子，才发现鼻尖都揉红了。下次得再轻一点。",
                    "我把手帕贴在脸颊上停了一会儿，凉凉的布料碰到皮肤，好舒服。");break;
                case DayTask.Nap:WriteDiary(title,
                    "原本只想闭一会儿眼，醒来已经忘了梦见什么。枕头上还留着我的温度。",
                    "小睡了一觉。刚睁眼的时候，我还以为梦里那只小猫真的跳上床来了。",
                    "我把脑袋往枕头里埋了埋，醒来一边的头发全翘起来了。");break;
                case DayTask.Sleep:WriteDiary("日常 · 睡醒",
                    "好好睡了一晚。刚醒的时候，我还想跟梦里的朋友说声再见。",
                    "今天醒得慢悠悠的。我先动了动脚趾，才舍得睁开眼睛。");break;
                case DayTask.Brush:WriteDiary(title,
                    "刷完牙我对着镜子笑了一下。牙齿亮亮的，忍不住又笑了一下。",
                    "一边刷牙一边在心里哼歌。等我漱完口，刚好唱到最后一句。");break;
                case DayTask.Dry:WriteDiary(title,
                    "吹完头发，我拨了拨发尾。蓬松得像比平时多了一倍。",
                    "吹风机停下来，耳边突然好安静。头发里还藏着一点暖烘烘的风。");break;
                case DayTask.Wipe:WriteDiary(title,
                    "用毛巾轻轻捏了捏发尾，最后一滴水终于没落到衣领上。",
                    "我把湿头发裹在毛巾里慢慢擦，毛巾上也沾到了洗发水的香味。");break;
                case DayTask.Window:WriteDiary(title,
                    "靠在窗边发了会儿呆。等我回过神来，刚才那片云已经挪了好远。",
                    "从窗户往外看了一会儿。我在玻璃上看见自己的倒影，悄悄冲她眨了下眼。",
                    "站在窗前想了半天，还是觉得这里最适合摆一盆小花。");break;
                case DayTask.Stretch:WriteDiary(title,
                    "我把手举得高高的，试着摸一摸天花板。没摸到，倒是舒舒服服伸了个懒腰。",
                    "伸懒腰的时候手指也跟着张开了。放下手，肩膀好像轻了一点。");break;
                case DayTask.Television:WriteDiary(title,
                    "电视里又播到海边那一段。我往沙发里缩了缩，想听清楚海浪的声音。",
                    "看着电视里那片海，我开始盘算，下一次去海边要带点什么呢？");break;
                case DayTask.Tea:WriteDiary(title,
                    "我在红茶里加了点蜂蜜，搅到勺子碰了两下杯壁才停手。闻起来好甜。",
                    "泡了杯红茶。看着茶水里的小漩涡，我差点忘了把勺子拿出来。");break;
                case DayTask.Wash:WriteDiary(title,
                    "洗手时，指缝里留了一颗小泡泡。我看着它慢慢变成了彩色的。",
                    "洗干净手，又忍不住把手凑到鼻子边闻一闻。还有一点淡淡的皂香。");break;
                case DayTask.Mirror:WriteDiary(title,
                    "我在镜子前把刘海拨回去，有一撮特别倔，怎么都要往外翘。",
                    "对着镜子理了理头发。我往左歪头，她也往左歪，最后我们一起笑了。");break;
                case DayTask.Cook:WriteDiary(title,
                    "今天在锅边守了好一会儿。小泡泡一冒出来，我就忍不住凑近闻了闻。",
                    "搅汤的时候，我沿着锅边慢慢画圈。香味已经先我一步溜出厨房啦。");break;
                case DayTask.Write:WriteDiary(title,
                    "信写到一半才发现，好多小事都想讲给你听。看来得把字写得再小一点。",
                    "开头想了很久，最后还是写下了亲爱的你。后面的话一下子全冒出来了。");break;
                case DayTask.Computer:WriteDiary(title,
                    "坐在电脑前敲了会儿键盘。我最喜欢空格键的声音，听起来格外清脆。",
                    "我本来只想在电脑前待一下。等到抬起头，已经坐了好一会儿。");break;
                case DayTask.Phone:WriteDiary(title,
                    "手机里的小兔子差一点就跳上下一朵云了。我说只玩一局来着……",
                    "窝在沙发里玩手机，兔子起跳的时候，我的脚尖居然也跟着抬了起来。");break;
                case DayTask.Laundry:WriteDiary(title,
                    "把手巾交给洗衣机，我站在旁边看着它转了好几圈。差点把自己看晕了。",
                    "洗衣机开始转了。我跟着它的声音打了会儿拍子，还挺好听的。");break;
                case DayTask.Shower:WriteDiary(title,
                    "淋浴的时候忍不住哼了会儿歌。水一停，我才发现自己唱得有点大声。",
                    "让热水在肩上多停了一会儿。走出浴室，连发梢都带着香气。");break;
                case DayTask.LakeWatch:WriteDiary(title,
                    "我在栈桥边看了好久。鸭子一游过去，水里的云就散成了好多小片。",
                    "我试着数湖面上的波纹。还没数到十，下一圈已经追上来了。",
                    "今天在湖边什么也没做，就陪自己的倒影站了一会儿。");break;
                case DayTask.LakePhoto:WriteDiary(title,
                    "在栈桥边举起相机，想把岸上的树和水里的那一棵都装进镜头。",
                    "我本来想拍湖面，结果一直在等一朵云慢慢飘进画面。");break;
                case DayTask.WaterPlant:WriteDiary(title,
                    "刚浇完水，一颗小水珠沿着叶脉滚到叶尖。我屏住呼吸，看它落进土里。",
                    "给花浇水时，我顺便数了数叶子。下次再来，看看有没有多出一片。");break;
                case DayTask.Chair:WriteDiary(title,
                    "搬了把椅子坐下来，两只脚终于可以偷一会儿懒了。",
                    "拉开椅子歇了会儿。我最喜欢坐下去的时候，背刚好靠住椅背的那一下。");break;
                case DayTask.Swim:WriteDiary(title,
                    "我沿着栈桥游了一段。平时从上往下看湖，今天从水里看桥，感觉真奇妙。",
                    "下水以后，耳边只剩下了哗啦啦的水声。抬起头，才又听见岸上的动静。");break;
                case DayTask.PlayPom:WriteDiary(title,
                    "粉色毛球一弹回来，我的眼睛就跟着它转。猜了好几次都没猜对它往哪边跑。",
                    "我给那颗粉色毛球想了好几个名字。看它蹦来蹦去，还是叫跳跳最合适。");break;
                case DayTask.Wish:WriteDiary(title,
                    "在鸟居前闭上眼睛，把愿望在心里念了两遍。第二遍特意把你也加了进去。",
                    "我合起手许了个小愿望。等它实现了，一定要回来给今天的日记补上一行。");break;
            }
        }

#if UNITY_EDITOR
        public void ResetDiaryForTest(){
            if(!saveHouse)diary=new DiaryBook();
        }
        public bool RoundTripDiaryForTest(){
            var before=Diary.pages;
            var restored=ReadDiary(JsonUtility.ToJson(diary));
            if(restored.pages.Count!=before.Count)return false;
            for(int i=0;i<before.Count;i++){
                var a=before[i];var b=restored.pages[i];
                if(a.stamp!=b.stamp||a.title!=b.title||a.body!=b.body)return false;
            }
            if(!saveHouse)diary=restored;
            return true;
        }
#endif
    }
}
