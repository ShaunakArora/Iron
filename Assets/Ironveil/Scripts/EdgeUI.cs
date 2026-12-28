using UnityEngine;

namespace Overlook {
    public sealed partial class RoofDuel {
        static readonly Color Ink=new Color(.041f,.044f,.060f,.95f),Panel=new Color(.096f,.096f,.121f,.87f),
            Paper=SkyDeck.Hex("F7F2E6"),Grey=SkyDeck.Hex("C0CBCE"),Lime=SkyDeck.Hex("E8C57D"),
            Blue=SkyDeck.Hex("AFD9C8"),Red=SkyDeck.Hex("ED766C"),Tint=new Color(.018f,.024f,.043f,.57f);
        readonly float[] delayedLife={1,1},pingAt={0,0};
        readonly int[] lastLife={120,120};
        static readonly string[] Moves={"jab","kick","grab","guard","dash","jump","special","weapon"};
        static readonly string[] Keys={"JAB","KICK","GRAB","COUNTER","DODGE","JUMP","STYLE","WEAPON"};
        // Keep touch hit tests, nameplates and the visible HUD in the same safe rectangle.
        Rect Viewport {
            get {
                var area=Screen.safeArea;
                return area.width>0 && area.height>0?area:new Rect(0,0,Screen.width,Screen.height);
            }
        }
        float Scale=>Mathf.Max(.1f,Mathf.Min(Viewport.width/1120f,Viewport.height/670f));
        float W=>Viewport.width/Scale;
        float H=>Viewport.height/Scale;
        Vector2 ToHUD(Vector2 device){
            var area=Viewport;
            return new Vector2(device.x-area.xMin,area.yMax-device.y)/Scale;
        }
        Rect MenuRect=>new Rect(W-75,193,51,43);
        GUIStyle label,edit;

        void RectFill(float x,float y,float w,float h,Color c){
            GUI.color=c;
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        static string CleanCaption(string text)=>text==null?"":text.IndexOf(" /")<0?text:System.Text.RegularExpressions.Regex.Replace(text,@"[ \t]+/[ \t]+","  •  ");
        void Type(float x,float y,float w,float h,string text,int size,Color col,bool heavy=false,TextAnchor align=TextAnchor.MiddleLeft){
            text=CleanCaption(text);
            bool display=size>=24 && headingFont!=null;
            label.font=display?headingFont:bodyFont;
            label.fontSize=size;label.fontStyle=heavy && !display?FontStyle.Bold:FontStyle.Normal;
            label.normal.textColor=col;label.alignment=align;
            GUI.Label(new Rect(x,y,w,h),text,label);
        }
        void Center(float x,float y,float w,float h,string text,int size,Color c){
            Type(x,y,w,h,text,size,c,true,TextAnchor.MiddleCenter);
        }
        bool Button(float x,float y,float w,float h,string name,bool key=false){
            name=CleanCaption(name);
            var r=new Rect(x,y,w,h);
            bool over=r.Contains(Event.current.mousePosition);
            var bronze=new Color(.87f,.74f,.53f,over? .88f:.38f);
            if(key || over){
                RectFill(x,y,w,h,key?(over?Paper:Lime):new Color(.32f,.29f,.21f,.8f));
                RectFill(x+3,y+3,w-6,1,key?new Color(.29f,.19f,.08f,.45f):bronze);
            }else RectFill(x,y,w,h,new Color(.10f,.15f,.15f,.77f));
            RectFill(x,y+h-1,w,1,key?Paper:bronze);
            int size=h>=60?20:h>=42?17:15;
            var face=bodyFont;
            label.font=face;label.fontSize=size;label.fontStyle=FontStyle.Bold;
            while(size>11 && label.CalcSize(new GUIContent(name)).x>w-14)label.fontSize=--size;
            Center(x+3,y,w-6,h,name,size,key?Ink:over?Lime:Paper);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }
        string Field(float x,float y,float w,float h,string text,int count){
            var bounds=new Rect(x,y,w,h);
            RectFill(x,y,w,h,SkyDeck.Hex("142120"));
            RectFill(x,bounds.yMax-1f,w,1,SkyDeck.Hex("AB946A"));
            return GUI.TextField(bounds,text,count,edit);
        }
        void OnGUI(){
            if(shuttingDown || avatars==null || !cam)return;
            if(label==null){
                label=new GUIStyle(GUIStyle.none){wordWrap=false,clipping=TextClipping.Clip};
                edit=new GUIStyle(GUI.skin.textField){fontSize=18,padding=new RectOffset(12,10,0,0),alignment=TextAnchor.MiddleLeft};
                edit.font=bodyFont;edit.normal.textColor=edit.focused.textColor=Paper;
                edit.normal.background=edit.focused.background=edit.hover.background=null;
            }
            Matrix4x4 old=GUI.matrix;
            var safe=Viewport;
            GUI.matrix=old*Matrix4x4.TRS(new Vector3(safe.x,Screen.height-safe.yMax,0),Quaternion.identity,new Vector3(Scale,Scale,1));
            if(inWorld)WorldHUD();
            else if(state==null)TitleScreen();
            else if(state.phase=="lobby" || state.phase=="results")RoomPanel();
            else {
                FightHUD();
                if(pause)PauseScreen();
            }
            GUI.matrix=old;
        }
        void RoomPanel(){
            if(state.phase=="results" && (mode=="story" || mode=="party")){ChapterResults();return;}
            float x=W/2-350,y=H/2-226;
            TitleBackdrop(true);RectFill(x,y,700,452,Ink);RectFill(x+30,y,640,2,Lime);
            bool results=state.phase=="results",host=state.owner==state.me;
            Fighter a=state.players[0],b=state.players.Length==2?state.players[1]:null;
            string winner=state.winner==a.id?a.name:b?.name;
            Center(x,y+27,700,63,results?winner+" wins!":state.quick?"QUICK MATCH":"ROOM    "+state.code,41,Lime);
            Center(x,y+91,700,38,results?"Rounds   ·   Perfect dodges   ·   Returns landed":state.quick?"Looking for a rival…":"Share this room code with your rival.",18,Grey);
            for(int i=0;i<2;i++){
                var p=state.players.Length>i?state.players[i]:null;
                float ty=y+152+i*65;
                RectFill(x+34,ty,632,58,Panel);
                Type(x+52,ty,350,58,p==null?"Waiting for player...":p.name+(p.id==state.me?"   (you)":""),21,i==0?Blue:Red,true);
                if(p!=null)Type(x+385,ty,260,58,results?p.wins+"   ·   "+p.slips+"   ·   "+p.returns:Roster.Label(p.look),18,Paper,true,TextAnchor.MiddleRight);
            }
            bool waiting=results && state.ready!=null && System.Array.IndexOf(state.ready,state.me)>=0;
            if(waiting || (!results && (!host || b==null)))
                Center(x+30,y+305,430,68,waiting?"Waiting for rematch":host?"Waiting for a rival":"Waiting for leader",20,Grey);
            else if(Button(x+32,y+305,430,68,results?"Rematch":"Start duel",true))wantStart=true;
            if(Button(x+475,y+305,192,68,"Leave")){Close();return;}
            if(!results && wire!=null && latency>=0)Center(x,y+395,700,29,"Round trip   "+latency+" ms",16,Grey);
            if(results)Center(x,y+395,700,29,awarded==""?"Session wins     "+a.sets+"   to   "+(b==null?0:b.sets):"Earned   ·   "+awarded,16,Grey);
        }
        Rect TouchRect(int i){
            switch(i){
                case 0:return new Rect(W-144,H-198,116,77);
                case 1:return new Rect(W-270,H-198,116,77);
                case 2:return new Rect(W-270,H-286,116,77);
                case 3:return new Rect(W-270,H-110,116,77);
                case 4:return new Rect(W-144,H-110,116,77);
                case 5:return new Rect(W-144,H-286,116,77);
                case 6:return new Rect(W-144,H-374,116,77);
                default:return new Rect(W-270,H-374,116,77);
            }
        }
        void Status(int i){
            Fighter p=state.players[i];
            Color c=i==0?Blue:Red;
            float width=W*.5f-130,x=i==0?34:W-34-width,y=22;
            bool right=i==1;
            RectFill(x-8,y-5,width+16,98,new Color(.018f,.036f,.034f,.84f));
            Type(x,y,width,34,p.name+"   ·   "+Roster.Disciplines[p.look%4],22,Paper,true,right?TextAnchor.MiddleRight:TextAnchor.MiddleLeft);
            for(int n=0;n<state.target;n++)Diamond(right?x+11+n*20:x+width-11-n*20,y+15,10,n<p.wins?Lime:Grey*.46f);
            float hp=width*Mathf.Clamp01(p.hp/120f),focus=width*Mathf.Clamp01(p.focus/100f);
            if(Event.current.type==EventType.Repaint){
                if(lastLife[i]>p.hp)pingAt[i]=Time.unscaledTime+.16f;
                if(p.hp>lastLife[i] || state.phase=="countdown")delayedLife[i]=p.hp/120f;
                if(Time.unscaledTime>=pingAt[i])delayedLife[i]=Mathf.MoveTowards(delayedLife[i],p.hp/120f,Time.unscaledDeltaTime*.81f);
                lastLife[i]=p.hp;
            }
            float chip=width*delayedLife[i];
            RectFill(x,y+38,width,14,Panel);
            RectFill(right?x+width-chip:x,y+38,chip,14,SkyDeck.Hex("A53B45"));
            RectFill(right?x+width-hp:x,y+38,hp,14,p.hp<=25?Red:c);
            RectFill(right?x+width-hp:x,y+38,hp,2,new Color(1,.9f,.75f,.55f));
            if(Match && p.combo>0 && p.window>0)
                Type(x,y+92,width,24,p.combo+(p.combo==1?"  HIT":"  HITS"),18,Lime,true,right?TextAnchor.MiddleRight:TextAnchor.MiddleLeft);
            RectFill(x,y+54,width,1,Lime);
            RectFill(x,y+60,width,4,Panel);RectFill(right?x+width-focus:x,y+60,focus,4,p.focus>=50?Lime:Grey);
            RectFill(x+width*.5f,y+58,2,8,Ink);
            string line=p.hp+" HP   ·   "+p.focus+" focus"+(p.focus>=50?"    "+WeaponArt.Title(WeaponArt.Keys[p.look%4]):"");
            if(localFight!=null && p.focus==100)line=p.hp+" HP   ·   FULL FOCUS    Weapon art +12";
            Type(x,y+67,width,24,line,15,p.focus>=50?Lime:Grey,false,right?TextAnchor.MiddleRight:TextAnchor.MiddleLeft);
            if(right)x+=width-376;
            string action=p.action;
            bool enabled=Shared || i==Mine;
            bool second=Shared && i==1;
            bool phone=touch && !Shared;
            string hint="";
            if(action=="hang")hint=enabled?ActionKey(EdgeAction.Jump,second,phone,"Jump")+"   ·   SAVE NOW":"HANGING";
            else if(action=="caught")hint=enabled && p.guard==0?ActionKey(EdgeAction.Guard,second,phone,"Counter")+"   ·   REVERSE":"GRABBED";
            else if(p.bot && !string.IsNullOrEmpty(p.telegraph))hint="INCOMING   ·   "+(p.telegraph=="special" && localFight!=null?WeaponArt.Title(WeaponArt.Keys[p.look%4]).ToUpperInvariant():p.telegraph.ToUpperInvariant());
            else if(enabled && p.combo>0){
                string light=ActionKey(EdgeAction.Punch,second,phone,"Jab");
                string heavy=ActionKey(EdgeAction.Kick,second,phone,"Kick");
                hint=p.combo==1?light+"   CROSS   ·   "+heavy+"   SWEEP":light+"   HOOK   ·   "+heavy+"   FINISH";
            }else if(enabled && p.y>.15f && action=="idle")hint=(ActionKey(EdgeAction.Kick,second,phone,"Kick"))+"   ·   AIR KICK";
            OpeningHint(p,enabled,second,phone,ref hint);
            if(enabled && localFight!=null && localFight.OfferVault(p))
                hint=ActionKey(EdgeAction.Jump,second,phone,"Jump")+"   ·   LANTERN VAULT";
            if(hint!="" && Match){
                RectFill(x,y+118,376,39,c);
                Center(x,y+118,376,39,hint,17,Ink);
                if(p.opening>0)RectFill(x,y+157,376*Mathf.Clamp01(p.opening/27f),5,Lime);
                else if(p.combo>0)RectFill(x,y+157,376*Mathf.Clamp01(p.window/31f),5,Lime);
            }
        }
        void FightHUD(){
            if(StageLoading){
                Center(W*.5f-230,H*.5f-32,460,64,"Entering "+(mode=="bot"?"Blade Terrace":ArenaTitles[stageIndex])+"…",28,Paper);
                if(Button(W*.5f-98,H*.5f+50,196,44,"Cancel"))Close();
                return;
            }
            if(Match && state.players[0].look==state.players[1].look){
                for(int i=0;i<2;i++){
                    var p=cam.WorldToScreenPoint(avatars[i].Center+Vector3.up*1.27f);
                    if(p.z<=0)continue;
                    var point=ToHUD(p);float tx=point.x-23,ty=point.y-14;
                    RectFill(tx,ty,46,27,Ink);
                    Center(tx,ty,46,27,Shared?"P"+(i+1):Mine==i?"YOU":"VS",14,i==0?Blue:Red);
                }
            }
            Status(0);Status(1);
            float cx=W/2;
            RectFill(cx-94,23,188,89,Panel);
            Center(cx-94,26,188,28,(state.kind=="bot"?(state.difficulty??"easy").ToUpperInvariant()+"   ·   ":"")+"ROUND "+state.round,15,Grey);
            Center(cx-94,50,188,55,Mathf.CeilToInt(state.left).ToString("00"),41,state.left<=15?Red:Paper);
            if(wire!=null && latency>=0)Center(cx-80,110,160,20,latency+" ms",14,latency>170?Red:Grey);
            if(state.phase=="countdown"){
                if(arenaWanted!="" && failedScenes.Contains(arenaWanted))Center(cx-275,H/2+73,550,38,"Stage unavailable",18,Paper);
                RectFill(cx-186,H/2-68,372,128,Panel);
                Center(cx-186,H/2-64,372,71,Mathf.CeilToInt(state.pause/60f).ToString(),55,Lime);
                Center(cx-186,H/2+5,372,40,state.target==1?"ONE ROUND":"FIRST TO "+state.target+" ROUNDS",19,Paper);
            }else if(state.phase=="intermission"){
                string result=state.winner==0?"DRAW":(state.players[0].id==state.winner?state.players[0].name:state.players[1].name)+" takes the round";
                RectFill(cx-320,H-139,640,123,Panel);
                Center(cx-263,H-135,526,30,state.cue=="ko"?"KNOCKOUT":"TIME",18,Lime);
                Center(cx-263,H-106,526,41,result,26,Paper);
                Center(cx-312,H-65,624,38,caption,20,Blue);
                return;
            }else if(Match){
                if(Time.time<messageEnd && message!="" && !state.coach){
                    RectFill(cx-142,133,284,47,Panel);
                    Center(cx-142,133,284,47,message,20,Lime);
                }
                Rect r=MenuRect;
                if(Button(r.x,r.y,r.width,r.height,"II")){pause=true;CleanInputs();}
            }
            if(touch && !Shared && Match){
                Vector2 center=stickId<0?new Vector2(141,H-149):stickOrigin;
                RectFill(center.x-65,center.y-65,130,130,Tint);
                RectFill(center.x+stick.x*53-21,center.y+stick.y*53-21,42,42,Blue);
                for(int j=0;j<Moves.Length;j++){
                    var b=TouchRect(j);
                    bool save=j==7 && state.players[Mine].focus>=50;
                    RectFill(b.x,b.y,b.width,b.height,save?Lime:Panel);
                    bool reply=j==0 && state.players[Mine].opening>0;
                    if(reply)RectFill(b.x,b.y,b.width,b.height,Lime);
                    Center(b.x,b.y,b.width,b.height,save?"WEAPON":reply?"RETURN":mode=="bot" && j==0?"BLADE":Keys[j],18,save || reply?Ink:Paper);
                }
            }
            if(Match && state.coach)CoachHUD(cx);
            else if(Match && state.left<=15){
                RectFill(cx-179,H-139,358,42,Panel);
                Center(cx-179,H-139,358,42,"WIN ON HEALTH AT THE BELL",16,Lime);
            }
        }
        void PauseScreen(){
            RectFill(0,0,W,H,Tint);
            if(worldControls){WorldControlsPanel();return;}
            float x=W/2-210,y=H/2-190;
            RectFill(x,y,420,380,Ink);
            ToggleCamera(x+27,y+295,366);
            if(Button(x+27,y+231,366,52,"Controls")){worldControls=true;return;}
            Center(x,y+12,420,63,localFight==null?"The match continues":"Paused",22,Lime);
            if(Button(x+27,y+84,366,60,"Resume",true)){pause=false;worldControls=false;CleanInputs();}
            if(Button(x+27,y+158,366,59,"Leave arena"))Close();
        }
    }
}
