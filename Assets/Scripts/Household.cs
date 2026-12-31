using UnityEngine;
using UnityEngine.UI;

namespace PinkCompanion {
    public partial class CompanionUI {
        public CharacterCompanionController rose,yoga,petal,soft,lakeSuit,summer,winter;
        public const int OutfitCount=7;
        public int Outfit=>controller==rose?0:controller==yoga?1:controller==petal?2:controller==soft?3:controller==lakeSuit?4:controller==summer?5:6;
        CharacterCompanionController Suit(int i)=>i switch {
            1=>yoga,2=>petal,3=>soft,4=>lakeSuit,5=>summer,6=>winter,_=>rose
        };
        static readonly string[] Names={"玫瑰裙","瑜伽装","花瓣裙","柔袖衫","樱粉泳装","夏日轻装","冬日毛衣"};
        public int SeasonOutfit=>SeasonIndex switch {1=>5,2=>3,3=>6,_=>0};
        public bool WardrobePending {get;private set;}
        Text speakerLabel,seasonDress;
        const string OutfitKey="closet.pink", LakeOutfitKey="closet.lake";
        // No preference means automatic. Explicit choices in older saves keep
        // their original numbers, including a manually selected swimsuit.
        const int Automatic=-1;
        int indoorChoice=Automatic,lakeChoice=Automatic;
        int Preferred=>Studio.Lake?lakeChoice:indoorChoice;
        int UsualOutfit=>Preferred==Automatic?SeasonOutfit:Preferred;
        CharacterCompanionController beforeShower;
        bool saveHouse=>Application.isPlaying&&!Application.isBatchMode;
        void InitHouse(){
            if(saveHouse){
                int Read(string key){
                    int value=PlayerPrefs.GetInt(key,Automatic);
                    return value>=0&&value<OutfitCount?value:Automatic;
                }
                indoorChoice=Read(OutfitKey);
                lakeChoice=Read(LakeOutfitKey);
            }
            Wear(Suit(UsualOutfit),false,false);
        }
        void VisitRoom(int id){
            if(id==6&&!Studio.Park)parkOrigin=Studio.RoomId;
            controller.ChangeRoom(id);
            Wear(Studio.Park?yoga:Suit(UsualOutfit),true,false);
            WardrobePending=!Studio.Park&&Outfit!=UsualOutfit;
        }
        // Never replace the current body under a seated pose, held prop,
        // shower/swim override, reading overlay or a running task.
        public void SeasonWardrobe(bool requested=false){
            if(Studio.Park)return;
            WardrobePending=Preferred==Automatic&&Outfit!=SeasonOutfit;
            if(!WardrobePending||beforeShower||ActivityOverlay||controller.Moving||
               controller.Resting||controller.pom.Active||controller.Picking||
               (!requested&&!Observing&&controller.IsSpeaking)||
               (Observing?phase!=Stage.Start:tool!=0&&tool!=2))return;
            Wear(Suit(SeasonOutfit),true,false);
            WardrobePending=Outfit!=SeasonOutfit;
            HouseLabels();
        }
        void UseSeasonOutfit(){
            if(controller.Moving||controller.Resting||Observing||ActivityOverlay)return;
            if(Studio.Lake)lakeChoice=Automatic;else indoorChoice=Automatic;
            if(saveHouse){PlayerPrefs.DeleteKey(Studio.Lake?LakeOutfitKey:OutfitKey);PlayerPrefs.Save();}
            SeasonWardrobe(true);
            ClearBranch();Show("那就穿"+Names[SeasonOutfit]+"吧。等换季了，我再挑一套！",true);Refresh();
        }
#if UNITY_EDITOR
        public void ResetWardrobeForTest(){
            indoorChoice=lakeChoice=Automatic;
            SeasonWardrobe(true);
        }
#endif
        // Sleep is a temporary costume change. Do not write closet preferences.
        bool sleepChanged;
        void SetBed(int furniture,bool flat=true){
            if(furniture==2){
                sleepChanged=Outfit==0||Outfit==2||Outfit==4;
                if(sleepChanged)Wear(yoga,true,false);
                controller.FaceUp=flat;
                controller.SetMood(0);
                controller.UseFurniture(2);
            }else{
                controller.UseFurniture(furniture);
                controller.FaceUp=false;
                if(sleepChanged){
                    sleepChanged=false;
                    Wear(Suit(UsualOutfit),true,false);
                    if(furniture!=0)controller.UseFurniture(furniture);
                }
            }
        }
        void ShowerChange(bool enter){
            if(enter){
                if(beforeShower)return;
                beforeShower=controller;
                Wear(lakeSuit,true,false);
            }else if(beforeShower){
                Wear(beforeShower,true,false);
                beforeShower=null;
                WardrobePending=Preferred==Automatic&&Outfit!=SeasonOutfit;
            }
        }
        void Wear(CharacterCompanionController next,bool notify,bool remember=true){
            if(next==controller||!next||controller.Moving||controller.Resting)return;
            var current=controller;
            if(notify)current.Arrived-=OnArrival;
            current.Stow();
            next.gameObject.SetActive(true);
            next.WearFrom(current);
            controller=next;ApplyCarePose();
            if(notify)controller.Arrived+=OnArrival;
            if(!remember)return;
            WardrobePending=false;
            if(Studio.Lake)lakeChoice=Outfit;else indoorChoice=Outfit;
            if(saveHouse){PlayerPrefs.SetInt(Studio.Lake?LakeOutfitKey:OutfitKey,Outfit);PlayerPrefs.Save();}
        }
        void HouseLabels(){
            if(speakerLabel)speakerLabel.text=data.characterName;
            if(petal&&selected[0]?.opens=="style")labels[0].text="换上"+Names[(Outfit+1)%Names.Length];
            if(!seasonDress)seasonDress=Pill(chat,"跟随季节",-246,46,152,58,UseSeasonOutfit,"FFE2EC","A43460",23,null,true);
            bool wardrobe=page==6;
            seasonDress.transform.parent.gameObject.SetActive(wardrobe);
            if(!wardrobe)return;
            pomButton.transform.parent.gameObject.SetActive(false);
            seasonDress.text=Preferred==Automatic?"已随季节":"跟随季节";
            seasonDress.transform.parent.GetComponent<Button>().interactable=!controller.Moving&&Preferred!=Automatic;
        }
    }
}
