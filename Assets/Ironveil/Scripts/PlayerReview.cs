using UnityEngine;
namespace Overlook {
    public sealed partial class RoofDuel {
        bool questDrawer,worldControls;
        int questTab;
        Vector2 questScroll;
        void OpenQuestDrawer(){questDrawer=true;worldControls=false;journal=false;walkVelocity=Vector3.zero;worldTouch=Vector2.zero;worldJump=false;}
        void OpenWorldControls(){worldControls=true;questDrawer=false;journal=false;walkVelocity=Vector3.zero;worldTouch=Vector2.zero;worldJump=false;}
        bool ReviewOverlayTick(){
            bool allowed=!FieldActive && !racing && ferryDialog<0 && !supplyShop && !bagOpen && !weatherPanel && !hallDialog && hallIntro<=0 && !lessonActive && !lessonResult;
            if(questDrawer || worldControls){
                if(BackPressed() || Pressed(EdgeAction.Weapon)){questDrawer=worldControls=false;}
                worldTouch=Vector2.zero;worldJump=false;return true;
            }
            if(allowed && Pressed(EdgeAction.Weapon)){OpenQuestDrawer();return true;}
            return false;
        }
        void ShadowText(float x,float y,float w,float h,string text,int size,Color color,TextAnchor align=TextAnchor.MiddleCenter){
            Type(x+1.5f,y+2,w,h,text,size,new Color(0,0,0,.95f*color.a),true,align);
            Type(x,y,w,h,text,size,color,true,align);
        }
        string PromptTitle(){
            if(PublicDoorNear())return PublicDoorName();
            if(mounted || nearHall==3)return "Horse";
            if(nearHall>=0)return HallNames[nearHall];
            if(nearSupply>=0)return nearSupply==0?"Apothecary Yao":HerbNames[nearSupply-1];
            if(nearSite>=9){int id=nearSite-9;return id==BellSite?"Ferry bell":ResidentNames[id];}
            if(nearSite==0)return "Master Ren";
            if(nearSite<=4)return Places[nearSite-1]+" manuscript";
            return Places[nearSite-5];
        }
        string PromptVerb(){
            if(PublicDoorNear())return "enter";
            if(mounted)return "dismount";
            if(nearHall==3)return "mount";
            if(nearHall>=0)return "enter";
            if(nearSupply>=0)return nearSupply==0?"talk":"gather";
            if(nearSite>=9)return nearSite-9==BellSite?"examine":"talk";
            if(nearSite==0)return "talk";
            if(nearSite==2 && carrying)return "serve tea";
            return nearSite<=4?"read":"enter";
        }
        bool InteractionPrompt(string title,string verb,float y){
            float x=W*.5f-230;
            ShadowText(x,y,460,30,title,24,Paper);
            ShadowText(x,y+31,460,26,touch?"Tap to "+verb:"Press "+Bind(EdgeAction.Interact)+" to "+verb,17,Lime);
            return GUI.Button(new Rect(x,y,460,60),GUIContent.none,GUIStyle.none);
        }
        void QuestRow(float x,float y,float w,string title,string detail,bool active,System.Action select){
            RectFill(x,y,w,74,active?new Color(.19f,.23f,.19f,.98f):Panel);
            if(active)RectFill(x,y,3,74,Lime);
            Type(x+12,y+2,w-104,29,title,17,Paper,true);
            Paragraph(x+12,y+31,w-104,40,detail,14,Grey);
            if(Button(x+w-88,y+19,78,37,active?"Tracked":"Track",active)){
                select();questDrawer=false;guideAt=0;SaveMissionSelection();
            }
        }
        void QuestDrawer(){
            float width=550,x=W-width-18,y=18,h=H-36;
            RectFill(x,y,width,h,Ink);RectFill(x,y,3,h,Lime);
            Type(x+20,y+9,340,46,"Quest journal",28,Paper,true);
            if(Button(x+width-112,y+12,94,37,"Close")){questDrawer=false;return;}
            if(Button(x+20,y+62,248,40,"Main quests",questTab==0)){questTab=0;questScroll=Vector2.zero;}
            if(Button(x+282,y+62,248,40,"Side quests",questTab==1)){questTab=1;questScroll=Vector2.zero;}
            var current=CurrentMission();
            Type(x+20,y+112,510,23,"TRACKED OBJECTIVE",14,Lime,true);
            Paragraph(x+20,y+140,510,70,current.title+"\n"+current.detail,16,Paper);
            if(carrying){Paragraph(x+20,y+220,510,68,"Deliver the tea before changing your route. Your previous quest is saved.",18,Lime);return;}
            if(questTab==0){
                var school=SchoolMission();
                QuestRow(x+20,y+222,510,school.title,school.detail,current.key==school.key,()=>{FollowSchool();});
                for(int i=0;i<4;i++){
                    string status=i<cleared?"Completed":i==cleared?"Current chapter":"Locked";
                    Type(x+24,y+306+i*33,355,32,(i+1)+". "+Places[i],16,Paper,true);
                    Center(x+375,y+306+i*33,145,32,status,14,i<cleared?Blue:i==cleared?Lime:Grey);
                }
                if(Button(x+20,y+454,510,42,"Read story introduction")){questDrawer=false;OpenStoryBrief();return;}
                if(indoor<0 && Button(x+20,y+505,510,42,"Open quest map")){questDrawer=false;journal=true;mapTab=1;return;}
                return;
            }
            float sy=y+220,sh=Mathf.Max(100,h-276);
            questScroll=GUI.BeginScrollView(new Rect(x+20,sy,510,sh),questScroll,new Rect(0,0,490,14*82));
            float r=0;
            QuestRow(0,r,482,"The Twelfth Name",recordChoice==0?"Interview the three witnesses and solve the ferry bell.":"Completed. Revisit the ferry bell.",current.key.StartsWith("ferry.") && pinSite!=RunnerSite,()=>Track(recordChoice==0?-1:BellSite));r+=82;
            QuestRow(0,r,482,"Jun's courier run","Speak to Jun and pass 11 checkpoints.",current.key=="ferry."+RunnerSite,()=>Track(RunnerSite));r+=82;
            QuestRow(0,r,482,"Lin's cup","Ask Master Ren about the balance challenge.",current.key.StartsWith("tea."),()=>{FollowSchool();teaRetry=true;});r+=82;
            if(!supplyDone){int herb=0;if(supplyQuest){while(herb<3 && HerbFound(herb))herb++;herb=herb==3?0:herb+1;}int target=herb;QuestRow(0,r,482,"Medicine for the valley",HerbCount+" of 3 herbs collected",current.key.StartsWith("supply."),()=>TrackSupply(target));r+=82;}
            for(int i=0;i<3;i++){int target=i;if(PatrolWon(i))continue;QuestRow(0,r,482,"Black Reed: "+PatrolNames[i],PatrolPlaces[i],trackedPatrol==i,()=>TrackPatrol(target));r+=82;}
            QuestRow(0,r,482,"Nan's sealed letter",letterDelivered?"Delivered. Revisit the tea house.":"Speak to Nan or deliver her letter.",journeyTarget==0 || journeyTarget==2,()=>TrackJourney(letterChoice!=0 && !letterDelivered?2:0));r+=82;
            QuestRow(0,r,482,"Cloud Gate training","Learn techniques from Master Liang.",journeyTarget==1,()=>TrackJourney(1));r+=82;
            QuestRow(0,r,482,"Horse riding","Find the horse near the stable.",journeyTarget==3,()=>TrackJourney(3));r+=82;
            for(int i=0;i<4;i++){int target=i+4;if(VisitedRidge(i))continue;QuestRow(0,r,482,RidgeName(i),"Discover this landmark.",journeyTarget==target,()=>TrackJourney(target));r+=82;}
            GUI.EndScrollView();
        }
        void WorldControlsPanel(){
            float x=(W-850)*.5f,y=(H-540)*.5f;
            RectFill(x,y,850,540,Ink);RectFill(x,y,850,3,Lime);
            Type(x+25,y+12,620,50,"Controls",30,Paper,true);
            if(Button(x+710,y+15,115,40,"Close")){worldControls=false;return;}
            EdgeAction[] actions={EdgeAction.Forward,EdgeAction.Back,EdgeAction.Left,EdgeAction.Right,EdgeAction.Dodge,EdgeAction.Jump,EdgeAction.Interact,EdgeAction.Weapon,EdgeAction.Map,EdgeAction.Inventory,EdgeAction.Punch,EdgeAction.Kick,EdgeAction.Grab,EdgeAction.Guard,EdgeAction.Style,EdgeAction.Remedy,EdgeAction.OrbitLeft,EdgeAction.OrbitRight};
            for(int i=0;i<actions.Length;i++){
                float a=x+25+(i/9)*415,b=y+78+(i%9)*40;
                Type(a,b,290,36,actions[i]==EdgeAction.Weapon?"Quests   ·   weapon art":KeyBindings.Names[(int)actions[i]],16,Paper);
                Center(a+295,b,90,36,Bind(actions[i]),16,Lime);
            }
            Paragraph(x+25,y+452,800,68,"Change bindings in Main menu > Controls. Right-drag to rotate the camera. The quest key becomes your weapon ability in combat.",17,Grey);
        }

    }
}
