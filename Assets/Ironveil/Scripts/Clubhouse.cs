using UnityEngine;
namespace Overlook {
    public sealed partial class RoofDuel {
        void Paragraph(float x,float y,float w,float h,string words,int size,Color ink){
            label.wordWrap=true;
            Type(x,y,w,h,words,size,ink,false,TextAnchor.UpperLeft);
            label.wordWrap=false;
        }
        void TitleScreen(){
            if(reading){ChapterResults();return;}
            float x=(W-1040)/2,y=(H-608)/2;
            if(page!=Page.Home && page!=Page.Locker)TitleBackdrop(true);
            if(wire!=null || retrying){
                RectFill(x+224,y+186,592,220,Ink);
                Center(x+224,y+208,592,65,retries>0?"RECONNECTING   "+retries+" OF 2":"CONNECTING…",26,Lime);
                if(Button(x+292,y+299,456,62,"Cancel"))Close();
                return;
            }
            RectFill(0,0,W,H,page==Page.Locker?new Color(0,0,0,.07f):Tint);
            if(page==Page.Locker){Locker(x,y);return;}
            if(page==Page.Home){FrontDoor(x,y);return;}
            RectFill(x,y,1040,608,Ink);RectFill(x+32,y+84,975,1,Lime);Diamond(x+519,y+84,7,Lime);
            string title=page==Page.Settings?"Settings":page==Page.Online?"Multiplayer":page==Page.Awards?"Achievements":page==Page.Party?"Local versus":page==Page.Practice?"Training":page.ToString();
            Type(x+32,y+18,740,58,title,42,Paper,true);
            if(Button(x+835,y+22,170,53,"Main menu")){Switch(Page.Home);return;}
            float u=x+35,v=y+96;
            switch(page){
                case Page.Story:StoryMenu(u,v);break;
                case Page.Online:
                    Type(u,v+8,900,42,Roster.Label(equipped),28,Lime,true);
                    Type(u,v+72,410,32,"Player name",16,Grey);
                    alias=Field(u,v+107,434,49,alias,12);
                    if(Button(u,v+191,434,72,"Quick match",true)){Connect("quick");return;}
                    if(Button(u,v+277,434,61,"Create private room")){Connect("room");return;}
                    RectFill(u+475,v+80,1,261,new Color(.78f,.73f,.59f,.3f));
                    Type(u+520,v+72,421,32,"Invitation code",16,Grey);
                    room=Field(u+520,v+107,416,49,room,5).ToUpperInvariant();
                    if(Button(u+520,v+191,416,72,"Join room")){Connect("join");return;}
                    if(Button(u+520,v+277,416,61,"Change weapon")){Switch(Page.Locker);return;}
                    break;
                case Page.Practice:PracticeOptions(u,v);break;
                case Page.Controls:ControlsPanel(u,v);break;
                case Page.Credits:CreditsPanel(u,v);break;
                case Page.Awards:
                    for(int i=0;i<Badge.Length;i++){
                        float ax=u+i%2*489,ay=v+(i/2)*53;
                        bool won=(badges&(1<<i))!=0;
                        RectFill(ax,ay,472,50,Panel);
                        Type(ax+16,ay+2,435,27,(won?"[+]  ":"[  ]  ")+Badge[i],20,won?Lime:Grey,true);
                        Type(ax+16,ay+24,440,24,Goals[i],16,Paper);
                    }
                    break;
                case Page.Settings:
                    if(Button(u,v,280,55,touch?"Input: Touch":"Input: Keys"))touch=!touch;
                    if(Button(u+300,v,296,55,voiceOn?"Victory voice: On":"Victory voice: Off")){
                        voiceOn=!voiceOn;SaveProfile();
                    }
                    if(Button(u+613,v,345,55,"Save settings",true)){
                        PlayerPrefs.SetString("edge.name",alias);PlayerPrefs.SetInt("ote.quality",qualityMode);PlayerPrefs.SetInt("ote.grass",qualityMode==0?0:1);
                        PlayerPrefs.SetInt("ote.touch",touch?1:0);SaveProfile();Switch(Page.Home);return;
                    }
                    Type(u,v+76,900,30,"Graphics",18,Grey,true);
                    for(int i=0;i<3;i++){
                        if(Button(u+321*i,v+112,309,49,Presets[i],i==qualityMode)){
                            ApplyGraphics(i);PlayerPrefs.SetInt("ote.quality",i);PlayerPrefs.SetInt("ote.grass",i==0?0:1);PlayerPrefs.Save();
                        }
                    }
                    Type(u,v+264,450,30,"Player name",16,Grey);
                    alias=Field(u,v+302,470,52,alias,12);
                    ToggleCamera(u,v+180,470);
                    if(Button(u+489,v+180,469,49,"Controls")){Switch(Page.Controls);return;}
                    break;
                case Page.Party:PartyMenu(u,v);break;
            }
            if(issue!="")Paragraph(x+35,y+551,963,52,issue,17,Red);
        }
        void Difficulty(float x,float y){
            if(Button(x,y,298,58,"Difficulty   ·   "+Levels[difficultyIndex].ToUpperInvariant()+"   >"))
                difficultyIndex=(difficultyIndex+1)%Levels.Length;
        }
        void StoryMenu(float x,float y){
            for(int i=0;i<4;i++){
                string tag=i<cleared?" +":i>cleared?"  LOCKED":"";
                if(Button(x+i*244,y,232,52,"CHAPTER "+(i+1)+tag,i==chapter) && i<=cleared){chapter=i;issue="";}
            }
            Type(x,y+67,938,51,Chapters[chapter],30,Paper,true);
            Type(x,y+121,948,35,"RONIN   ·   "+Roster.Disciplines[equipped%4].ToUpperInvariant(),18,Blue,true);
            Paragraph(x,y+170,946,125,Before[chapter],19,Paper);
            Type(x,y+293,953,39,(chapter<cleared?"COLLECTED   ·   ":"REWARD   ·   ")+Prize[chapter],18,Lime,true);
            Difficulty(x,y+365);
            if(chapter<cleared && Button(x+316,y+365,273,58,"Read ending")){reading=true;}
            if(Button(x+609,y+365,340,58,chapter<cleared?"Replay fight":"Begin fight",true))Connect("story");
        }
        bool reading;
        Texture2D[] weaponCards;
        void LoadWeaponCards(){
            if(weaponCards!=null)return;
            weaponCards=new Texture2D[4];
            for(int i=0;i<4;i++)weaponCards[i]=Resources.Load<Texture2D>("Weapon"+Roster.Disciplines[i]);
        }
        void Locker(float x,float y){
            if(inDrill){DrillPanel(x,y);return;}
            AtelierPanel(x,y);
            RectFill(x,y,537,608,Ink);
            RectFill(x,y,537,5,Lime);
            Type(x+26,y+18,300,54,"Ronin loadout",25,Paper,true);
            if(Button(x+325,y+19,185,51,"Timing drill")){BeginDrill();return;}
            LoadWeaponCards();
            for(int i=0;i<4;i++){
                float at=x+24+i*124;
                bool chosen=browse%4==i;
                RectFill(at,y+88,115,133,chosen?new Color(.23f,.20f,.15f,1):Panel);
                if(weaponCards[i])GUI.DrawTexture(new Rect(at+3,y+89,109,101),weaponCards[i],ScaleMode.ScaleToFit,true);
                if(Button(at,y+190,115,31,Roster.Disciplines[i],chosen)){browse=i;ShowModel();}
                if(GUI.Button(new Rect(at,y+89,115,101),GUIContent.none,GUIStyle.none)){browse=i;ShowModel();}
                if(chosen)RectFill(at,y+88,115,2,Lime);
            }
            var move=FieldRules.Get(WeaponArt.Keys[browse%4]);
            Type(x+25,y+228,485,32,"Damage  "+(move.versusDamage+Roster.RankBonus(browse))+"     Reach  "+move.versusReach.ToString("0.0")+" m     Wind-up  "+move.startup+"f (offline)",16,Blue,true);
            Paragraph(x+25,y+264,485,42,Bio[browse%4],16,Grey);
            for(int i=0;i<3;i++){
                int id=browse%4+4*i;
                string tag=equipped==id?"   ·   EQUIPPED":Roster.Unlocked(id,UnlockProgress)?"   ·   Available":"   ·   "+Roster.Requirement(id);
                string rank=i==0?"Standard":i==1?"Adept":"Master";
                if(Button(x+25,y+311+52*i,485,45,rank+tag,browse==id)){browse=id;ShowModel();}
            }
            if(Roster.Unlocked(browse,UnlockProgress)){
                if(Button(x+25,y+480,284,60,equipped==browse?"Equipped":"Equip",true)){
                    equipped=browse;if(!tournament)costumes[0]=equipped;SaveProfile();
                }
            }else Center(x+25,y+480,284,60,Roster.Requirement(browse),18,Grey);
            if(Button(x+328,y+480,182,60,"Back")){Switch(Page.Home);return;}
            if(Button(x+25,y+550,485,43,voiceOn?"Preview victory line":"Victory voice off   ·   Tap to enable")){
                ShowModel();
                if(!voiceOn){voiceOn=true;SaveProfile();}
                speakerIndex=0;clipIndex=0;lineTime=Time.time;spoken=false;
                lineSource.Stop();
            }
            if(caption!="")Center(x+540,y+546,503,44,Roster.Dialogue[clipIndex],19,Paper);
        }
        void PartyMenu(float x,float y){
            if(!tournament){
                if(Button(x,y,278,53,"Players   ·   "+count+"   >"))count=count==4?2:count+1;
                Type(x+302,y,651,53,"Blade Terrace",19,Paper,true);
                for(int i=0;i<count;i++){
                    float v=y+74+i*67;
                    Type(x,v,64,51,"P"+(i+1),18,Blue,true);
                    friends[i]=Field(x+62,v,302,51,friends[i],12);
                    if(Button(x+382,v,571,51,Roster.Label(costumes[i])+"     >"))costumes[i]=Roster.Next(costumes[i],UnlockProgress);
                }
                Type(x,y+327,930,31,"Two keyboard layouts or two gamepads    •    See Controls for moves",16,Grey);
                if(Button(x,y+365,450,60,"Create tournament",true)){StartParty();return;}
                if(count==2 && Button(x+476,y+365,476,60,"Versus   ·   First to 3")){
                    left=0;right=1;Connect("shared");
                }
                return;
            }
            Type(x,y,947,44,finished?"TOP SCORE   ·   "+PartyLeaders():"UP NEXT   ·   "+friends[left]+"  vs  "+friends[right],23,Lime,true);
            for(int i=0;i<count;i++){
                float v=y+68+i*62;
                RectFill(x,v,950,53,Panel);
                Type(x+19,v,314,53,friends[i],20,Paper,true);
                Type(x+337,v,440,53,Roster.Label(costumes[i]),17,Grey);
                Type(x+802,v,130,53,scores[i]+" wins",19,Blue,true);
            }
            if(!finished){
                Type(x,y+319,939,34,"P1  "+friends[left]+"   ·   P2  "+friends[right],17,Paper);
                if(Button(x,y+366,515,58,"Start next round",true)){Connect("party");return;}
            }
            if(Button(x+547,y+366,403,58,finished?"New tournament":"End tournament"))tournament=false;
        }
        void ChapterResults(){
            float x=(W-888)/2,y=(H-468)/2;
            RectFill(x,y,888,468,Ink);
            RectFill(x,y,888,6,Lime);
            bool party=!reading && mode=="party";
            bool won=reading || state.winner==state.me;
            string title=party?(state.winner==state.players[0].id?state.players[0].name:state.players[1].name)+" takes the point":won?Chapters[chapter]:"Try again";
            Type(x+35,y+26,819,60,title,33,Lime,true);
            string story=party?(finished?"The tournament is over. Top score goes to "+PartyLeaders()+".":"Pass the controls to "+friends[left]+" and "+friends[right]+"."):
                won?After[chapter]:"Your progress is safe. Try a quick jab before the opponent winds up. Use a timed dodge and jab to answer a heavy strike.";
            Paragraph(x+35,y+107,816,116,story,20,Paper);
            if(!party && won)Type(x+35,y+227,818,30,chapter<3?"Next chapter: "+Places[chapter+1]:"Main story complete • Explore the valley",17,Lime,true);
            if(!party && won)Type(x+35,y+254,818,42,(firstClear && !reading?"UNLOCKED":"COLLECTED")+"   ·   "+Prize[chapter],19,Blue,true);
            if(!reading && awarded!="")Type(x+35,y+301,817,39,"Earned   ·   "+awarded,17,Paper);
            if(reading){if(Button(x+35,y+364,818,66,"Return to chapters",true))reading=false;return;}
            if(party){if(Button(x+35,y+364,818,66,"View standings",true))Close();return;}
            if(Button(x+35,y+364,505,66,won?"Return to valley":"Retry fight",true)){
                if(!won){wantStart=true;return;}
                Close();if(chapter<3)chapter++;return;
            }
            if(Button(x+556,y+364,297,66,won?"View loadout":"Return to valley")){Close();if(won)Switch(Page.Locker);}
        }
    }
}
