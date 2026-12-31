using UnityEngine;
using PinkPark.Seasons;

namespace PinkCompanion {
    public partial class CompanionUI {
        GameObject parkWeatherField;
        Transform openUmbrella,umbrellaHandle;
        CharacterCompanionController umbrellaOwner;
        double lastShower=-100,weatherAt;
        bool shower;
        public bool UsingUmbrella=>openUmbrella&&openUmbrella.gameObject.activeSelf;
        void SyncOutdoorWeather(){
            // PlaySeconds already handles pause, background, clock migration and saves.
            if(PlaySeconds<weatherAt){lastShower=-100;shower=false;}
            weatherAt=PlaySeconds;
            shower=RainAmount>(shower?.042f:.085f);
            if(shower)lastShower=PlaySeconds;
            if(Studio.Park){
                var weather=SnowAmount>.085f?ParkLife.Weather.Snow:shower?ParkLife.Weather.Rain:
                    PlaySeconds-lastShower<38?ParkLife.Weather.AfterRain:ParkLife.Weather.Clear;
                bool changed=site.weather!=weather||site.season!=(ParkLife.Season)SeasonIndex;
                site.Sync(SeasonIndex,SeasonBlend,weather);
                if(controller.OnMat)site.Anchor("Picnic_Group").gameObject.SetActive(true);
                if(changed&&jobList&&jobList.gameObject.activeSelf&&(menuSection==0||menuSection==1))ParkMenu(menuSection);
            }
            // Swimming and two-handed lake activities own the hands until they finish.
            bool outdoors=Studio.Park?site.NeedsUmbrella(controller.transform.position):
                Studio.Lake&&shower&&!Swimming&&(controller.activity==DayTask.None||controller.activity==DayTask.Roam||controller.activity==DayTask.LakeWatch);
            bool want=outdoors&&!Night&&!controller.OnMat&&!controller.ParkAirborne&&!controller.pom.Active&&!controller.Picking&&!Traveling;
            if(umbrellaOwner&&umbrellaOwner!=controller)umbrellaOwner.UnderUmbrella=false;
            controller.UnderUmbrella=want;
            umbrellaOwner=controller;
            if(!want){if(UsingUmbrella)openUmbrella.gameObject.SetActive(false);return;}
            if(!openUmbrella){
                openUmbrella=PlaceItem("Umbrella_01_Open",transform,Vector3.zero,Quaternion.identity);
                foreach(var t in openUmbrella.GetComponentsInChildren<Transform>())if(t.name=="Grip")umbrellaHandle=t;
            }
            openUmbrella.gameObject.SetActive(true);
            FollowUmbrella();
        }
        void FollowUmbrella(){
            if(!UsingUmbrella)return;
            if(!controller.UnderUmbrella||(!Studio.Lake&&!Studio.Park)||Traveling){
                openUmbrella.gameObject.SetActive(false);return;
            }
            var actor=controller.transform;
            var hand=controller.Bone("rightHand");
            openUmbrella.rotation=actor.rotation*Quaternion.Euler(-10,0,12);
            Vector3 grip=hand.position+actor.TransformDirection(new Vector3(-.025f,.022f,.057f));
            openUmbrella.position+=grip-(umbrellaHandle?umbrellaHandle.position:openUmbrella.position);
        }
    }
    public partial class CharacterCompanionController {
        internal bool UnderUmbrella;
        void UmbrellaPose(){
            SolveArm(arms[0],new Vector3(.232f,1.263f,.235f),new Vector3(.8f,-1,-.35f),new Vector3(-.34f,.12f,1),Vector3.up,1);
            Curl(0,3.32f,0);
        }
    }
}