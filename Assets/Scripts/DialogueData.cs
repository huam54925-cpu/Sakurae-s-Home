using System;
using System.Collections.Generic;
using UnityEngine;

namespace PinkCompanion {
    public enum CompanionExpression { Neutral, Smile, BrowRaise, Pout, Surprised, Angry, Laugh, Wink, Concern, Curious, Shy }
    public enum CompanionAction { None, Wave, Nod, TiltHead, Walk, Present, Hair, Clasp, Bow, Think, Peace, Stretch, Cheer, Heart, Clap, ShadeEyes, Yawn, SideBend }
    [Serializable] public class DialogueOption {
        public string buttonLabel;
        [TextArea] public string replyText;
        public string[] alternatives,bedroomReplies;
        public string nextGreeting;
        public int shelf; // 0 is a regular topic, 1..3 are the story collections.
        public CompanionAction action;
        public CompanionExpression expression;
        public float speakDuration;
        public string icon;
        public string opens, group;
        public int room; // 0 shared, 1 sunroom, 2 bedroom, 3 bathroom, 4 lake, 5 lounge, 6 kitchen
        public DialogueOption(string button,string reply,CompanionAction act,CompanionExpression mood,string glyph,float duration=2.35f,string opens="",string group="",int room=0){
            buttonLabel=button;replyText=reply;action=act;expression=mood;icon=glyph;speakDuration=duration;
            this.opens=opens;this.group=group;this.room=room;
        }
    }
    [CreateAssetMenu(menuName="PinkCompanion/Dialogue Preset")]
    public class DialogueData:ScriptableObject {
        public string characterName="小粉";
        public string greetingText="你回来啦！今天想聊点什么？";
        public string windowLine="看，窗台上的郁金香又开了一朵。";
        public string homeLine="回来啦！还是这块地毯最舒服。";
        public List<DialogueOption> options;
        [HideInInspector] public string sourceStamp;
    }
}
