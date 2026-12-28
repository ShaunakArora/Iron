using UnityEngine;

namespace Overlook {
    public sealed partial class RoofDuel {
        int rivalPick=1;
        bool coachWanted,steadyView;
        float pictureAt,contactTime=-10;
        readonly string[] strategies={
            "Medium-range cuts and measured counters.",
            "Quick, close-range lunges.",
            "Compact strikes and evasive movement.",
            "Long-reach sweeps and distance control."
        };
        void PracticeOptions(float u,float v){
            Type(u,v,946,48,"Blade Terrace",30,Paper,true);
            Type(u,v+53,946,34,"RONIN    "+Roster.Disciplines[equipped%4].ToUpperInvariant(),18,Blue,true);
            Type(u,v+96,942,27,"OPPONENT WEAPON",15,Grey,true);
            for(int i=0;i<4;i++){
                if(Button(u+i*241,v+132,232,53,Roster.Disciplines[i],rivalPick==i))rivalPick=i;
            }
            Type(u,v+192,946,38,strategies[rivalPick],18,Paper);
            Difficulty(u,v+244);
            if(Button(u+318,v+244,636,58,"Start weapon sparring",true)){
                coachWanted=false;Connect("bot");return;
            }
            Type(u,v+302,954,24,"Left/right: move. Primary attack and Style: blade. Kick: unarmed. Weapon: 50 focus.",16,Grey);
            if(Button(u,v+336,380,51,"Change Ronin loadout")){Switch(Page.Locker);return;}
            if(Button(u+398,v+336,550,51,"Controls")){Switch(Page.Controls);return;}
        }
        void ToggleCamera(float x,float y,float w){
            if(Button(x,y,w,49,steadyView?"Camera   ·   Steady":"Camera   ·   Cinematic")){
                steadyView=!steadyView;PlayerPrefs.SetInt("ote.steady",steadyView?1:0);PlayerPrefs.Save();
                if(steadyView){shake=0;contactTime=-10;}
            }
        }
        void OpeningHint(Fighter p,bool enabled,bool second,bool phone,ref string hint){
            if(p.opening>0 && mode=="bot"){
                hint=enabled?ActionKey(EdgeAction.Punch,second,phone,"Blade")+"   ·   COUNTER OPENING":"COUNTER OPENING";
            }else if(p.opening>0){
                string key=ActionKey(EdgeAction.Punch,second,phone,"Jab");
                hint=enabled?key+"   ·   RETURN CROSS":"RETURN CROSS READY";
            }else if(p.action=="riposte")hint="RETURN CROSS";
            else if(p.action=="dash")hint="DODGE";
            else if(p.bot && p.telegraph=="special")hint="INCOMING   ·   "+Roster.Styles[p.look%4];
        }
        void CoachHUD(float cx){
            var you=state.players[Mine];var bot=state.players[1-Mine];
            if(you.action=="hang" || you.action=="caught")return;
            bool warn=bot.telegraph=="kick" || bot.action=="kick";
            float eta=bot.action=="kick"?bot.frames:bot.wait+16;
            float elapsed=Mathf.Min(3,(Time.unscaledTime-pictureAt)*60);
            float ticks=Mathf.Clamp(eta-elapsed,0,50);
            float x=cx-207,y=H-179;
            RectFill(x,y,414,94,Ink);
            string button=touch?"Dodge":Bind(EdgeAction.Dodge);
            string call=you.opening>0?(touch?"Jab":Bind(EdgeAction.Punch))+"   ·   RETURN CROSS":
                you.action=="riposte"?"RETURN CROSS":you.action=="stun"?"Hit. Dodge a little earlier":
                you.action=="dash"?"Watch for the opening":
                bot.action=="recover" && bot.lastHit=="kick" && you.dash>0 && you.action=="idle" && you.balance==0?"Safe. Try a slightly later dodge":
                warn?(ticks<=7?button+"   ·   DODGE NOW":"Dodge when the marker reaches gold"):
                bot.action=="stun"?"Landed! Reset your stance":"Stay close and face the kick";
            Center(x+2,y+5,410,31,call,17,Paper);
            RectFill(x+20,y+46,374,6,Panel);
            RectFill(x+20+374*.86f,y+42,374*.1f,14,Lime);
            if(warn)RectFill(x+18+374*(1-ticks/50),y+39,4,20,Paper);
            Center(x,y+61,414,27,"PERFECT DODGES   "+you.slips+"   ·   RETURNS LANDED   "+you.returns,14,Blue);
        }
        // Keep screen right aligned with world +X in live play. No client time scaling.
        // Fit both subjects, including jumps, inside the central view beneath the scoreboard.
        void FightFraming(Vector3 a,Vector3 b,ref Vector3 eye,ref Vector3 aim,ref float rate){
            float dx=Mathf.Abs(a.x-b.x),dz=Mathf.Abs(a.z-b.z);
            float spread=Mathf.Sqrt(dx*dx+dz*dz);
            float rise=Mathf.Max(0,Mathf.Max(a.y,b.y));
            float low=Mathf.Min(0,Mathf.Min(a.y,b.y));
            var focus=(a+b)*.5f;
            focus.y=1.15f+.5f*(rise+low);
            float pulse=steadyView?0:Mathf.Sin(Mathf.PI*Mathf.Clamp01((Time.time-contactTime)/.33f));
            float tiltAngle=steadyView?32:Mathf.Lerp(10,34,Mathf.Clamp01((dz+.5f*spread-1.4f)/5));
            tiltAngle-=pulse*1.6f;
            var forward=Quaternion.Euler(tiltAngle,0,0)*Vector3.forward;
            float halfY=Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad);
            float aspect=Mathf.Max(.45f,cam.aspect);
            float room=steadyView?7.65f:Mathf.Lerp(4.7f,7.2f,Mathf.Clamp01(spread/6))-.36f*pulse;
            float distance=room;
            Vector3 vertical=Vector3.Cross(forward,Vector3.right);
            for(int i=0;i<2;i++){
                var off=(i==0?a:b)-focus;
                float side=(Mathf.Abs(off.x)+.87f)/(halfY*aspect*(touch && !Shared ? .63f:.86f));
                for(int j=0;j<2;j++){
                    Vector3 v=off+Vector3.up*(j==0?-.08f:2.06f);
                    float y=Vector3.Dot(v,vertical);
                    float extent=Mathf.Abs(y)/(halfY*(y>0 ? .57f:.72f));
                    float bound=Mathf.Max(extent,side)-Vector3.Dot(v,forward)+.4f;
                    distance=Mathf.Max(distance,bound);
                }
            }
            aim=focus;
            eye=focus-forward*distance;
            rate=steadyView?9:13;
        }
    }
}
