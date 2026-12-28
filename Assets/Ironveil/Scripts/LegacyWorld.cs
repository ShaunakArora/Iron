using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Overlook {
    public sealed partial class RoofDuel {
        // A compact, freely explorable campaign hub. Campaign trials use the mountain court.
        Transform village;
        Boxer explorer,mentor;
        Vector3 walkPos=new Vector3(0,0,-17),walkVelocity;
        float worldYaw,worldY,worldVy;
        Light worldSun; Color oldSunColor; float oldSunIntensity; Quaternion oldSunRotation;
        bool inWorld,metMaster,journal,worldJump;
        int scrolls,nearSite=-1;
        string worldNotice="";
        float noticeUntil;
        Vector2 worldTouch;
        readonly List<Rect> solid=new List<Rect>();
        readonly List<Transform> scrollMarkers=new List<Transform>();
        Vector3 MasterSite=new Vector3(0,0,-7);
        readonly Vector3[] ScrollSites={new Vector3(-24,0,-10),new Vector3(23,0,-6),new Vector3(-24,0,22),new Vector3(23,0,25)};
        readonly Vector3[] TrialSites={new Vector3(-15,0,2),new Vector3(15,0,6),new Vector3(-15,0,30),new Vector3(15,0,35)};
        static readonly string[] Places={"Bamboo garden","Riverside pavilion","Mountain shrine","Hall of lanterns"};
        static readonly string[] Lore={
            "A ferry ticket is sewn into the paper. In 1741, ferrymaster Lin Qiao taught the first kung fu class here on a rocking deck. Every student had to carry a cup of water across it without spilling a drop.",
            "A letter from Nagasaki. Lin’s student trained with Japanese wrestlers and sent home a sketch of their footwork. A second hand has crossed out his name.",
            "You hold the page to the light. The missing name is Lin’s son. He took the patron’s silver to lose a match, then used it to get twelve families across the flooded river.",
            "A deed, folded inside the binding. Lin left the school to the families who crossed the river. The league needs this page to disappear before tomorrow’s auction."
        };
        void EnterWorld(){
            if(inWorld)return;
            StopPreview();inWorld=true;expedition=false;waitingPass=false;walkPos=FlatPoint(playerArrival,Bank(0,-17));originOffset=Vector3.zero;journal=false;questDrawer=worldControls=false;worldTouch=Vector2.zero;worldVelocityReset();
            scrolls=PlayerPrefs.GetInt("ote.legacy.scrolls",0);metMaster=PlayerPrefs.GetInt("ote.legacy.master",0)==1;
            if(!village)BuildVillage();
            village.gameObject.SetActive(true);deck.Visible(false);
            foreach(var a in avatars)a.root.gameObject.SetActive(false);
            if(explorer!=null)explorer.Retire();
            explorer=new Boxer(deck,village,0,equipped);
            explorer.Set(new Fighter{x=walkPos.x,z=walkPos.z,fx=0,fz=1,action="idle"},true);
            explorer.GroundLevel=Ground(walkPos);
            explorer.Landscape=valley;mentor.Landscape=valley;explorer.root.position=valley.At(walkPos);Dawn();
            EnterFerry();EnterPatrols();EnterSupplies();EnterJourney();EnterAnimals();hallStage.gameObject.SetActive(true);StartValleyWeather();cam.fieldOfView=55;WorldCamera(true);StartMissionGuide();
        }
        void worldVelocityReset(){walkVelocity=Vector3.zero;worldY=worldVy=0;}
        void ExitWorld(){
            if(!inWorld)return;if(publicRoom)LeavePublicRoom();expedition=false;waitingPass=false;reachMap=false;SaveMissionSelection();if(mounted)Dismount();inWorld=false;journal=false;questDrawer=worldControls=false;
            village.gameObject.SetActive(false);deck.Visible(true);
            foreach(var a in avatars)a.root.gameObject.SetActive(true);
            LeaveJourney();LeaveAnimals();LeaveSupplies();LeavePatrols();LeaveFerry();SetCup(false);StopValleyWeather();Dusk();
        }
        bool Walkable(Vector3 p){
            if(mounted ? !HorseClear(p) : !TerrainClear(p) || HorseObstructs(p))return false;
            if(FieldBodyBlocks(p))return false;
            if((p-TraderSite).sqrMagnitude<.48f && (p-TraderSite).sqrMagnitude<(walkPos-TraderSite).sqrMagnitude)return false;
            if(people!=null)foreach(var person in people)
                if((p-person.pos).sqrMagnitude<.40f && (p-person.pos).sqrMagnitude<(walkPos-person.pos).sqrMagnitude)return false;
            return true;
        }
        void WorldTick(){
            if(publicRoom){PublicRoomTick();return;}
            expedition=!IsHub(walkPos) && indoor<0;
            if(expedition){ReachTick();return;}
            if(storyBrief){if(BackPressed())FinishStoryBrief();return;}
            if(questDialog!=""){if(BackPressed() || Pressed(EdgeAction.Interact))DismissQuestDialogue();return;}
            if(ReviewOverlayTick())return;
            if(reachMap){if(BackPressed() || Pressed(EdgeAction.Map))reachMap=false;worldTouch=Vector2.zero;return;}
            if(indoor>=0){RoomTick(Mathf.Min(.05f,Time.deltaTime));return;}
            if(fieldSuspended && FieldActive)return;
            ApplyValleyWeather(Mathf.Min(.05f,Time.deltaTime));TickWildlife();WindTick();
            Vector2 input=worldTouch;worldTouch=Vector2.zero;
            bool interact=false,jump=worldJump,run=touch && autoRun,back=false,mapPressed=false;
            worldJump=false;
            input+=new Vector2(Axis(EdgeAction.Right,EdgeAction.Left),Axis(EdgeAction.Forward,EdgeAction.Back));
            worldYaw+=Axis(EdgeAction.OrbitRight,EdgeAction.OrbitLeft)*110*Time.deltaTime;
            interact=Pressed(EdgeAction.Interact);jump|=Pressed(EdgeAction.Jump);run|=Held(EdgeAction.Dodge);
            back=BackPressed();mapPressed=Pressed(EdgeAction.Map);
#if ENABLE_INPUT_SYSTEM
            var mouse=Mouse.current;if(mouse!=null && mouse.rightButton.isPressed){var d=mouse.delta.ReadValue();worldYaw+=d.x*.18f;tilt=Mathf.Clamp(tilt-d.y*.12f,-14,49);}
#else
            if(Input.GetMouseButton(1)){worldYaw+=Input.GetAxis("Mouse X")*3;tilt=Mathf.Clamp(tilt-Input.GetAxis("Mouse Y")*2,-14,49);}
#endif
            float dt=Mathf.Min(.05f,Time.deltaTime);
            if(FieldActive && !steadyView && Time.unscaledTime<deflectUntil)dt*=.36f;
            if(racing && Time.unscaledTime<courseStart){input=Vector2.zero;jump=false;}
            if(back){
                if(bagOpen)bagOpen=false;
                else if(supplyShop)supplyShop=false;
                else if(weatherPanel)weatherPanel=false;
                else if(ferryDialog>=0)DismissFerry();
                else if(journal)journal=false;
                else if(mounted){Dismount();return;}
                else if(racing)CancelCourse();
                else {Switch(Page.Home);return;}
                return;
            }
            if(bagOpen){if(Pressed(EdgeAction.Inventory))bagOpen=false;return;}
            if(Pressed(EdgeAction.Inventory) && !FieldActive && !racing && ferryDialog<0 && !supplyShop && !weatherPanel){
                journal=false;bagOpen=true;worldTouch=Vector2.zero;walkVelocity=Vector3.zero;return;
            }
            if(supplyShop)return;
            if(weatherPanel){if(mapPressed){weatherPanel=false;journal=true;}return;}
            if(mapPressed && ferryDialog<0 && !racing && !FieldActive){journal=!journal;ClearFieldInput();}
            if(ferryDialog>=0 || journal){
                if(interact && ferryDialog>=0 && ferryDialog!=RunnerSite && (ferryDialog!=BellSite || recordChoice!=0 || witnesses!=Testimonies))DismissFerry();
                if(ferryDialog>=0 && ferryDialog<4){
                    var person=people[ferryDialog];
                    person.body.UpdatePose(dt,140,false,Vector3.zero,true);
                    person.body.Converse(Time.time);
                }
                if(ferryDialog>=0)TalkCamera(dt);
                return;
            }
            Vector3 target=Quaternion.Euler(0,worldYaw,0)*new Vector3(input.x,0,input.y).normalized*Mathf.Min(1,input.magnitude)*(mounted?(run?9.0f:5.0f):(run?5.65f:2.29f));

            if(touch && FieldActive)FieldTouch(ref target,ref jump);
            if(!mounted)target=FieldSteer(target,dt,jump);else ClearFieldInput();
            if(FieldActive){
                if(fieldStun>0 || fieldDodge>0)jump=false;
                // Keep the rival generally inside the camera frame, with freedom to strafe.
                var diff=patrols[fieldEnemy].pos-walkPos;
                if(!steadyView && diff.sqrMagnitude>.05f){
                    float aim=Mathf.Atan2(diff.x,diff.z)*Mathf.Rad2Deg;
                    float error=Mathf.DeltaAngle(worldYaw,aim);
                    if(Mathf.Abs(error)>35)worldYaw=Mathf.MoveTowardsAngle(worldYaw,aim-Mathf.Sign(error)*25,dt*175);
                }
            }
            Vector3 before=walkVelocity;
            walkVelocity=Vector3.MoveTowards(walkVelocity,target,dt*(FieldActive?65:22));
            CheckCup(dt,jump && !journal,before);
            Vector3 p=walkPos+Vector3.right*walkVelocity.x*dt;if(Walkable(p))walkPos=p;else walkVelocity.x=0;
            p=walkPos+Vector3.forward*walkVelocity.z*dt;if(Walkable(p))walkPos=p;else walkVelocity.z=0;
            if(jump && !journal && worldY<=0)worldVy=6;
            if(worldY>0 || worldVy>0){worldVy-=19*dt;worldY=Mathf.Max(0,worldY+worldVy*dt);if(worldY==0)worldVy=0;}
            walkVelocity=new Vector3(walkVelocity.x,0,walkVelocity.z);
            Vector3 face=target.sqrMagnitude>.01f?target.normalized:explorer.root.forward;
            FieldTick(dt);
            if(!mounted){
                explorer.Set(FieldPlayerPose(face),false);
                explorer.GroundLevel=Ground(walkPos);
                explorer.UpdatePose(dt,145,false,Vector3.zero,!FieldActive,FieldActive);FieldCelebrate(target);
            }
            AnimalTick(dt);
            mentor.UpdatePose(dt,100,false,Vector3.zero,true);
            for(int i=0;i<4;i++){var m=scrollMarkers[i];m.gameObject.SetActive((scrolls&(1<<i))==0);}
            nearSite=-1;float best=3.1f;
            for(int i=0;i<9;i++){
                Vector3 q=i==0?MasterSite:i<=4?ScrollSites[i-1]:TrialSites[i-5];float d=Vector3.Distance(walkPos,q);
                if(d<best){best=d;nearSite=i;}
            }
            FerryTick(dt);
            if(FieldActive)nearSite=-1;
            SupplyTick(dt);HallTickOutside(dt);
            if(mounted){nearSite=nearSupply=-1;}
            if(interact && !racing && !FieldActive)WorldAction();
            if(inWorld && indoor<0 && !expedition)WorldCamera(false);
        }
        void WorldAction(){
            if(TryPublicDoor())return;
            if(mounted){Dismount();return;}
            if(nearHall==3){Mount();return;}
            if(nearHall>=0){EnterHall(nearHall);return;}
            if(nearSupply>=0)InteractSupply();else WorldInteract();
        }
        string WorldActionLabel()=>PublicDoorNear()?"Enter building":mounted?"Dismount":nearHall==3?"Mount horse":nearHall>=0?"Enter "+HallNames[nearHall]:nearSupply>=0?SupplyName(nearSupply):nearSite>=0?SiteLabel(nearSite):"";
        void WorldInteract(){
            if(FieldActive || nearSite<0 || racing || ferryDialog>=0)return;
            if(nearSite>=9){OpenFerry(nearSite-9);return;}
            
            issue="";
            if(nearSite==0 && metMaster){
                if((scrolls&1)==0)ShowQuestDialogue("Master Ren","Find Lin’s manuscript in the bamboo garden west of here. Then follow the trial marker. Your main story is in the quest map.");
                else ShowQuestDialogue("Master Ren",carrying?"Take the tea to the riverside pavilion. Walk gently.":"If you wish to learn Lin’s balance exercise, carry a cup of tea east to the riverside manuscript. Walk gently. This is an optional challenge.",!carrying);
                return;
            }else if(nearSite==2 && carrying){
                SetCup(false);teaRetry=false;Unlock(9);CompleteMission("Tea delivered");ShowQuestDialogue("Challenge complete","You delivered Lin’s cup. Steady hands achievement earned. Your previous objective has resumed.");return;
            }else if(nearSite==0){metMaster=true;PlayerPrefs.SetInt("ote.legacy.master",1);PlayerPrefs.Save();FollowSchool();SaveMissionSelection();ShowQuestDialogue("Master Ren","The league wants to buy our school. Find Lin’s manuscript in the bamboo garden to the west, then enter its trial. Win three rounds to prove your skill.");return;}
            else if(nearSite<=4){int i=nearSite-1;scrolls|=1<<i;PlayerPrefs.SetInt("ote.legacy.scrolls",scrolls);PlayerPrefs.Save();if((scrolls&15)==15)Unlock(8);ShowQuestDialogue("Manuscript "+(i+1)+" • "+Places[i],Lore[i]+(i==cleared && metMaster?" The local trial is now available.":""));return;}
            else{
                int i=nearSite-5;
                if(!metMaster)worldNotice="Speak with Master Ren first (gold dot on the map).";
                else if((scrolls&(1<<i))==0)worldNotice="Find this district's scroll before entering its trial.";
                else if(i>cleared)worldNotice="Complete the previous trial first.";
                else {chapter=i;Connect("story");return;}
            }
            noticeUntil=Time.unscaledTime+12;
        }
        string SiteLabel(int i)=>i>=9?FerryLabel(i-9):i==0 && metMaster && (scrolls&1)!=0?"Speak to Master Ren":i==2 && carrying?"Serve the tea":i==0?"Master Ren":i<=4?Places[i-1]+" manuscript":Places[i-5];
        void ReleaseWorld(){
            ReleaseHalls();ReleaseSupplies();ReleasePatrols();ReleaseFerry();
            if(explorer!=null)explorer.Release();if(mentor!=null)mentor.Release();
            if(rainMaterial)Destroy(rainMaterial);if(valleyRain)Destroy(valleyRain.gameObject);
            if(dawnSky)Destroy(dawnSky);
        }
    }
}
