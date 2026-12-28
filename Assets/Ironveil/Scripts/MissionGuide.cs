using UnityEngine;
namespace Overlook {
    public sealed partial class RoofDuel {
        // One mission description drives the HUD, navigation and the journal.
        struct Mission {
            public string key,group,title,detail;
            public Vector3 point;
            public bool route;
            public Mission(string key,string group,string title,string detail,Vector3 point,bool route=true){
                this.key=key;this.group=group;this.title=title;this.detail=detail;this.point=point;this.route=route;
            }
        }
        const string BriefKey="ote.story.brief.v2";
        bool storyBrief,quitConfirm,quitWeb,teaRetry;
        string previousMission="",questEvent="",questDialog="",questDialogName="";
        float questUntil;
        bool renOffersTea;
        bool pendingQuestUpdate;
        static readonly string[] ChapterGoals={
            "Learn how Lin Qiao founded the school.",
            "Discover the origins of the school's fighting style.",
            "Learn the truth about Lin's son and the flood.",
            "Find the deed and stop the league's private auction."
        };
        // 0 = mentor, 1/2 = manuscript/trial for chapter 1, 3/4 for chapter 2,
        // 5/6 for chapter 3, 7/8 for chapter 4, 9 = completed story.
        public static int SchoolStage(bool met,int wins,int found){
            if(!met)return 0;
            wins=Mathf.Clamp(wins,0,4);
            return wins==4?9:1+2*wins+((found&(1<<wins))!=0?1:0);
        }
        Mission SchoolMission(){
            int stage=SchoolStage(metMaster,cleared,scrolls);
            if(stage==0)return new Mission("school.mentor","Main story • Prologue","Speak to Master Ren","Walk to Ren on the central path and use Interact. He knows why Lin Qiao’s school is in danger.",MasterSite);
            if(stage==9)return new Mission("school.done","Main story • Complete","Story complete: the school is saved","Explore the coast, mountain passes and island settlements, or complete the remaining side quests.",walkPos,false);
            bool ready=stage%2==0;
            return new Mission("school."+cleared+(ready?".trial":".scroll"),"Main story • Chapter "+(cleared+1)+" of 4",
                (ready?"Win the trial at ":"Read the manuscript at ")+Places[cleared],
                ready?"Approach the trial marker and use Interact. Win two rounds to unlock the next chapter.":
                    "Follow the gold marker to the manuscript stand. Use Interact to read it and unlock this district's trial. "+ChapterGoals[cleared],
                ready?TrialSites[cleared]:ScrollSites[cleared]);
        }
        Mission CurrentMission(){
            if(racing)return new Mission("run."+checkpoint,"Courier challenge","Pass gate "+(checkpoint+1)+" of "+Gates.Length,"Run through the gold gate. Follow the marked path to the next one.",Gates[checkpoint]);
            if(carrying)return new Mission("tea.carry","Optional • Lin's cup","Deliver the tea to the riverside pavilion","Walk gently to the eastern manuscript stand and use Interact. Running and jumping spill the tea.",ScrollSites[1]);
            if(teaRetry)return new Mission("tea.refill","Optional • Lin's cup","Return to Master Ren","Ask Ren for another cup or choose a different mission in the map.",MasterSite);
            if(journeyTarget>=0){
                int i=journeyTarget;
                string title=i>=4?"Discover "+RidgeName(i-4):i==3?"Mount the horse":i==2 && letterChoice!=0 && !letterDelivered?"Deliver Nan's letter":i==0?"Speak to Nan at the tea house":i==1?"Learn from Master Liang":"Visit the hidden hermitage";
                string detail=i>=4?"Reach the landmark to discover its history and earn coins.":i==3?"Approach the horse at the stable and use Interact to mount.":i==2?"Enter the hermitage, approach the hermit and use Interact to talk.":i==1?"Enter Cloud Gate temple, speak to Liang and select a technique lesson.":"Enter the tea house and speak to Nan. Choose whether to carry her sealed letter.";
                if(indoor==i && i<=2){title=i==0?"Talk to Nan":i==1?"Talk to Master Liang":"Talk to the hermit";detail="Walk down the central aisle to the person inside. Use Interact to talk.";}
                return new Mission("explore."+i+(i==2 && letterChoice!=0 && !letterDelivered?".letter":""),"Optional • Exploration",title,detail,JourneyPoint(i));
            }
            if(supplyTracked>=0){
                int i=supplyTracked;
                return new Mission("supply."+i+(i==0?"."+HerbCount:""),"Optional • Village apothecary",i==0?HerbCount==3 && supplyQuest && !supplyDone?"Deliver the herbs to Yao":"Talk to Apothecary Yao":"Collect "+HerbNames[i-1],
                    i==0?"Approach Yao and use Interact. Accept his request, deliver your herbs or buy remedies.":"Find the plant on the "+HerbPlaces[i-1]+". Approach it and use Interact. "+HerbCount+" of 3 herbs collected.",SupplyPoint(i));
            }
            if(trackedPatrol>=0 && !PatrolWon(trackedPatrol)){
                int i=trackedPatrol;
                return new Mission("patrol."+i,"Optional • Black Reed","Defeat "+PatrolNames[i],"Follow the route to "+PatrolPlaces[i]+". Enter the patrol's territory and defeat the opponent. "+PatrolCount+" of 3 cleared.",PatrolHomes[i]);
            }
            if(followFerry && (recordChoice==0 || pinSite>=0)){
                int i=NextWitness();
                string title=i==BellSite?"Examine the ferry bell":i==RunnerSite?"Speak to Jun": "Speak to "+ResidentNames[i];
                string detail=i==BellSite?WitnessCount==3?"Use Interact at the bell. Arrange its tiles from the witness clues, then choose how to record the truth.":"Speak to Mei, Bo and Hui first. Each gives a clue to unlock the bell.":
                    i==RunnerSite?"Approach Jun and use Interact. Start his timed courier challenge if you wish.":"Find "+ResidentNames[i]+", use Interact and read their account. "+WitnessCount+" of 3 witnesses recorded.";
                return new Mission("ferry."+i,"Optional • The twelfth name",title,detail,SitePoint(i));
            }
            return SchoolMission();
        }
        void StartMissionGuide(){
            storyBrief=false;hudLastMoved=Time.unscaledTime;teaRetry=false;questDialog="";renOffersTea=false;pendingQuestUpdate=false;
            RestoreMissionSelection();
            if(PlayerPrefs.GetInt(BriefKey)==0){storyBrief=true;mapTab=1;}
            previousMission=CurrentMission().key;
            questEvent="";questUntil=0;
            if(pendingTrialVictory){pendingTrialVictory=false;FollowSchool();CompleteMission("Chapter completed");}
        }
        bool pendingTrialVictory;
        const string MissionSave="ote.mission.selection";
        void SaveMissionSelection(){
            string value=teaRetry?"tea.0":journeyTarget>=0?"explore."+journeyTarget:
                supplyTracked>=0?"supply."+supplyTracked:
                trackedPatrol>=0 && !PatrolWon(trackedPatrol)?"patrol."+trackedPatrol:
                followFerry && (recordChoice==0 || pinSite>=0)?"ferry."+pinSite:"school";
            PlayerPrefs.SetString(MissionSave,value);PlayerPrefs.Save();
        }
        void RestoreMissionSelection(){
            FollowSchool();
            string[] saved=PlayerPrefs.GetString(MissionSave,"school").Split('.');
            if(saved.Length!=2 || !int.TryParse(saved[1],out int i))return;
            switch(saved[0]){
                case "tea":teaRetry=true;break;
                case "explore":if(i>=0 && i<=7 && (i<4 || !VisitedRidge(i-4)))journeyTarget=i;break;
                case "supply":if(i>=0 && i<=3 && !supplyDone)supplyTracked=i>0 && HerbFound(i-1)?0:i;break;
                case "patrol":if(i>=0 && i<3 && !PatrolWon(i))trackedPatrol=i;break;
                case "ferry":if(i>=-1 && i<=BellSite && (recordChoice==0 || i>=0)){followFerry=true;pinSite=i>=0 && i!=BellSite && i!=RunnerSite && recordChoice==0 && (witnesses&(1<<i))!=0?-1:i;}break;
            }
        }
        void CompleteMission(string title){
            if(!inWorld)return;
            var next=CurrentMission();previousMission=next.key;guideAt=0;
            questEvent=title+"\nNext: "+next.title;
            questUntil=Time.unscaledTime+7;pendingQuestUpdate=true;SaveMissionSelection();
        }
        void FollowSchool(){
            teaRetry=false;journeyTarget=-1;supplyTracked=-1;trackedPatrol=-1;pinSite=-1;followFerry=false;guideAt=0;StoreFerry();
        }
        // Track progress each update and after dialogue actions. Only a stage/route change
        // is announced; a moving NPC's coordinates cannot trigger repeated announcements.
        void MissionTick(){
            if(!inWorld || storyBrief || questDrawer || worldControls || questDialog!="" || ferryDialog>=0 || hallDialog || hallIntro>0 || lessonActive || lessonResult || supplyShop || journal || bagOpen || FieldActive)return;
            var next=CurrentMission();
            if(pendingQuestUpdate){questUntil=Time.unscaledTime+7;pendingQuestUpdate=false;}
            if(previousMission==next.key)return;
            if(racing){previousMission=next.key;guideAt=0;return;}
            previousMission=next.key;questEvent=next.group+"\n"+next.title;
            questUntil=Time.unscaledTime+7;guideAt=0;SaveMissionSelection();
        }
        void OpenStoryBrief(){
            storyBrief=true;worldVelocityReset();worldTouch=Vector2.zero;journal=false;
        }
        void FinishStoryBrief(){
            storyBrief=false;PlayerPrefs.SetInt(BriefKey,1);PlayerPrefs.Save();
            previousMission="";MissionTick();
        }
        void StoryBriefPanel(){
            TitleBackdrop(true);float x=W*.5f-447,y=H*.5f-260;
            RectFill(x,y,894,520,Ink);RectFill(x,y,894,3,Lime);
            Type(x+34,y+23,815,46,"Legacy of the Fist",38,Paper,true);
            Type(x+35,y+83,824,36,"Four Paths Valley • "+(cleared>=4?"Epilogue":"Chapter "+(cleared+1)+" of 4"),21,Lime,true);
            Paragraph(x+35,y+132,824,118,"In 1741, Lin Qiao founded a martial arts school to protect the valley families. Today a powerful fighting league plans to sell the school at tomorrow’s auction. Ronin returns to help Master Ren save it.",20,Paper);
            Paragraph(x+35,y+267,824,95,"Your goal: find four lost manuscripts, defeat the rival at each trial, and recover the deed proving who owns the school. Ronin must recover proof of the school’s ownership. Follow the school story to unlock weapon disciplines.",19,Paper);
            var mission=SchoolMission();
            Type(x+35,y+379,824,32,"Next objective",16,Lime,true);
            Paragraph(x+35,y+417,824,45,mission.title+". "+(touch?"Tap Interact when close.":"Follow the marker and press "+Bind(EdgeAction.Interact)+" when close."),18,Paper);
            if(Button(x+35,y+469,824,39,"Begin journey",true))FinishStoryBrief();
        }
        void ShowQuestDialogue(string speakerName,string words,bool offer=false){
            questDialogName=speakerName;questDialog=words;renOffersTea=offer;
            worldVelocityReset();worldTouch=Vector2.zero;
        }
        void DismissQuestDialogue(){questDialog="";renOffersTea=false;MissionTick();}
        void QuestDialoguePanel(){
            float x=W*.5f-425,y=H-286;
            RectFill(x,y,850,260,Ink);RectFill(x,y,850,3,Lime);
            Type(x+26,y+10,798,38,questDialogName,25,Lime,true);
            Paragraph(x+26,y+56,798,113,questDialog,18,Paper);
            var next=CurrentMission();
            if(renOffersTea){
                if(Button(x+26,y+185,395,57,"Accept tea challenge")){teaRetry=false;SetCup(true);DismissQuestDialogue();return;}
                if(Button(x+433,y+185,391,57,"Keep current mission",true)){if(teaRetry){teaRetry=false;}DismissQuestDialogue();return;}
            }else{
                Type(x+26,y+170,797,32,"Next: "+next.title,17,Lime,true);
                if(Button(x+26,y+210,798,37,"Continue",true))DismissQuestDialogue();
            }
        }
        float hudLastMoved;
        string lastHudKey;
        void MissionHUD(Mission m){
            float now=Time.unscaledTime;
            if(touch || walkVelocity.sqrMagnitude>.01f || lastHudKey!=m.key || racing || carrying ||
                now<questUntil || now<noticeUntil || Time.time<windEnd)hudLastMoved=now;
            lastHudKey=m.key;
            float opacity=1;
            if(opacity<=0)return;
            float left=24-14*(1-opacity);
            var gold=Lime;gold.a=opacity;var paper=Paper;paper.a=opacity;var grey=Grey;grey.a=opacity;
            ShadowText(left,22,480,26,m.group,16,gold,TextAnchor.MiddleLeft);
            ShadowText(left,50,480,42,m.title,22,paper,TextAnchor.MiddleLeft);
            if(!racing){
                var info=new Rect(left,94,440,63);
                RectFill(info.x,info.y,info.width,info.height,new Color(.02f,.035f,.04f,.72f));
                Paragraph(info.x+10,info.y+6,info.width-20,info.height-12,m.detail,15,Paper);
            }
        }
        void MissionToast(){
            if(Time.unscaledTime>=questUntil || questEvent=="")return;
            float x=(W-500)*.5f,y=202;
            RectFill(x,y,500,80,Ink);RectFill(x,y,500,2,Lime);
            Type(x+16,y+6,468,23,"QUEST UPDATE",14,Lime,true);
            Paragraph(x+16,y+32,468,46,questEvent,16,Paper);
        }
        void MissionMarker(Mission m){
            if(!cam || !m.route || valley==null || indoor>=0)return;
            Vector3 d=m.point-walkPos;float distance=d.magnitude;
            var world=valley.At(m.point)+Vector3.up*2.65f;
            // When the destination is behind another hill, point to the next
            // reachable turn. On arrival the marker sits above the real target.
            if(distance>12 && (guide-m.point).sqrMagnitude>9)world=valley.At(guide)+Vector3.up*1.85f;
            var projected=cam.WorldToScreenPoint(world);
            var at=ToHUD(projected);
            if(projected.z<=0){at=new Vector2(W-at.x,H-at.y);}
            float left=24,right=W-24,top=130,bottom=H-190;
            bool outside=projected.z<=0 || at.x<left || at.x>right || at.y<top || at.y>bottom;
            if(outside){
                var center=new Vector2(W*.5f,(top+bottom)*.5f);
                var v=at-center;if(v.sqrMagnitude<1)v=Vector2.down;
                float factor=Mathf.Min((right-left)*.5f/Mathf.Max(.001f,Mathf.Abs(v.x)),(bottom-top)*.5f/Mathf.Max(.001f,Mathf.Abs(v.y)));
                at=center+v*factor;
                // Keep edge marker away from minimap and quest buttons.
                if(at.x>W-252 && at.y<360)at.y=Mathf.Min(bottom,360);
                if(at.x<510 && at.y<140)at.y=140;
                ShadowText(at.x-40,at.y-24,80,24,Mathf.Abs(v.x)>Mathf.Abs(v.y)?(v.x>0?"→":"←"):(v.y>0?"↓":"↑"),22,Lime);
            }
            if(!outside)ShadowText(at.x-50,at.y-22,100,25,"↓",19,Lime);
            ShadowText(Mathf.Clamp(at.x-80,0,W-160),at.y+2,160,25,(racing?"Gate "+(checkpoint+1)+"   ":"")+Mathf.RoundToInt(distance)+" m",15,Paper);
        }
        void QuitGame(){
            SaveProfile();PlayerPrefs.Save();quitConfirm=false;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#elif UNITY_WEBGL
            quitWeb=true;
#else
            Application.Quit();
#endif
        }
        void QuitPanel(){
            RectFill(0,0,W,H,Tint);
            float x=W*.5f-248,y=H*.5f-110;
            RectFill(x,y,496,220,Ink);RectFill(x,y,496,3,Lime);
            Center(x+16,y+13,464,47,quitWeb?"Session ended":"Quit the game?",29,Paper);
            Paragraph(x+24,y+72,448,66,quitWeb?"Your progress is saved. You can close this browser tab or return to the menu.":"Your unlocked outfits, completed chapters and quest progress are saved.",18,Paper);
            if(quitWeb){if(Button(x+24,y+151,448,49,"Return to menu",true))quitWeb=false;}
            else{
                if(Button(x+24,y+151,218,49,"Cancel"))quitConfirm=false;
                if(Button(x+254,y+151,218,49,"Quit",true))QuitGame();
            }
        }
    }
}
