using System;
using System.Collections.Generic;
using UnityEngine;

namespace PinkPark.Seasons
{
    [DisallowMultipleComponent]
    public sealed class ParkLife : MonoBehaviour
    {
        public enum Season { Spring, Summer, Autumn, Winter }
        public enum Weather { Clear, Rain, AfterRain, Snow }
        public enum BottleState { AtBench, InsideMachine, InTray, Carried, Recycled }
        [Serializable] public class Surface
        {
            public Renderer renderer;
            public int slot;
            public Material[] variants;
        }
        [Header("Driven by the foreground season clock")]
        public Season season;
        public Weather weather;
        [Range(0,1)] public float breeze = .48f;
        public bool showPicnic = true;
        [Header("Hinges")]
        [Range(-25,25)] public float swing;
        [Range(0,1)] public float tap, basket, mailbox;
        [HideInInspector] public Surface[] surfaces;
        [HideInInspector] public TextAsset routes;
        readonly Dictionary<string,Transform> nodes = new Dictionary<string, Transform>();
        public BottleState Bottle {get;private set;}
        public bool NeedsUmbrella(Vector3 world)
        {
            if(weather!=Weather.Rain)return false;
            Vector3 d=transform.InverseTransformVector(world-Anchor("Shelter_Center").position);
            return Mathf.Abs(d.x)>1.95f || Mathf.Abs(d.z)>1.95f;
        }
        public Transform Anchor(string key)
        {
            if(nodes.Count==0)
                foreach(var t in GetComponentsInChildren<Transform>(true)) nodes[t.name]=t;
            return nodes[key];
        }
        MaterialPropertyBlock tint;
        float appliedBlend;
        public void Sync(int index,Vector4 weights,Weather sky){
            var next=(Season)index;
            if(next!=lastSeason||sky!=lastWeather||showPicnic!=lastPicnic)Apply(next,sky);
            int b=(index+1)%4;
            float blend=weights[b];
            if(Mathf.Approximately(appliedBlend,blend))return;
            appliedBlend=blend;
            if(tint==null)tint=new MaterialPropertyBlock();
            foreach(var set in surfaces){
                if(blend<=0){set.renderer.SetPropertyBlock(null,set.slot);continue;}
                var aColor=set.variants[index].GetColor("_BaseColor");
                var bColor=set.variants[b].GetColor("_BaseColor");
                tint.SetColor("_BaseColor",Color.Lerp(aColor,bColor,blend));
                set.renderer.SetPropertyBlock(tint,set.slot);
            }
        }
        public void Apply(Season next,Weather sky)
        {
            season=next;weather=sky;
            foreach(var set in surfaces){
                var mats=set.renderer.sharedMaterials;
                mats[set.slot]=set.variants[(int)season];
                set.renderer.sharedMaterials=mats;
                if(appliedBlend>0)set.renderer.SetPropertyBlock(null,set.slot);
            }
            appliedBlend=0;
            Anchor("SakuraPetals_Group").gameObject.SetActive(season==Season.Spring && sky!=Weather.Snow);
            Anchor("Puddles_Group").gameObject.SetActive(sky==Weather.Rain || sky==Weather.AfterRain);
            Anchor("Picnic_Group").gameObject.SetActive(showPicnic && season!=Season.Winter && sky==Weather.Clear);
            lastSeason=season;lastWeather=sky;lastPicnic=showPicnic;
        }
        public bool Available(ParkCourse c)
        {
            if(c==null)return false;
            if(c.id=="picnic" && (!showPicnic||season==Season.Winter))return false;
            switch(c.condition){
                case "rain":return weather==Weather.Rain;
                case "afterRain":return weather==Weather.AfterRain;
                case "dry":return weather==Weather.Clear;
                case "fair":return weather==Weather.Clear || weather==Weather.AfterRain;
                default:return true;
            }
        }
        ParkRoutes library;
        public ParkCourse[] Courses => (library??(library=JsonUtility.FromJson<ParkRoutes>(routes.text))).courses;
        public ParkCourse Course(string id) => Array.Find(Courses,c=>c.id==id);
        // A single park-owned prop travels from the panel to an actor's grip, never a second bottle.
        // Keep the object inside the park when following a hand. The hand belongs to a different scene.
        Transform holder;
        public void PrepareVending(){
            if(Bottle==BottleState.Carried || Bottle==BottleState.InTray)return;
            Bottle=BottleState.InsideMachine;
            Anchor("Prop_WaterBottle").gameObject.SetActive(false);
        }
        public bool Dispense(){
            if(Bottle!=BottleState.InsideMachine)return false;
            Bottle=BottleState.InTray;
            Anchor("Prop_WaterBottle").gameObject.SetActive(true);
            AlignBottle(Anchor("Vend_Pickup"),false);
            return true;
        }
        public bool Take(Transform grip){
            if(!grip || (Bottle!=BottleState.InTray && Bottle!=BottleState.AtBench))return false;
            Bottle=BottleState.Carried;holder=grip;
            AlignBottle(grip,true);
            return true;
        }
        void AlignBottle(Transform target,bool matchRotation){
            var bottle=Anchor("Prop_WaterBottle");
            if(matchRotation)bottle.rotation=target.rotation;
            bottle.position+=target.position-Anchor("Grip_Bottle").position;
        }
        public void ReturnToBench(){
            holder=null;
            Bottle=BottleState.AtBench;
            var bottle=Anchor("Prop_WaterBottle");
            bottle.gameObject.SetActive(true);
            bottle.SetPositionAndRotation(Anchor("Place_Bottle").position,Anchor("06_Anchors").rotation);
        }
        public bool Recycle(){
            if(Bottle!=BottleState.Carried)return false;
            holder=null;Bottle=BottleState.Recycled;
            Anchor("Prop_WaterBottle").gameObject.SetActive(false);
            return true;
        }
        Season lastSeason;
        Weather lastWeather;
        bool lastPicnic;
        float phase, angle;
        void Awake(){Apply(season,weather);}
        void LateUpdate(){Tick(Time.deltaTime);}
        public void Tick(float dt){
            if(lastSeason!=season||lastWeather!=weather||lastPicnic!=showPicnic)Apply(season,weather);
            phase+=dt;
            float wind=breeze*(1+.25f*Mathf.Sin(phase*1.3f));
            angle=Mathf.Repeat(angle+dt*180f*wind,360f);
            Anchor("Prop_Pinwheel_E_Blades").localRotation=Quaternion.AngleAxis(angle,Vector3.up);
            Anchor("Prop_Pinwheel_W_Blades").localRotation=Quaternion.AngleAxis(angle+18,Vector3.up);
            Anchor("WindChime_Pivot").localRotation=Quaternion.Euler(wind*7*Mathf.Sin(phase*2.8f),wind*4*Mathf.Cos(phase*2.1f),0);
            Anchor("Swing_Pivot").localRotation=Quaternion.AngleAxis(Mathf.Clamp(swing,-25,25),Vector3.right);
            Anchor("Fountain_Knob").localRotation=Quaternion.AngleAxis(90*Mathf.Clamp01(tap),Vector3.forward);
            Anchor("Picnic_BasketLid").localRotation=Quaternion.AngleAxis(-95*Mathf.Clamp01(basket),Vector3.right);
            Anchor("Mailbox_Door").localRotation=Quaternion.AngleAxis(105*Mathf.Clamp01(mailbox),Vector3.right);
            Anchor("Mailbox_Flag").localRotation=Quaternion.AngleAxis(90*Mathf.Clamp01(mailbox),Vector3.right);
            if(Bottle==BottleState.Carried){
                if(holder)AlignBottle(holder,true);
                else ReturnToBench();
            }
        }
    }
}
