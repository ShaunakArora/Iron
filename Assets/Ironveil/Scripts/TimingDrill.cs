using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Overlook {
    public sealed partial class RoofDuel {
        // Fixed sequence for comparable local results. Each tap launches one strike.
        static readonly int[] Lesson={1,4,2,5,3,0};
        static readonly float[] Tempo={1.56f,1.43f,1.24f,1.32f,1.19f,1.12f};
        bool inDrill,launched,drillOver,contactSound,newBest;
        int drillStep,drillScore,drillBest,perfect;
        float trainingClock,delay,pressedAt;
        string feedback="";
        string RecordKey=>"ote.precision."+Roster.Disciplines[browse%4];
        void BeginDrill(){
            ResetAtelier();ShowModel();
            drillBest=Mathf.Clamp(PlayerPrefs.GetInt(RecordKey,0),0,600);
            inDrill=true;drillOver=newBest=false;
            drillStep=drillScore=perfect=0;
            turntable=angleWanted=51;
            NextRep();
        }
        void NextRep(){
            reelIndex=Lesson[drillStep];
            var clip=StrikeClips.Find(MoveKey);
            if(clip==null){
                drillOver=true;feedback="Check EdgeStrikes.bytes";return;
            }
            delay=clip.contact/60f;
            trainingClock=0;pressedAt=-1;launched=contactSound=false;
            feedback="Watch the white marker";StartReel();
        }
        void StrikeNow(){
            if(launched || drillOver || !inDrill)return;
            launched=true;pressedAt=trainingClock;
            float error=pressedAt+delay-Tempo[drillStep];
            float distance=Mathf.Abs(error);
            int score=distance<=.045f?100:distance<=.105f?70:distance<=.17f?35:0;
            drillScore+=score;
            if(score==100)perfect++;
            string direction=error<0?"early":"late";
            feedback=(score==100?"Perfect":Mathf.RoundToInt(distance*1000)+" ms "+direction)+"   ·   +"+score;
        }
        void DrillTick(float dt){
            if(drillOver || !Application.isFocused)return;
            trainingClock+=dt;
            float goalTime=Tempo[drillStep];
            if(!launched && trainingClock>goalTime-delay+.20f){
                launched=true;pressedAt=-1;feedback="Missed   ·   +0";
            }
            if(Pressed(EdgeAction.Punch))StrikeNow();
            if(pressedAt>=0){
                takeClock=Mathf.Clamp((trainingClock-pressedAt)*60f,0,StrikeClips.Find(MoveKey).length-1);
                if(!contactSound && trainingClock>=pressedAt+delay){
                    contactSound=true;
                    if(thud && Mathf.Abs(pressedAt+delay-goalTime)<=.17f)speaker.PlayOneShot(thud,.38f);
                }
            }
            if(trainingClock<goalTime+.92f)return;
            if(drillStep+1<Lesson.Length){drillStep++;NextRep();return;}
            drillOver=true;ShowModel();
            newBest=drillScore>drillBest;
            if(newBest){drillBest=drillScore;PlayerPrefs.SetInt(RecordKey,drillBest);PlayerPrefs.Save();}
        }
        void DrillPanel(float x,float y){
            RectFill(x,y,537,608,Ink);
            RectFill(x,y,537,5,Lime);
            Type(x+26,y+18,485,48,"THE SIX BEATS",29,Paper,true);
            Type(x+26,y+70,485,27,Roster.Disciplines[browse%4].ToUpperInvariant()+"   ·   BEST   "+drillBest+"   OF   600",17,Blue,true);
            for(int i=0;i<Lesson.Length;i++)
                RectFill(x+26+81*i,y+116,75,6,i<drillStep || drillOver?Blue:i==drillStep?Lime:Grey);
            Type(x+26,y+140,485,42,drillOver?(newBest?"NEW PERSONAL BEST":"DRILL COMPLETE"):(drillStep+1)+"   ·   "+MoveText,22,Lime,true);
            Paragraph(x+26,y+197,483,70,drillOver?
                "Perfect hits   "+perfect+" of 6. The last strike is always your fighter’s signature.":
                "Strike when the marker reaches gold.",18,Grey);
            float finish=Tempo[drillStep],travel=finish+.23f;
            float left=x+30,bar=y+283,pixels=476/travel;
            RectFill(left,bar,476,15,Panel);
            float aim=left+(finish-delay)*pixels;
            RectFill(aim-.105f*pixels,bar,.21f*pixels,15,new Color(.54f,.32f,.12f));
            RectFill(aim-.045f*pixels,bar-4,.09f*pixels,23,Lime);
            RectFill(left+finish*pixels-2,bar-8,4,31,Blue);
            if(!drillOver){
                float cursor=left+Mathf.Min(pressedAt>=0?pressedAt:trainingClock,travel)*pixels;
                RectFill(cursor-2,bar-10,4,35,Paper);
            }
            Center(x+26,y+326,485,36,feedback,19,Paper);
            Center(x+26,y+373,485,51,drillScore+"   ·   600",32,Blue);
            if(drillOver){
                if(Button(x+26,y+447,485,68,"Try again",true)){BeginDrill();return;}
            }else if(launched)Center(x+26,y+447,485,68,drillStep+1==Lesson.Length?"Finishing...":"Get ready",20,Grey);
            else {
                // Read the first press, independent of how long a finger stays down.
                var hit=new Rect(x+26,y+447,485,68);
                var e=Event.current;
                bool tap=e.type==EventType.MouseDown && hit.Contains(e.mousePosition);
                RectFill(hit.x,hit.y,hit.width,hit.height,Lime);
                Center(hit.x,hit.y,hit.width,hit.height,"Strike   ·   "+Bind(EdgeAction.Punch),22,Ink);
                if(tap){StrikeNow();e.Use();}
            }
            if(Button(x+26,y+532,485,51,"Back to wardrobe")){ResetAtelier();ShowModel();}
        }
    }
}
