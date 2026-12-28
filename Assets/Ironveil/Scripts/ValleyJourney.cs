using UnityEngine;

namespace Overlook {
    public sealed partial class RoofDuel {
        const string JourneyKey="ote.journey.";
        bool bagOpen,hallDialog,hiddenFound,letterDelivered,hasSatchel;
        int letterChoice,techniques,equippedTechnique,gearChoice,journeyTarget=-1;
        Transform journeyGear;
        float hallIntro;
        bool lessonActive,lessonResult,lessonPressed;
        int lessonKind,lessonRep,lessonHits;
        float lessonTime,lessonPoseStart=-1;
        static readonly string[] TechniqueNames={"Character signature","Open palm","Turning wheel"};
        static readonly string[] TechniqueKeys={"","palmstrike","wheelkick"};
        static readonly string[] GearNames={"None","Travel satchel","Jade household token","Embroidered silk sash"};
        string letterOutcome=>letterChoice==1?"Household token":"Silk sash";
        int LessonBit(int kind)=>1<<(kind-1);
        bool Learned(int kind)=>kind==0 || (techniques&LessonBit(kind))!=0;
        void EnterJourney(){
            ridgeMask=PlayerPrefs.GetInt(JourneyKey+"ridge",0)&15;
            letterChoice=Mathf.Clamp(PlayerPrefs.GetInt(JourneyKey+"choice"),0,2);
            letterDelivered=PlayerPrefs.GetInt(JourneyKey+"delivered")==1;
            hiddenFound=PlayerPrefs.GetInt(JourneyKey+"hidden")==1;
            hasSatchel=PlayerPrefs.GetInt(JourneyKey+"satchel")==1;
            techniques=PlayerPrefs.GetInt(JourneyKey+"techniques")&3;
            equippedTechnique=Mathf.Clamp(PlayerPrefs.GetInt(JourneyKey+"technique"),0,2);
            gearChoice=Mathf.Clamp(PlayerPrefs.GetInt(JourneyKey+"gear"),0,3);
            if(!Learned(equippedTechnique))equippedTechnique=0;
            if(!OwnGear(gearChoice))gearChoice=0;
            journeyTarget=-1;indoor=-1;bagOpen=hallDialog=lessonActive=lessonResult=false;hallIntro=0;
            if(letterDelivered)Unlock(14);if(hiddenFound)Unlock(15);if(techniques!=0)Unlock(16);
            ApplyJourneyGear();
        }
        void SaveJourney(){
            PlayerPrefs.SetInt(JourneyKey+"choice",letterChoice);
            PlayerPrefs.SetInt(JourneyKey+"delivered",letterDelivered?1:0);
            PlayerPrefs.SetInt(JourneyKey+"hidden",hiddenFound?1:0);
            PlayerPrefs.SetInt(JourneyKey+"satchel",hasSatchel?1:0);
            PlayerPrefs.SetInt(JourneyKey+"techniques",techniques);
            PlayerPrefs.SetInt(JourneyKey+"technique",equippedTechnique);
            PlayerPrefs.SetInt(JourneyKey+"gear",gearChoice);
            PlayerPrefs.Save();
        }
        void LeaveJourney(){
            LeaveHall(false);bagOpen=false;hallDialog=false;lessonActive=lessonResult=false;journeyTarget=-1;
            if(journeyGear){Destroy(journeyGear.gameObject);journeyGear=null;}
        }
        bool OwnGear(int item)=>item==0 || item==1 && hasSatchel || item==2 && letterDelivered && letterChoice==1 || item==3 && letterDelivered && letterChoice==2;
        void ApplyJourneyGear(){
            if(journeyGear){Destroy(journeyGear.gameObject);journeyGear=null;}
            if(gearChoice==0 || explorer==null || !OwnGear(gearChoice))return;
            GameObject item=gearChoice==1?travelSatchel:gearChoice==2?jadeToken:silkSash;
            if(item)journeyGear=Instantiate(item,explorer.HipsBone,false).transform;
        }
        void SelectGear(int item){if(!OwnGear(item))return;gearChoice=item;SaveJourney();ApplyJourneyGear();}
        void TrackJourney(int index){
            if(index==3 && mounted){journal=false;return;}
            FollowSchool();journeyTarget=index;guideAt=0;journal=false;SaveMissionSelection();
        }
        Vector3 JourneyPoint(int index)=>index>=4?RidgePoint(index-4):index==3?horsePos:HallDoor(index);
        string JourneyLabel(int index)=>index>=4?RidgeNames[index-4]:index==3?"Find horse":HallNames[index];
        void GiveLetter(int choice){
            if(letterChoice!=0)return;
            letterChoice=choice;SaveJourney();TrackJourney(2);hallDialog=false;
        }
        void DeliverLetter(){
            if(letterDelivered || letterChoice==0)return;
            letterDelivered=true;
            coins=Mathf.Min(9999,coins+(letterChoice==1?8:16));
            gearChoice=letterChoice==1?2:3;
            SaveSupplies();SaveJourney();Unlock(14);ApplyJourneyGear();
            if(bell)Ring(.44f);if(journeyTarget==2)FollowSchool();CompleteMission("The sealed letter complete • "+letterOutcome);
        }
        void BagPanel(){
            float x=W*.5f-470,y=H*.5f-270;
            RectFill(0,0,W,H,Tint);RectFill(x,y,940,540,Ink);RectFill(x,y,940,3,Lime);
            Type(x+27,y+9,600,52,"Inventory",29,Paper,true);
            if(Button(x+780,y+15,135,42,"Close")){bagOpen=false;return;}
            Type(x+28,y+76,405,34,"Equipment",22,Paper,true);
            for(int i=0;i<GearNames.Length;i++){
                float b=y+119+i*53;
                if(OwnGear(i)){
                    if(Button(x+28,b,415,47,GearNames[i]+(gearChoice==i?"   ·   Equipped":""),gearChoice==i))SelectGear(i);
                }else{
                    RectFill(x+28,b,415,47,Panel);Type(x+42,b,390,47,GearNames[i]+"   ·   Locked",17,Grey);
                }
            }
            Type(x+28,y+352,405,29,"Outfit",19,Paper,true);
            Type(x+28,y+386,405,41,Roster.Label(equipped),19,Blue);
            Type(x+28,y+445,405,55,"Change outfits in Wardrobe.",16,Grey);
            float a=x+480;
            Type(a,y+76,410,34,"Items",22,Paper,true);
            string[] rows={"Coins   "+coins,"Remedies   "+remedies,"Herbs   "+HerbCount+"   ·   3",letterChoice==0?"Letter   —":letterDelivered?"Letter delivered":"Sealed letter"};
            for(int i=0;i<rows.Length;i++){RectFill(a,y+118+i*43,429,38,Panel);Type(a+12,y+118+i*43,405,38,rows[i],17,Paper);}
            Type(a,y+294,410,34,"Field technique",22,Paper,true);
            for(int i=0;i<TechniqueNames.Length;i++){
                float b=y+331+i*47;
                if(Learned(i)){
                    if(Button(a,b,429,42,TechniqueNames[i]+(equippedTechnique==i?"   ·   Equipped":""),equippedTechnique==i)){
                        equippedTechnique=i;SaveJourney();
                    }
                }else {RectFill(a,b,429,42,Panel);Type(a+12,b,405,42,TechniqueNames[i]+"   ·   Learn at temple",16,Grey);}
            }
            Type(a,y+486,429,28,"Story only; arena balance is unchanged.",14,Grey);
        }
        void JourneyJournal(float x,float y){
            Type(x,y+80,436,40,"Explore",23,Lime,true);
            if(Button(x,y+538,436,44,"Regional map")){journal=false;reachMap=true;return;}
            if(Button(x,y+127,436,49,HallNames[0],journeyTarget==0))TrackJourney(0);
            if(Button(x,y+184,436,49,HallNames[1],journeyTarget==1))TrackJourney(1);
            if(hiddenFound || letterChoice!=0){
                if(Button(x,y+241,436,49,HallNames[2],journeyTarget==2))TrackJourney(2);
            }else Type(x+9,y+241,420,49,"Undiscovered location",17,Grey);
            if(Button(x,y+298,436,49,"Find horse",journeyTarget==3))TrackJourney(3);
            Type(x,y+350,436,30,"The sealed letter",19,Paper,true);
            Paragraph(x,y+383,434,55,letterChoice==0?"Talk to Nan at the tea house.":letterDelivered?"Delivered   ·   "+letterOutcome:"Deliver Nan’s letter to the hermitage.",17,Blue);
            for(int i=0;i<4;i++){
                string caption=(VisitedRidge(i)?"•  ":"")+RidgeNames[i];
                if(Button(x+i%2*220,y+442+i/2*45,215,40,caption,journeyTarget==i+4))TrackJourney(i+4);
            }
        }
        void HallDialogPanel(){
            float x=W*.5f-398,y=H-296;
            RectFill(x,y,796,274,Ink);RectFill(x,y,796,3,Lime);
            Type(x+24,y+8,592,45,HallPeople[indoor],24,Paper,true);
            if(Button(x+670,y+11,106,38,"Leave")){hallDialog=false;hallIntro=0;return;}
            if(indoor==0){
                string speech=letterChoice==0?"A sealed letter holds my father's account of the old school. Should the families hear it, or should it stay in our household? Please carry it to the hermit in the eastern hills.":
                    letterDelivered?"You chose your own path. Thank you for seeing it through.":"The hermitage lies far beyond the kiln ridge. Please take care of the letter.";
                Paragraph(x+24,y+58,742,82,speech,18,Paper);
                if(letterChoice==0){
                    if(Button(x+24,y+160,363,51,"Share it with the families",true)){GiveLetter(1);return;}
                    if(Button(x+402,y+160,366,51,"Keep the family secret")){GiveLetter(2);return;}
                }else if(!letterDelivered && Button(x+24,y+160,742,51,"Track hermitage")){TrackJourney(2);hallDialog=false;}
                if(!hasSatchel && coins>=8){
                    if(Button(x+24,y+221,742,39,"Buy travel satchel   ·   8 coins")){
                        coins-=8;hasSatchel=true;SaveSupplies();SaveJourney();SelectGear(1);
                    }
                }else Type(x+24,y+221,742,39,hasSatchel?"Travel satchel owned":"Travel satchel   ·   8 coins",16,Grey);
            }else if(indoor==1){
                Paragraph(x+24,y+59,742,74,"Your strength means little without timing. Learn the open palm, then the turning wheel. Watch my demonstration, and find the moment of contact.",18,Paper);
                if(Button(x+24,y+153,363,56,Learned(1)?"Open palm   ·   Practice":"Learn open palm",!Learned(1))){StartLesson(1);return;}
                if(Learned(1)){
                    if(Button(x+402,y+153,366,56,Learned(2)?"Turning wheel   ·   Practice":"Learn turning wheel",!Learned(2))){StartLesson(2);return;}
                }else Center(x+402,y+153,366,56,"Learn open palm first",17,Grey);
                Type(x+24,y+223,742,34,"Complete two of three timing strikes.",16,Grey);
            }else{
                string speech=letterDelivered?(letterChoice==1?"I will read the account at the next gathering. Let the families remember their school.":"I will keep it with the family register. Some truths belong to the people who lived them."):
                    letterChoice==0?"The mountain has many doors. Nan remembers the path that led here.":
                    letterChoice==1?"You have chosen to share our history. I will carry the account to the families. Take this jade token for your journey.":"You have chosen to respect Nan's privacy. I will keep the letter safe. Take this sash and a travel allowance.";
                Paragraph(x+24,y+58,742,105,speech,18,Paper);
                if(!letterDelivered && letterChoice!=0 && Button(x+24,y+179,742,59,"Deliver letter",true)){DeliverLetter();hallDialog=false;}
            }
        }
        void StartLesson(int kind){
            if(kind==2 && !Learned(1))return;
            lessonKind=kind;lessonActive=true;lessonResult=false;hallIntro=0;hallDialog=false;
            lessonRep=lessonHits=0;lessonTime=0;lessonPressed=false;lessonPoseStart=-1;
            roomPos=RoomBase(indoor)+new Vector3(0,0,-.55f);roomPos.y=0;
            worldTouch=Vector2.zero;
        }
        void LessonPress(){
            if(!lessonActive || lessonPressed || lessonTime<.5f)return;
            lessonPressed=true;lessonPoseStart=lessonTime;
            var clip=StrikeClips.Find(TechniqueKeys[lessonKind]);
            if(Mathf.Abs(lessonTime+clip.contact/60f-2.20f)<=.19f){lessonHits++;if(thud)speaker.PlayOneShot(thud,.38f);}
        }
        void LessonTick(float dt){
            if(!Application.isFocused)return;
            lessonTime+=dt;
            var clip=StrikeClips.Find(TechniqueKeys[lessonKind]);
            if(Pressed(EdgeAction.Punch))LessonPress();
            var player=new Fighter{x=roomPos.x,z=roomPos.z,fx=0,fz=1,action="idle",lastHit=TechniqueKeys[lessonKind]};
            if(lessonPoseStart>=0 && (lessonTime-lessonPoseStart)*60<clip.length){
                StrikePose(player,FieldRules.Get(TechniqueKeys[lessonKind]),lessonTime-lessonPoseStart);
                explorer.ViewerFrame=Mathf.Clamp((lessonTime-lessonPoseStart)*60,0,clip.length-1);
            }else explorer.ViewerFrame=null;
            explorer.Set(player,false);explorer.GroundLevel=RoomFloor(indoor);
            explorer.UpdatePose(dt,250,false,Vector3.zero,false,false,true);
            var keeper=hallKeepers[indoor];var p=RoomPerson(indoor);
            var master=new Fighter{x=p.x,z=p.z,fx=0,fz=-1,action="idle",lastHit=TechniqueKeys[lessonKind]};
            float frame=(lessonTime-.12f)*60;
            if(frame>=0 && frame<clip.length){StrikePose(master,FieldRules.Get(TechniqueKeys[lessonKind]),frame/60);keeper.ViewerFrame=frame;}
            else keeper.ViewerFrame=null;
            keeper.Set(master,false);keeper.UpdatePose(dt,250,false,Vector3.zero,false,false,true);
            var look=RoomBase(indoor)+Vector3.up*1.30f+Vector3.forward*.9f;
            var pos=RoomBase(indoor)+new Vector3(3.35f,1.7f,-.65f);
            cam.transform.position=Vector3.Lerp(cam.transform.position,pos,1-Mathf.Exp(-8*dt));cam.transform.rotation=Quaternion.LookRotation(look-cam.transform.position);
            if(lessonTime<3.20f)return;
            keeper.ViewerFrame=explorer.ViewerFrame=null;
            if(++lessonRep<3){lessonTime=0;lessonPressed=false;lessonPoseStart=-1;return;}
            lessonActive=false;lessonResult=true;
            if(lessonHits>=2 && journeyTarget==1){FollowSchool();CompleteMission("Technique learned");}
            if(lessonHits>=2){
                techniques|=LessonBit(lessonKind);equippedTechnique=lessonKind;SaveJourney();Unlock(16);
                if(bell)Ring(.4f);
            }
        }
        void StopLesson(){
            lessonActive=lessonResult=false;explorer.ViewerFrame=null;
            if(indoor>=0)hallKeepers[indoor].ViewerFrame=null;
        }
        void LessonPanel(){
            float x=W*.5f-350,y=H-192;
            RectFill(x,y,700,170,Ink);
            Type(x+20,y+5,660,32,TechniqueNames[lessonKind]+"   ·   "+(lessonResult?"Result":(lessonRep+1)+" of 3"),22,Lime,true);
            if(lessonResult){
                Type(x+20,y+44,660,51,lessonHits>=2?"Technique learned and equipped":"Try again   ·   "+lessonHits+" of 3",22,Paper,true);
                if(Button(x+20,y+109,660,47,"Continue",true)){StopLesson();hallDialog=true;}
                return;
            }
            var clip=StrikeClips.Find(TechniqueKeys[lessonKind]);
            float goal=2.20f-clip.contact/60f,pixels=650/3.2f;
            RectFill(x+25,y+52,650,12,Panel);RectFill(x+25+(goal-.19f)*pixels,y+47,.38f*pixels,22,Lime);
            RectFill(x+25+Mathf.Min(3.2f,lessonTime)*pixels,y+42,4,32,Paper);
            Center(x+20,y+78,660,28,"Hits   "+lessonHits+"   ·   3",16,Blue);
            if(!lessonPressed && Button(x+20,y+112,660,44,touch?"Strike":"Strike   ·   "+Bind(EdgeAction.Punch),true))LessonPress();
        }
        void IndoorHUD(){
            if(bagOpen){BagPanel();return;}
            if(lessonActive || lessonResult){LessonPanel();return;}
            if(hallIntro>0){
                RectFill(0,0,W,49,Color.black);RectFill(0,H-65,W,65,Color.black);
                Center(0,H-62,W,52,HallNames[indoor],25,Paper);
                if(Button(W-154,8,138,34,"Skip"))hallIntro=0;
                return;
            }
            if(hallDialog){HallDialogPanel();return;}
            var mission=CurrentMission();
            if(journeyTarget!=indoor)mission=new Mission(mission.key,"Exploring • "+HallNames[indoor],"Speak to the resident or leave","Your tracked objective is still: "+mission.title+". Return outside to follow its marker.",roomPos,false);
            MissionHUD(mission);MissionToast();
            if(Button(W-185,22,161,45,"Inventory")){bagOpen=true;return;}
            if(Button(W-185,77,161,45,"Leave building")){LeaveHall(true);return;}
            if(Button(W-185,132,161,45,"Quests")){OpenQuestDrawer();return;}
            if(Button(W-185,187,161,45,"Controls")){OpenWorldControls();return;}
            if(AtRoomDoor() || AtRoomKeeper()){
                if(InteractionPrompt(HallNames[indoor],AtRoomKeeper()?"talk":"leave",H-94))RoomInteract();
            }
            if(touch){
                if(GUI.RepeatButton(new Rect(86,H-170,68,58),"UP"))worldTouch.y=1;
                if(GUI.RepeatButton(new Rect(16,H-107,68,58),"LEFT"))worldTouch.x=-1;
                if(GUI.RepeatButton(new Rect(86,H-107,68,58),"DOWN"))worldTouch.y=-1;
                if(GUI.RepeatButton(new Rect(156,H-107,68,58),"RIGHT"))worldTouch.x=1;
                if(GUI.RepeatButton(new Rect(W-172,H-107,70,58),"TURN L"))roomYaw-=2;
                if(GUI.RepeatButton(new Rect(W-96,H-107,70,58),"TURN R"))roomYaw+=2;
            }
        }
    }
}
