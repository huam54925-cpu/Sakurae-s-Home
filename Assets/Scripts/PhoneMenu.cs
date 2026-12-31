using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    public partial class CompanionUI {
        RectTransform phoneTray,phoneNote,phoneReset,phoneClose,phoneStatus,diaryTray;
        RawImage phoneImage;
        Text phoneClock,phoneDate,phoneSeason,phoneHeadline,phoneExcerpt;
        Text diaryTitle,diaryBody,diaryStamp,diaryFolio;
        Button previousEntry,nextEntry;
        bool diaryFromPhone;
        float phoneRefresh;
        string previewBody,latestBody;

        public bool DiaryOpen=>ActivityOverlay&&diaryTray&&diaryTray.gameObject.activeSelf;
        public int DiaryIndex {get;private set;}
        public bool PhoneOpen=>ActivityOverlay&&phoneTray&&(phoneTray.gameObject.activeSelf||DiaryOpen&&diaryFromPhone);

        // The desk prop, menu and game in her hands share one small portrait.
        void SyncPhonePrint(){
            var picture=PhonePrint();
            if(phoneScreen&&picture){
                var block=new MaterialPropertyBlock();
                phoneScreen.GetPropertyBlock(block);
                block.SetTexture("_MainTex",picture);
                phoneScreen.SetPropertyBlock(block);
            }
            if(Activity==DayTask.Phone&&homePanel&&picture){
                displayProps.SetTexture("_Wallpaper",picture);
                homePanel.SetPropertyBlock(displayProps);
            }
            if(phoneTray)RefreshPhone();
        }
        public void OpenPhone(){
            if(ActivityOverlay||TripAlbumOpen||Traveling||Night||ChangingRoom||RestMode)return;
            if(Observing){
                if(phase==Stage.Leaving)return;
                CloseChoices();
            }else{
                if(controller.Moving||controller.Resting)return;
                if(tool!=0&&tool!=2)Panel(0);
            }
            if(!phoneTray)BuildPhone();
            ShowPastime(false,true);
        }
        void PlayPhoneGame(){
            CloseOverlay();
            if(!Studio.Level){
                if(Observing){PlayerChoice();TravelTo(2);arrivalJob=DayTask.Phone;return;}
                EnterRoom(2);
            }
            RequestJob(DayTask.Phone);
        }
        void BuildPhone(){
            phoneTray=RectOf(shade,"Phone",0,0,590,1138);
            var body=phoneTray;
            Shape(RectOf(body,"Shadow",0,-10,598,1148),"27152155",80);
            Shape(RectOf(body,"Volume",-296,273,9,122),"E6A5AD",5);
            Shape(RectOf(body,"Sleep",296,180,9,93),"E6A5AD",5);
            Shape(body,"DB8BA2",78).raycastTarget=true;
            Shape(RectOf(body,"Rim",0,0,583,1131),"FFE4D9",75);
            Shape(RectOf(body,"Bezel",0,0,573,1121),"462D40",70);
            var screen=RectOf(body,"Display",0,0,548,1096);
            Shape(screen,"FFF5EA",59);
            screen.gameObject.AddComponent<Mask>();
            phoneImage=RectOf(screen,"Wallpaper",0,0,548,1096).gameObject.AddComponent<RawImage>();
            phoneImage.raycastTarget=false;
            phoneStatus=RectOf(screen,"Status",0,0,548,62,.5f,1);
            phoneStatus.pivot=new Vector2(.5f,1);
            Shape(phoneStatus,"FFF9F1E8");
            Shape(RectOf(body,"Camera",0,518,128,29),"382638",15);
            Shape(RectOf(body,"Lens",43,518,15,15),"665270",8);
            Shape(RectOf(body,"Glint",45,521,5,5),"BEB5DA",3);
            Label(body,"小粉的手机",-158,519,142,41,22,"663A52",TextAnchor.MiddleCenter);
            Shape(RectOf(body,"Bloom",139,518,41,41),"D85D82",0,"flower").transform.localScale=Vector3.one*.69f;
            phoneSeason=Label(body,"",190,519,70,39,22,"7C425E",TextAnchor.MiddleCenter);

            // On a trip wallpaper the clock moves up and the note folds away
            // so the centre of a portrait stays visible.
            phoneClock=Label(body,"",0,365,436,130,88,"62394E",TextAnchor.MiddleCenter);
            phoneDate=Label(body,"",0,285,420,55,27,"87546B",TextAnchor.MiddleCenter);
            phoneNote=RectOf(body,"Latest",0,36,454,268);
            Shape(RectOf(phoneNote,"Shadow",0,-6,454,268),"AB5C6322",30);
            Click(Shape(phoneNote,"FFFCF3F2",30),OpenDiary);
            var tape=RectOf(phoneNote,"Tape",0,132,135,37);
            tape.localRotation=Quaternion.Euler(0,0,-4);
            Shape(tape,"F5BEC3DD",4);
            Shape(RectOf(phoneNote,"Pin",-178,80,38,38),"CF5E79",0,"flower").transform.localScale=Vector3.one*.77f;
            Label(phoneNote,"日记",-114,81,75,42,23,"9F415A");
            Label(phoneNote,"翻开看看",133,81,114,42,21,"9F5069",TextAnchor.MiddleRight);
            Shape(RectOf(phoneNote,"Rule",0,48,382,2),"F3DACD");
            phoneHeadline=Label(phoneNote,"",0,12,392,52,28,"713849");
            phoneExcerpt=Label(phoneNote,"",0,-65,392,89,24,"79575A");
            phoneExcerpt.font=ReadingFont;phoneExcerpt.lineSpacing=1.1f;
            phoneHeadline.supportRichText=phoneExcerpt.supportRichText=false;
            Label(phoneNote,"从旅行相册挑张照片做壁纸吧",0,-208,514,56,23,"884B61",TextAnchor.MiddleCenter);

            Shape(RectOf(body,"Dock",0,-302,500,174),"FFFCF5F2",40);
            void App(string name,int x,string icon,string bg,string fg,UnityEngine.Events.UnityAction action){
                var target=RectOf(body,name,x,-303,120,153);
                var button=Click(Shape(target,"FFFFFF01",32),action);
                button.targetGraphic=Shape(RectOf(target,"Icon",0,21,90,90),bg,26);
                Shape(RectOf(target,"Emblem",0,21,45,45),fg,0,icon).transform.localScale=Vector3.one*1.6f;
                Label(target,name,0,-49,116,50,23,"66394D",TextAnchor.MiddleCenter);
            }
            App("日记",-183,"book","F9D1D7","B83F66",OpenDiary);
            App("言叶",-61,"flower","FAE4CC","AF5F46",()=>OpenWords());
            App("旅行相册",61,"view","CDE9E2","34796F",OpenTripAlbum);
            App("手机游戏",183,"plush","E6D9FA","8661A9",PlayPhoneGame);
            phoneReset=(RectTransform)Pill(body,"恢复默认壁纸",-97,-450,257,70,()=>SetPhonePrint(null,""),"FFF8F2F2","873D59",24).transform.parent;
            phoneClose=(RectTransform)Pill(body,"收起",0,-450,182,70,CloseOverlay,"AD4065","FFFFFF",26).transform.parent;
            Shape(RectOf(body,"Home bar",0,-523,162,8),"4A2D45CB",4);
        }
        void RefreshPhone(){
            bool custom=HasTripWallpaper;
            phoneImage.texture=custom?lockPrint:phoneWallpaper;
            phoneImage.enabled=phoneImage.texture;
            phoneNote.gameObject.SetActive(!custom);
            phoneReset.gameObject.SetActive(custom);
            phoneClose.anchoredPosition=new Vector2(custom?133:0,-450);
            phoneClock.rectTransform.anchoredPosition=new Vector2(custom?-123:0,custom?455:365);
            phoneClock.fontSize=custom?34:88;
            phoneDate.rectTransform.anchoredPosition=new Vector2(custom?89:0,custom?455:285);
            phoneDate.fontSize=custom?23:27;
            phoneStatus.sizeDelta=new Vector2(548,custom?127:62);
            phoneRefresh=0;
            TickPhone(0);
        }
        void TickPhone(float dt){
            if(previewBody!=DiaryBody(0)){
                previewBody=DiaryBody(0);
                phoneHeadline.text=DiaryCount>0?DiaryTitle(0):"还没写下第一则";
                string body=DiaryCount>0?previewBody.Replace('\n',' '):"去旅行、吃顿饭，或陪我歇一歇，我会把这些事记下来。";
                phoneExcerpt.text=body.Length>28?body.Substring(0,27)+"…":body;
            }
            phoneSeason.text=seasonNames[SeasonIndex];
            if((phoneRefresh-=dt)>0)return;
            var now=DateTime.Now;
            phoneRefresh=60-now.Second;
            phoneClock.text=now.ToString("HH:mm",CultureInfo.InvariantCulture);
            phoneDate.text=now.ToString("M月d日",CultureInfo.InvariantCulture)+"   星期"+"日一二三四五六"[(int)now.DayOfWeek];
        }

        void BuildDiary(){
            diaryTray=RectOf(shade,"Diary",0,0,620,764);
            var book=diaryTray;
            Shape(RectOf(book,"Shadow",0,-11,626,774),"4021314D",48);
            Shape(book,"CA728A",45).raycastTarget=true;
            Shape(RectOf(book,"Binding",0,3,610,752),"F5B1B6",41);
            Shape(RectOf(book,"Pages",0,2,590,728),"EDCEB6",34);
            Shape(RectOf(book,"Paper",0,10,590,724),"FFFBF0",34);
            for(int i=0;i<6;i++){
                float x=(i-2.5f)*88;
                Shape(RectOf(book,"Punch",x,334,22,22),"D7A28A",11);
                Shape(RectOf(book,"Loop",x,355,13,57),"BD6B60",7);
                Shape(RectOf(book,"Gilt",x-2,358,7,49),"FFE0B0",4);
            }
            Shape(RectOf(book,"Bloom",-231,266,40,40),"CD5E7A",0,"flower");
            Label(book,"小粉的日记",-92,266,215,62,32,"8F334F");
            diaryFolio=Label(book,"",154,266,192,54,23,"925360",TextAnchor.MiddleRight);
            Shape(RectOf(book,"Rule",0,213,492,2),"EFC7B2");
            Pill(book,"拾遗册",170,162,147,52,()=>OpenWords("拾遗"),"FBE0E7","973956",22,"book");
            diaryStamp=Label(book,"",-81,162,330,54,21,"955568");
            diaryTitle=Label(book,"",0,98,492,70,34,"79364B");
            diaryBody=Label(book,"",0,-63,492,242,30,"634148",TextAnchor.UpperLeft);
            diaryBody.lineSpacing=1.29f;
            diaryBody.supportRichText=diaryTitle.supportRichText=false;
            diaryBody.verticalOverflow=VerticalWrapMode.Truncate;
            diaryBody.resizeTextForBestFit=true;diaryBody.resizeTextMinSize=23;diaryBody.resizeTextMaxSize=30;
            Shape(RectOf(book,"Rule",0,-210,492,2),"EFC7B2");
            previousEntry=Pill(book,"上一则",-175,-274,160,69,()=>ReadDiaryPage(DiaryIndex-1)).transform.parent.GetComponent<Button>();
            nextEntry=Pill(book,"下一则",175,-274,160,69,()=>ReadDiaryPage(DiaryIndex+1)).transform.parent.GetComponent<Button>();
            Pill(book,"返回",0,-274,160,69,CloseDiary,"B34462","FFFFFF");
            SwipePages(book,delta=>ReadDiaryPage(DiaryIndex+delta));
        }
        void OpenDiary(){
            if(DiaryOpen||TripAlbumOpen||!ActivityOverlay||playing)return;
            diaryFromPhone=PhoneOpen;
            if(!diaryTray)BuildDiary();
            (diaryFromPhone?phoneTray:readingTray).gameObject.SetActive(false);
            shade.GetComponent<PetalGraphic>().color=C("301728A0");
            diaryTray.gameObject.SetActive(true);
            ReadDiaryPage(0);
        }
        void ReadDiaryPage(int index){
            int count=DiaryCount;
            latestBody=DiaryBody(0);
            DiaryIndex=Mathf.Clamp(index,0,Mathf.Max(0,count-1));
            diaryFolio.text=count==0?"":$"{DiaryIndex+1} / {count}";
            diaryStamp.text=count==0?"从今天开始":DiaryStamp(DiaryIndex);
            diaryTitle.text=count==0?"第一页还空着":DiaryTitle(DiaryIndex);
            diaryBody.text=count==0?"一起去旅行，坐下来好好吃饭，或是在不舒服时陪我一会儿。\n\n我会把这些小事写在这里。":DiaryBody(DiaryIndex);
            previousEntry.interactable=DiaryIndex>0;
            nextEntry.interactable=DiaryIndex+1<count;
        }
        void KeepDiaryPage(){
            // Seasons can change while reading. Preserve the open page when
            // an entry appears, even at the diary's rolling capacity.
            if(latestBody==DiaryBody(0))return;
            int page=DiaryIndex;
            while(page<DiaryCount&&(diaryStamp.text!=DiaryStamp(page)||diaryBody.text!=DiaryBody(page)))page++;
            ReadDiaryPage(page);
        }
        void CloseDiary(){
            diaryTray.gameObject.SetActive(false);
            (diaryFromPhone?phoneTray:readingTray).gameObject.SetActive(true);
            shade.GetComponent<PetalGraphic>().color=C(diaryFromPhone?"301728B5":"3514292B");
            if(diaryFromPhone)RefreshPhone();
        }
    }
}
