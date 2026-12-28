using UnityEngine;

namespace Overlook {
    public sealed partial class RoofDuel {
        int mapTab;
        static readonly int[] InterviewOrder={KeeperSite,BoatSite,PotterSite};
        static readonly string[] Tasks={"Meet Hui at the hilltop kilns","Find Jun by the school gate","Meet Bo on the east quay","Meet Mei in the lantern market","Open the plate at the ferry bell"};
        static readonly string[] Evidence={"Hui   ·   Flame follows the oar.","Jun   ·   Two bridges","Bo   ·   Test the water with a reed first.","Mei   ·   The oar goes in the middle."};
        static readonly string[] Labels={"KILNS","SCHOOL","QUAY","MARKET","BELL"};
        static readonly Color Lake=new Color(.105f,.264f,.30f,1),Land=new Color(.106f,.163f,.165f,1);
        string CurrentPlace(){
            if(walkPos.x>28 && walkPos.x<46)return walkPos.z<0?"SOUTH BRIDGE":"NORTH BRIDGE";
            if(walkPos.z>51)return "NORTH RIDGE";
            if(walkPos.z< -31)return "SOUTHERN PASS";
            if(walkPos.x< -44)return "ASH FOREST";
            if(walkPos.x>93)return "BEACON HILLS";
            if(walkPos.x<=28)return "FOUR PATHS VALLEY";
            if(walkPos.z<0)return "LANTERN MARKET";
            if(walkPos.x<58)return "REED FERRY";
            return "POTTERS’ HILL";
        }
        void WorldHUD(){
            if(publicRoom){PublicRoomHUD();return;}
            if(reachMap){ReachHUD();return;}
            if(expedition && !questDrawer && !worldControls && !bagOpen){ReachHUD();return;}
            if(storyBrief){StoryBriefPanel();return;}
            if(questDialog!=""){QuestDialoguePanel();return;}
            if(questDrawer){QuestDrawer();return;}
            if(worldControls){WorldControlsPanel();return;}
            if(indoor>=0){IndoorHUD();return;}
            if(bagOpen){BagPanel();return;}
            if(supplyShop){SupplyPanel();return;}
            if(ferryDialog>=0){ConversationPanel();return;}
            if(journal){FerryMap();return;}
            if(FieldActive){FieldHUD();return;}
            if(weatherPanel && !racing){WeatherPopup();return;}
            var mission=CurrentMission();
            Vector3 dest=mission.point;
            RefreshGuide();
            MissionHUD(mission);
            if(racing){
                float elapsed=Time.unscaledTime-courseStart;
                Type(24,98,480,26,elapsed<0?"Get ready "+Mathf.CeilToInt(-elapsed):"Time "+Seconds(elapsed)+"   ·   Best "+Seconds(courseBest),16,Lime,true);
            }
            CupOverlay();
            float mx=W-246;
            RectFill(mx,22,222,172,new Color(.025f,.035f,.04f,.85f));
            DrawPlan(mx+8,30,206,134,false);
            Type(mx+12,166,205,23,"N",13,Paper,true);
            if(racing){
                if(Button(mx,204,222,48,"End run")){CancelCourse();return;}
            }else{
                if(Button(mx,204,108,36,"Map  "+Bind(EdgeAction.Map))){journal=true;return;}
                if(Button(mx+114,204,108,36,"Quests  "+Bind(EdgeAction.Weapon))){OpenQuestDrawer();return;}
                if(Button(mx,246,108,36,"Controls")){OpenWorldControls();return;}
                if(Button(mx+114,246,108,36,"Inventory")){bagOpen=true;walkVelocity=Vector3.zero;return;}
                if(Button(mx,330,222,37,"Regional map")){reachMap=true;return;}
                if(Button(mx,288,108,36,"Main menu")){Switch(Page.Home);return;}
            }
            if(mission.route){
                var vector=guide-walkPos;
                float delta=Mathf.DeltaAngle(worldYaw,Mathf.Atan2(vector.x,vector.z)*Mathf.Rad2Deg);
                string heading=Mathf.Abs(delta)>144?"TURN BACK":delta>19?"RIGHT":delta< -19?"LEFT":"AHEAD";
                float tx=(504+mx)/2;
                int metres=Mathf.RoundToInt((dest-walkPos).magnitude);
                ShadowText(tx-112,24,224,36,metres<3?"NEARBY":heading+"   "+metres+" m",18,Lime);
                MissionMarker(mission);
            }
            MissionToast();
            if(WorldActionLabel()!="" && !racing){
                if(InteractionPrompt(PromptTitle(),PromptVerb(),H-154)){WorldAction();return;}
            }
            string note=issue!=""?issue:Time.unscaledTime<noticeUntil?worldNotice:"";
            if(note!="" && !racing){
                RectFill(W/2-302,H-278,604,108,Ink);
                Paragraph(W/2-282,H-267,521,91,note,17,Paper);
                if(Button(W/2+246,H-270,46,42,"X")){noticeUntil=0;issue="";}
            }
            if(Time.time-fieldVictoryAt<3.0f)
                Center(W*.5f-275,H-228,550,43,Roster.Names[fieldVictoryLine/2]+"   ·   "+Roster.Dialogue[fieldVictoryLine%2],18,Lime);
            if(touch)WalkingPad();
            if(!racing)WeatherHUD();
        }
        void WalkingPad(){
                if(GUI.RepeatButton(new Rect(86,H-170,68,58),"UP"))worldTouch.y=1;
                if(GUI.RepeatButton(new Rect(16,H-107,68,58),"LEFT"))worldTouch.x=-1;
                if(GUI.RepeatButton(new Rect(86,H-107,68,58),"DOWN"))worldTouch.y=-1;
                if(GUI.RepeatButton(new Rect(156,H-107,68,58),"RIGHT"))worldTouch.x=1;
                if(Button(W-162,H-183,138,53,"Jump"))worldJump=true;
                if(Button(W-162,H-245,138,53,mounted?(autoRun?"Gallop on":"Gallop off"):(autoRun?"Run on":"Run off"),autoRun))autoRun=!autoRun;
                if(GUI.RepeatButton(new Rect(W-172,H-107,70,58),"TURN L"))worldYaw-=2;
                if(GUI.RepeatButton(new Rect(W-96,H-107,70,58),"TURN R"))worldYaw+=2;
            }
        void DrawPlan(float x,float y,float w,float h,bool large){
            float span=large?340:90,depth=large?212:58;
            float west=Mathf.Clamp(walkPos.x-span*.5f,-158,182-span);
            float north=Mathf.Clamp(walkPos.z+depth*.5f,-96+depth,116);
            float X(float world)=>x+(world-west)*w/span;
            float Y(float world)=>y+(north-world)*h/depth;
            void Dot(Vector3 p,float size,Color c){
                float a=X(p.x),b=Y(p.z);
                if(a<x || a>x+w || b<y || b>y+h)return;
                if(a-size*.5f<x || a+size*.5f>x+w || b-size*.5f<y || b+size*.5f>y+h)return;
                RectFill(a-size*.5f,b-size*.5f,size,size,c);
            }
            RectFill(x,y,w,h,Land);
            if(valleyChart)GUI.DrawTextureWithTexCoords(new Rect(x,y,w,h),valleyChart,
                new Rect((west+158)/340f,(north-depth+96)/212f,span/340f,depth/212f));
            if(large && mapTab==4)for(int i=0;i<4;i++){
                Vector3 site=RidgePoint(i);
                Dot(site,9,VisitedRidge(i)?Paper:Lime);
                float px=Mathf.Clamp(X(site.x)-48,x,x+w-96);
                RectFill(px,Y(site.z)+9,96,21,Ink);Center(px,Y(site.z)+9,96,21,RidgeNames[i],13,Paper);
            }
            float d=large?6:5;
            if(large && mapTab==1){
            Dot(MasterSite,d,Lime);
            for(int i=0;i<4;i++){
                Dot(ScrollSites[i],d,(scrolls&(1<<i))!=0?Grey:Blue);
                Dot(TrialSites[i],d,i<=cleared?Red:Grey);
            }
            }
            if(large && mapTab==0)for(int i=0;i<=BellSite;i++){
                var pos=SitePoint(i);
                Dot(pos,d+2,Lime);
            }
            if((!large && patrolQuest) || mapTab==2)for(int i=0;i<3;i++){
                Dot(PatrolHomes[i],d+4,PatrolWon(i)?Grey:Red);
                if(large && mapTab==2)Center(X(PatrolHomes[i].x)-44,Y(PatrolHomes[i].z)-27,88,20,"Patrol "+(i+1),13,Paper);
            }
            if(mapTab==3 || supplyTracked>=0){
                Dot(TraderSite,d+3,Lime);
                if(large && mapTab==3)Center(X(TraderSite.x)-45,Y(TraderSite.z)-26,90,20,"Yao",13,Paper);
                for(int i=0;i<3;i++){
                    if(HerbFound(i))continue;
                    Vector3 herb=HerbSites[i];Dot(herb,d+2,new Color(.60f,.85f,.53f));
                    if(large && mapTab==3)Center(X(herb.x)-48,Y(herb.z)-25,96,20,HerbNames[i],12,Paper);
                }
            }
            if(mapTab==4 || journeyTarget>=0){
                for(int i=0;i<3;i++){
                    if(i==2 && !hiddenFound && letterChoice==0)continue;
                    Vector3 p=HallDoor(i);Dot(p,d+3,Lime);
                    if(large && mapTab==4)Center(X(p.x)-44,Y(p.z)-26,88,21,i==0?"Tea house":i==1?"Temple":"Hermitage",13,Paper);
                }
                Dot(horsePos,d+2,Paper);
            }
            if(racing){
                for(int i=0;i<Gates.Length;i++){
                    Dot(Gates[i],i==checkpoint?10:5,i<checkpoint?Grey:i==checkpoint?Lime:Blue);
                    float gx=X(Gates[i].x),gy=Y(Gates[i].z);
                    if(large && gx>x+10 && gx<x+w-10 && gy>y+10 && gy<y+h-10)Center(gx-12,gy-18,24,16,(i+1).ToString(),11,Paper);
                }
            }
            // Clip every route mark in map coordinates; never rotate the global GUI matrix.
            for(int j=1;j<trailDots.Count;j++){
                var a=new Vector2(X(trailDots[j-1].x),Y(trailDots[j-1].z));
                var b=new Vector2(X(trailDots[j].x),Y(trailDots[j].z));
                int steps=Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(a,b)/3f),1,220);
                for(int k=0;k<=steps;k++){
                    var q=Vector2.Lerp(a,b,k/(float)steps);
                    if(q.x>=x+2 && q.x<=x+w-2 && q.y>=y+2 && q.y<=y+h-2)
                        RectFill(q.x-1,q.y-1,2.2f,2.2f,Lime);
                }
            }
            var mission=CurrentMission();
            Vector3 goal=mission.point;
            if(mission.route){Dot(goal,d+9,Lime);Dot(goal,d+5,Ink);Dot(goal,d,Lime);}
            Dot(walkPos,d+6,Ink);Dot(walkPos,d+2,Paper);
            Dot(walkPos+Quaternion.Euler(0,worldYaw,0)*Vector3.forward*(large?3:6),large?5:3,Paper);
        }
        void FerryMap(){
            RectFill(0,0,W,H,Tint);
            RefreshGuide();
            float x=(W-1050)/2,y=(H-602)/2;
            RectFill(x,y,1050,602,Ink);RectFill(x,y,1050,3,Lime);
            Type(x+27,y+14,360,56,CurrentPlace(),23,Paper,true);
            if(Button(x+393,y+16,100,46,"Ferry",mapTab==0))mapTab=0;
            if(Button(x+500,y+16,100,46,"School",mapTab==1))mapTab=1;
            if(Button(x+607,y+16,100,46,"Patrols",mapTab==2))mapTab=2;
            if(Button(x+714,y+16,100,46,"Supplies",mapTab==3))mapTab=3;
            if(Button(x+821,y+16,105,46,"Explore",mapTab==4))mapTab=4;
            if(Button(x+933,y+16,93,46,"Close")){journal=false;return;}
            DrawPlan(x+25,y+84,538,327,true);
            Type(x+26,y+418,538,27,"White: you   Gold: people   Blue: scrolls   Red: fights",14,Grey,true);
            Type(x+26,y+452,538,33,carrying?"Serve the tea before travelling":"FAST TRAVEL   ·   VISIT TO UNLOCK",15,Lime,true);
            for(int i=0;i<3;i++){
                float at=x+25+181*i;
                if(!carrying && !mounted && (knownStops&(1<<i))!=0){
                    if(Button(at,y+490,173,53,StopLabels[i])){Travel(i);return;}
                }else Center(at,y+490,173,53,StopLabels[i]+"   ·   -",15,Grey);
            }
            if(Button(x+25,y+550,255,32,"Track main story")){FollowSchool();SaveMissionSelection();journal=false;return;}
            Type(x+294,y+550,269,32,"Gold ring: active objective",14,Lime,true);
            float a=x+588;
            if(mapTab==0){
                Type(a,y+80,433,38,"THE TWELFTH NAME",23,Lime,true);
                Paragraph(a,y+127,435,56,recordChoice==0?"Find three witnesses on the east bank. Tap a name to follow it.":recordChoice==1?"Shen’s name is on the bell. You carry the amber seal.":"The guild mark is on the bell. You carry the jade seal.",17,Paper);
                for(int j=0;j<3;j++){
                    int i=InterviewOrder[j];
                    string row=(witnesses&(1<<i))!=0?Evidence[i]:ResidentNames[i]+"   ·   "+Labels[i];
                    if(Button(a,y+190+56*j,436,50,row,pinSite==i)){Track(i);return;}
                }
                if(Button(a,y+358,436,47,recordChoice!=0?"Visit the bell":"Ferry bell   ·   "+WitnessCount+" of 3",pinSite==BellSite)){
                    Track(BellSite);return;
                }
                if(Button(a,y+414,436,46,"Find Jun   ·   Timed run")){Track(RunnerSite);return;}
                if(recordChoice!=0){
                    if(Button(a,y+469,436,45,wearSeal?"Hide river seal":"Wear river seal")){
                        wearSeal=!wearSeal;StoreFerry();ApplySeal();
                    }
                }else if(Button(a,y+469,436,45,"Follow next clue",true)){Track(-1);return;}
            }else if(mapTab==2){
                PatrolJournal(a,y);
            }else if(mapTab==4){
                JourneyJournal(a,y);return;
            }else if(mapTab==3){
                SupplyJournal(a,y);
            }else{
                Type(a,y+80,435,38,"MAIN STORY",23,Lime,true);
                Paragraph(a,y+118,436,91,SchoolMission().title+". "+SchoolMission().detail,16,Paper);
                for(int i=0;i<4;i++){
                    float top=y+214+i*46;
                    Type(a,top,307,44,(i+1)+"   "+Places[i]+(i<cleared?"   ·   Done":i==cleared?"   ·   Current":"   ·   Locked"),18,Paper,true);
                    if((scrolls&(1<<i))!=0 && Button(a+315,top,121,41,"Read")){
                        Notice(Lore[i],20);journal=false;return;
                    }
                }
                if(Button(a,y+406,436,49,"Follow school story",true)){
                    FollowSchool();SaveMissionSelection();journal=false;return;
                }
                if(Button(a,y+466,212,49,"Story summary")){OpenStoryBrief();return;}
                if(Button(a+224,y+466,212,49,"Difficulty   ·   "+Levels[difficultyIndex]))difficultyIndex=(difficultyIndex+1)%Levels.Length;
            }
            if(Button(a,y+534,211,46,lush?"Grass   ·   Full":"Grass   ·   Low")){
                lush=!lush;valley.Detail(lush);PlayerPrefs.SetInt("ote.grass",lush?1:0);PlayerPrefs.Save();
            }
            if(Button(a+220,y+534,216,46,riverSound?"River   ·   On":"River   ·   Off")){
                riverSound=!riverSound;StoreFerry();
                if(riverSound && bankAudio.clip)bankAudio.Play();else bankAudio.Stop();
            }
        }
        void Track(int id){
            FollowSchool();pinSite=id;guideAt=0;followFerry=true;journal=false;StoreFerry();SaveMissionSelection();
            if(carrying)Notice("The tea takes priority. Your marker will switch after delivery.",5);
        }
        void ConversationPanel(){
            float x=W/2-426,y=H-258;
            RectFill(x,y,852,236,Ink);RectFill(x,y,852,3,Lime);
            string title=ferryDialog==BellSite?"REED FERRY   ·   THE BELL":ResidentNames[ferryDialog].ToUpperInvariant()+"   ·   "+Trades[ferryDialog];
            Type(x+25,y+11,667,40,title,21,Lime,true);
            Paragraph(x+25,y+60,797,79,response,18,Paper);
            if(Button(x+714,y+13,116,39,"Leave")){DismissFerry();return;}
            if(ferryDialog==BellSite && recordChoice==0 && witnesses==Testimonies){
                if(chooseRecord){
                    if(Button(x+23,y+161,395,54,"Carve Shen’s name   ·   Amber",true)){Inscribe(1);return;}
                    if(Button(x+431,y+161,395,54,"Carve guild mark   ·   Jade")){Inscribe(2);return;}
                }else{
                    string sequence="";
                    for(int k=0;k<keyCount;k++)sequence+=(k==0?"":"   ·   ")+Icons[keysEntered[k]];
                    Type(x+25,y+126,797,28,puzzleFeedback!=""?puzzleFeedback:"Order    "+sequence,16,Blue,true);
                    for(int i=0;i<3;i++){
                        int id=(i+2)%3;
                        if(Button(x+23+202*i,y+164,194,50,Icons[id])){ChooseTile(id);return;}
                    }
                    if(Button(x+629,y+164,198,50,"Clear")){keyCount=0;puzzleFeedback="";}
                }
            }else if(ferryDialog==RunnerSite){
                if(carrying)Center(x+23,y+154,806,58,"Serve the tea before starting a run.",17,Blue);
                else if(Button(x+23,y+159,806,55,"Start run   ·   Best   "+Seconds(courseBest),true)){BeginCourse();return;}
            }else{
                bool optional=recordChoice==0 && !followFerry;
                if(optional){
                    if(Button(x+23,y+159,393,55,"Track ferry quest")){Track(-1);DismissFerry();return;}
                    if(Button(x+430,y+159,399,55,"Keep current mission",true)){DismissFerry();return;}
                }else {
                    string next=followFerry && recordChoice==0?"Next: "+Tasks[NextWitness()]:"Continue";
                    if(Button(x+23,y+159,806,55,next,true)){DismissFerry();return;}
                }
            }
        }
    }
}
