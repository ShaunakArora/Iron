using UnityEngine;
namespace Overlook {
    // A model viewer and slow motion technique preview. It never sends a command.
    public sealed partial class RoofDuel {
        static readonly string[] SignatureKeys={"backkick","uppercut","knee","sidekick"};
        static readonly string[] Reel={"","jab","cross","hook","kick","sweep","finish","airkick","airjab","riposte","slipL","slipR","drive","pull","headHit","bodyHit","lowHit","weapon"};
        static readonly string[] ReelTitles={"Signature","Lead jab","Cross","Hook","Front kick","Sweep","Finisher","Flying kick","Air jab","Return cross","Slip left","Slip right","Drive forward","Pull back","High reaction","Body reaction","Low reaction","Weapon art"};
        int reelIndex;
        float turntable,angleWanted,takeClock;
        bool inspect,slow,playing,held;
        string MoveKey=>reelIndex==Reel.Length-1?WeaponArt.Keys[browse%4]:reelIndex==0?WeaponArt.Keys[browse%4]:Reel[reelIndex];
        string MoveText=>reelIndex==Reel.Length-1?WeaponArt.Title(MoveKey):reelIndex==0?Roster.Styles[browse%4]:ReelTitles[reelIndex].ToUpperInvariant();
        void ResetAtelier(){
            inDrill=false;playing=held=inspect=slow=false;turntable=angleWanted=takeClock=0;reelIndex=0;
        }
        void StartReel(){
            if(!playing && angleWanted==0)angleWanted=45;
            StopPreview();playing=true;held=false;inspect=false;takeClock=0;
            avatars[0].Set(new Fighter{action="idle",fz=-1},true);
        }
        void UpdateAtelier(float dt){
            turntable=Mathf.LerpAngle(turntable,angleWanted,1-Mathf.Exp(-13*dt));
            if(inDrill)DrillTick(dt);
            if(!playing)return;
            var clip=StrikeClips.Find(MoveKey);
            if(clip==null){playing=false;return;}
            if(!inDrill && !held)takeClock+=dt*(slow?18:60);
            int end=clip.length-1;
            if(takeClock>end+10)takeClock=0;
            int tick=Mathf.Min(Mathf.FloorToInt(takeClock),end);
            bool recovery=tick>=clip.contact;
            var f=new Fighter{action=recovery?"recover":MoveKey,frames=(recovery?end:clip.contact)-tick,
                lastHit=MoveKey,trail=recovery?Mathf.Max(0,clip.contact+7-tick):0,fx=0,fz=-1};
            if(MoveKey=="airkick" || MoveKey=="airjab"){
                float u=Mathf.Clamp01(takeClock/end);
                f.y=.66f*4*u*(1-u);
            }
            avatars[0].Set(f,false);
        }
        void PoseReelCamera(ref Vector3 goal,ref Vector3 target){
            bool airborne=playing && (MoveKey=="airkick" || MoveKey=="airjab");
            float height=inspect?1.695f:airborne?1.03f:playing ? .823f:.81f;
            float arm=(inspect?1.06f:airborne?5.68f:playing?5.12f:4.31f)*H/670f;
            // Convert the panel centre in virtual pixels into a camera ray.
            float off=269*2*Mathf.Tan(.5f*cam.fieldOfView*Mathf.Deg2Rad)*arm/H;
            var pivot=Quaternion.Euler(0,turntable,0);
            goal=new Vector3(0,height+(inspect ? .028f:.087f),0)+pivot*Vector3.back*arm;
            target=new Vector3(0,height,0)+pivot*Vector3.left*off;
            if(keyLight)keyLight.transform.rotation=pivot*Quaternion.LookRotation(new Vector3(.66f,-.82f,.92f));
        }
        void AtelierPanel(float x,float y){
            float a=x+549;
            RectFill(a,y,489,55,Ink);
            if(Button(a+4,y+4,82,47,"- 30"))angleWanted-=30;
            if(Button(a+92,y+4,190,47,inspect?"Full body":"Portrait",inspect)){
                if(playing)ShowModel();
                inspect=!inspect;
            }
            if(Button(a+288,y+4,109,47,"Front"))angleWanted=0;
            if(Button(a+403,y+4,82,47,"+ 30"))angleWanted+=30;
            float row=y+487;
            if(speakerIndex>=0)return;
            RectFill(a,row,489,121,Ink);
            if(Button(a+5,row+6,53,46,"<")){reelIndex=(reelIndex+Reel.Length-1)%Reel.Length;StartReel();}
            if(Button(a+431,row+6,53,46,">")){reelIndex=(reelIndex+1)%Reel.Length;StartReel();}
            Center(a+62,row+6,365,46,MoveText,17,Paper);
            var clip=StrikeClips.Find(MoveKey);
            if(playing && clip!=null){
                RectFill(a+5,row+55,479,4,Panel);
                RectFill(a+5,row+55,479*Mathf.Clamp01(takeClock/(clip.length-1)),4,Blue);
                RectFill(a+5+479f*clip.contact/(clip.length-1),row+51,3,11,Lime);
            }
            if(Button(a+5,row+65,165,49,playing?(held?"Resume":"Pause"):"Play technique",true)){
                if(playing)held=!held;else StartReel();
            }
            if(Button(a+175,row+65,94,49,slow?"0.3x":"1x"))slow=!slow;
            if(Button(a+274,row+65,112,49,reelIndex>=10?"Peak":"Contact") && clip!=null){
                if(!playing)StartReel();
                held=true;takeClock=clip.contact;
            }
            if(Button(a+391,row+65,93,49,"Reset")){ResetAtelier();ShowModel();}
        }
    }
}
