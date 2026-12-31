using UnityEngine;

namespace PinkCompanion {
    public partial class CharacterCompanionController {
        float watched,shyTimer,refractory,autoShy;
        Vector2 eyeAngles;
        public float GazeSeconds=>watched;
        public Vector2 EyeAngles=>eyeAngles;
        public float GazeShy=>autoShy;
        void Attention(float dt){
            var lens=studio.lens;
            var head=Bone("head");
            Vector2 target=Vector2.zero;
            bool lockOn=false;
            bool awake=studio.Free&&(!studio.Park||activity==DayTask.None)&&!AtPastime&&!Moving&&Lying<.1f&&Mood!=4&&activity!=DayTask.Swim;
            if(awake){
                var ray=lens.ViewportPointToRay(new Vector3(.5f,.5f,0));
                var hip=Bone("hips").position;
                var axis=head.position-hip;
                var flat=Vector3.ProjectOnPlane(axis,ray.direction);
                float part=Mathf.Clamp01(Vector3.Dot(ray.origin-hip,flat)/Mathf.Max(flat.sqrMagnitude,.0001f));
                var center=hip+axis*part;
                float dist=Vector3.Dot(center-ray.origin,ray.direction);
                float off=(ray.GetPoint(dist)-center).magnitude;
                var turn=head.rotation*Quaternion.Inverse(bindWorld[head]);
                var view=Quaternion.Inverse(turn)*(lens.transform.position-head.position).normalized;
                bool visible=dist>.1f&&dist<7.5f&&off<.42f&&CompanionUI.ClearSight(lens,ray,dist-.10f);
                if(visible&&view.z>.16f){
                    float attention=Mathf.InverseLerp(.42f,.18f,off)*Mathf.InverseLerp(.16f,.51f,view.z);
                    float yaw=Mathf.Atan2(view.x,view.z)*Mathf.Rad2Deg;
                    float pitch=-Mathf.Asin(Mathf.Clamp(view.y,-1,1))*Mathf.Rad2Deg;
                    target=attention*new Vector2(Mathf.Clamp(yaw,-15,15),Mathf.Clamp(pitch,-9,10));
                }
                lockOn=visible&&off<(watched>.1f?.24f:.19f)&&Mood==0&&(activity!=DayTask.Toilet||ToiletSit>.96f);
            }
            // Keep eye contact, but do not replace discomfort with a fresh
            // automatic bashful response every time the camera lingers.
            if(CarePoseActive)lockOn=false;
            if(!awake||CarePoseActive)shyTimer=0;
            refractory=Mathf.Max(0,refractory-dt);
            shyTimer=Mathf.Max(0,shyTimer-dt);
            watched=lockOn&&refractory==0?watched+dt:0;
            if(watched>=(ToiletSit>.9f?3.2f:4.5f)){
                watched=0;shyTimer=3.65f;refractory=10.5f;
            }
            autoShy=Mathf.MoveTowards(autoShy,shyTimer>0&&Mood==0?1:0,dt*(shyTimer>0?1.8f:1.15f));
            eyeAngles=Vector2.Lerp(eyeAngles,target*(1-.85f*autoShy),1-Mathf.Exp(-9*dt));
            var glance=Quaternion.Euler(eyeAngles.y,eyeAngles.x,0);
            Bone("leftEye").localRotation*=glance;Bone("rightEye").localRotation*=glance;
        }
    }
    public partial class CompanionUI {
        void DayReaction(float before,float t){
            void Moment(float at,int mood,string line=null){
                if(before>=at||t<at)return;
                controller.SetMood(mood);
                if(line!=null)activityText.text=line;
            }
            switch(task){
                case DayTask.Shower:
                    Moment(1.8f,1,"水温正好，先把头发打湿。");
                    Moment(5.4f,0,"水珠落在地上，噼里啪啦，像一场小雨。");
                    Moment(9.2f,1,"沐浴露好香，像刚剥开的蜜橘！");
                    Moment(12.5f,9,"咦，手肘上还挂着一串泡泡。");
                    Moment(15.7f,2,"刚才哼歌跑调了吧……害羞～～");
                    Moment(19.3f,1,"再冲一遍，泡泡全都跑光啦。");
                    Moment(22.6f,0,"呼，毛巾就在手边。");break;
                case DayTask.Toilet:
                    Moment(1.3f,0,"小粉有点紧张，低头捏了捏手指。");
                    Moment(5.9f,0,"再等我一会儿，好吗？");
                    Moment(10.6f,0,"门外传来两声鸟叫，她侧耳听了听。");
                    Moment(15.7f,1,"好啦，谢谢你等我。");
                    Moment(18.5f,0,"慢一点，等我站稳就好。");break;
                case DayTask.Eat:
                    if(mealFinished&&TiredOfFood)break;
                    Moment(4,9);
                    Moment(6,1,servedMeal==MealKind.Sandwich?"咔嚓！生菜还脆脆的。":
                        servedMeal==MealKind.Pudding?"上面的焦糖微微苦，底下全是奶香。":"这一口配着汤刚刚好。");
                    Moment(8,0);
                    Moment(11.6f,6,DeskDuration>16?"吃饱啦，让我再坐一会儿。":"这次刚好吃完，一点也没剩。");
                    Moment(13.8f,0);
                    if(DeskDuration>16){
                        Moment(14.8f,1,"小粉轻轻拍了拍肚子，朝窗外望了一眼。");
                        Moment(DeskDuration-3.27f,0,"歇够了，起来慢慢走两步吧。");
                    }
                    break;
                case DayTask.Computer:
                    Moment(4,9);Moment(6,0);if(!stationGame&&TicketMode==4)Moment(11.6f,3,"画好啦，猜猜我画的是哪种花？");Moment(10.6f,1);Moment(13,0);break;
                case DayTask.Swim:
                    Moment(5,1);Moment(8,0,"一串小水花在她身后慢慢散开。");
                    Moment(16,6,"快看，我游回来了！");Moment(18,0);break;
                case DayTask.Chair:Moment(5,1,"坐在这里，刚好能看见窗沿。");Moment(9,0);break;
                case DayTask.Laundry:
                    Moment(2,9,"最后一条小毛巾也放进去。");Moment(4,0);
                    Moment(6,1);Moment(8,0,"衣服转一圈，小花又转回来了。");break;
                case DayTask.Cook:
                    Moment(2,9,"汤面上冒了几个小泡，快开锅了。");Moment(4,0);
                    Moment(6,1,"再搅一圈，胡萝卜也煮软啦。");Moment(8,0);break;
                case DayTask.Wash:
                    Moment(1.6f,9,"搓搓手心，指缝也要洗干净。");Moment(4.1f,1,"冲干净了！");break;
                case DayTask.Mirror:
                    Moment(1.8f,2,"这里有一撮，总爱翘起来。");Moment(4.2f,7,"好啦，今天就这样吧。");break;
                case DayTask.Phone:case DayTask.Write:
                    Moment(2,9);Moment(4,0);Moment(6,task==DayTask.Phone?7:1);Moment(8,0);break;
            }
        }
    }
}
