using System.Collections.Generic;
using UnityEngine;

namespace Overlook {
    public sealed partial class RoofDuel {
        // Exterior footprints are added before FerryPaths builds its navigation field.
        readonly Vector3[] HallSites={Bank(13,-10),Bank(12,18),Bank(84,38)};
        static readonly float[] HallWidths={1.9f,2f,1.65f},HallDepths={1.5f,1.6f,1.35f};
        static readonly string[] HallNames={"Nan's tea house","Cloud Gate temple","Hidden hermitage"};
        static readonly string[] HallPeople={"Nan","Liang","Hermit"};
        readonly Transform[] rooms=new Transform[3];
        readonly Boxer[] hallKeepers=new Boxer[3];
        Transform hallStage;
        Boxer stablehand;
        Vector3 StableHandSite=>StableSite+Bank(1,1);
        int indoor=-1,nearHall=-1;
        Vector3 roomPos;
        float roomYaw;
        Vector3 HallDoor(int i)=>HallSites[i]+Vector3.back*(HallDepths[i]+2.65f);
        Vector3 RoomBase(int i)=>rooms[i].position;
        Vector3 RoomPerson(int i)=>RoomBase(i)+new Vector3(0,0,2.45f);
        float RoomFloor(int i)=>RoomBase(i).y;
        void BuildHalls(){
            hallStage=SkyDeck.Pivot(village,"Walk-in buildings",Vector3.zero);
            for(int i=0;i<3;i++){
                Transform placed=authoredHalls!=null && i<authoredHalls.Length?authoredHalls[i]:null;
                if(placed)HallSites[i]=Bank(placed.position.x,placed.position.z);
                Vector3 at=valley.At(HallSites[i]);float w=HallWidths[i],d=HallDepths[i];solid.Add(new Rect(at.x-w,at.z-d,w*2,d*2));
                
                if(placed)placed.position=at;
                BuildRoom(i);
            }
            stablehand=new Boxer(deck,hallStage,1,1,true,false,"Stablehand"){Landscape=valley};
            stablehand.root.name="Stablehand";
        }
        public Transform[] authoredRooms=new Transform[3];
        void BuildRoom(int i){
            Transform r=authoredRooms!=null && i<authoredRooms.Length?authoredRooms[i]:null;
            if(!r)throw new System.InvalidOperationException("Missing interior for "+HallNames[i]);
            rooms[i]=r;r.SetParent(transform,true);r.gameObject.SetActive(true);PrepareWorldGeometry(r);
            hallKeepers[i]=new Boxer(deck,r,1,i==0?3:2,true,false,HallPeople[i]);
            hallKeepers[i].root.name=HallPeople[i];
            r.gameObject.SetActive(false);
        }
        void EnterHall(int index){
            if(indoor>=0 || mounted || racing || carrying || FieldActive)return;
            indoor=index;nearHall=-1;hallDialog=false;bagOpen=false;lessonActive=false;
            noticeUntil=0;worldVelocityReset();worldTouch=Vector2.zero;nearSite=nearSupply=-1;
            village.gameObject.SetActive(false);rooms[index].gameObject.SetActive(true);if(valleyRain)valleyRain.gameObject.SetActive(false);
            // Reparent into the isolated room while the outdoor world is inactive.
            explorer.root.SetParent(rooms[index],true);
            roomPos=RoomBase(index)+Vector3.back*3.05f;roomPos.y=0;roomYaw=0;
            explorer.GroundLevel=RoomFloor(index);
            explorer.Set(new Fighter{x=roomPos.x,z=roomPos.z,fx=0,fz=1,action="idle"},true);
            explorer.root.position=new Vector3(roomPos.x,RoomFloor(index),roomPos.z);
            var keeper=hallKeepers[index];var p=RoomPerson(index);
            keeper.GroundLevel=RoomFloor(index);keeper.Set(new Fighter{x=p.x,z=p.z,fx=0,fz=-1,action="idle"},true);
            keeper.root.position=p;
            if(index==2 && !hiddenFound){hiddenFound=true;SaveJourney();Unlock(15);
                if(journeyTarget==2 && letterChoice==0){FollowSchool();CompleteMission("Hermitage discovered");}}
            Physics.SyncTransforms();RoomCamera(true);
        }
        void LeaveHall(bool returnOutside){
            if(indoor<0)return;
            int was=indoor;StopLesson();indoor=-1;hallDialog=false;hallIntro=0;
            if(explorer!=null && explorer.root)explorer.root.SetParent(village,true);
            rooms[was].gameObject.SetActive(false);
            if(returnOutside){
                village.gameObject.SetActive(true);if(valleyRain){valleyRain.gameObject.SetActive(true);valleyRain.Play();}
                Vector3 exit=HallDoor(was);if(TerrainClear(exit+Vector3.back*.35f))exit+=Vector3.back*.35f;PlacePlayer(exit,180);nearHall=-1;
            }
        }
        bool RoomClear(Vector3 p){
            Vector3 r=p-RoomBase(indoor);
            if(Mathf.Abs(r.x)>3.70f || Mathf.Abs(r.z)>3.72f)return false;
            if(!VisibleClear(new Vector3(p.x,RoomFloor(indoor)+.45f,p.z),.29f,1.25f))return false;
            Vector3 n=RoomPerson(indoor);n.y=0;
            if((p-n).sqrMagnitude<.69f*.69f)return false;
            return true;
        }
        void RoomCamera(bool snap){
            if(!cam || indoor<0)return;
            Vector3 at=explorer.root.position+Vector3.up*1.30f;
            Vector3 back=Quaternion.Euler(13,roomYaw,0)*Vector3.back;
            Vector3 pos=at+back*3.3f;var origin=RoomBase(indoor);
            pos.x=Mathf.Clamp(pos.x,origin.x-3.7f,origin.x+3.7f);
            pos.z=Mathf.Clamp(pos.z,origin.z-3.7f,origin.z+3.7f);
            pos.y=Mathf.Clamp(pos.y,origin.y+.65f,origin.y+2.97f);
            cam.transform.position=Vector3.Lerp(cam.transform.position,pos,snap?1:1-Mathf.Exp(-14*Time.deltaTime));
            Vector3 delta=at-cam.transform.position;if(delta.sqrMagnitude>.001f)cam.transform.rotation=Quaternion.LookRotation(delta);
        }
        void RoomTick(float dt){
            Vector2 input=worldTouch;worldTouch=Vector2.zero;worldJump=false;
            if(BackPressed()){
                if(hallIntro>0){hallIntro=0;return;}
                if(lessonActive || lessonResult){StopLesson();hallDialog=true;return;}
                if(hallDialog){hallDialog=false;return;}
                if(bagOpen){bagOpen=false;return;}
                LeaveHall(true);return;
            }
            if(bagOpen){if(Pressed(EdgeAction.Inventory))bagOpen=false;return;}
            if(lessonActive){LessonTick(dt);return;}
            if(lessonResult)return;
            if(hallIntro>0){CinematicTick(dt);return;}
            if(hallDialog){HallTalkTick(dt);return;}
            if(Pressed(EdgeAction.Inventory)){bagOpen=true;return;}
            input+=new Vector2(Axis(EdgeAction.Right,EdgeAction.Left),Axis(EdgeAction.Forward,EdgeAction.Back));
            roomYaw+=Axis(EdgeAction.OrbitRight,EdgeAction.OrbitLeft)*100*dt;
#if ENABLE_INPUT_SYSTEM
            var mouse=UnityEngine.InputSystem.Mouse.current;
            if(mouse!=null && mouse.rightButton.isPressed)roomYaw+=mouse.delta.ReadValue().x*.18f;
#else
            if(Input.GetMouseButton(1))roomYaw+=Input.GetAxis("Mouse X")*3;
#endif
            Vector3 step=Quaternion.Euler(0,roomYaw,0)*new Vector3(input.x,0,input.y);
            step=Vector3.ClampMagnitude(step,1)*2.20f*dt;Vector3 before=roomPos;
            var p=roomPos+Vector3.right*step.x;if(RoomClear(p))roomPos=p;
            p=roomPos+Vector3.forward*step.z;if(RoomClear(p))roomPos=p;
            RoomPose((roomPos-before)/Mathf.Max(dt,.001f),dt);
            if(Pressed(EdgeAction.Interact))RoomInteract();
            if(indoor>=0)RoomCamera(false);
        }
        void RoomPose(Vector3 velocity,float dt){
            Vector3 face=velocity.sqrMagnitude>.01f?velocity.normalized:explorer.root.forward;
            explorer.Set(new Fighter{x=roomPos.x,z=roomPos.z,fx=face.x,fz=face.z,mx=velocity.x,mz=velocity.z,action="idle"},false);
            explorer.GroundLevel=RoomFloor(indoor);explorer.UpdatePose(dt,250,false,Vector3.zero,true,false,true);
            var keeper=hallKeepers[indoor];var p=RoomPerson(indoor);
            Vector3 aim=(roomPos-new Vector3(p.x,0,p.z)).normalized;
            keeper.Set(new Fighter{x=p.x,z=p.z,fx=aim.x,fz=aim.z,action="idle"},false);
            keeper.UpdatePose(dt,250,false,Vector3.zero,true,false,true);
        }
        bool AtRoomDoor()=>roomPos.z-RoomBase(indoor).z< -2.3f && Mathf.Abs(roomPos.x-RoomBase(indoor).x)<1.6f;
        bool AtRoomKeeper(){var p=RoomPerson(indoor);p.y=0;return (p-roomPos).sqrMagnitude<7;}
        void RoomInteract(){
            if(AtRoomKeeper()){hallDialog=true;hallIntro=2.4f;return;}
            if(AtRoomDoor())LeaveHall(true);
        }
        void HallTalkTick(float dt){
            RoomPose(Vector3.zero,dt);var k=hallKeepers[indoor];k.Converse(Time.time);
            Vector3 focus=k.root.position+Vector3.up*1.36f;
            Vector3 view=focus+k.root.forward*2.12f+k.root.right*.44f;
            cam.transform.position=Vector3.Lerp(cam.transform.position,view,1-Mathf.Exp(-6*dt));
            cam.transform.rotation=Quaternion.LookRotation(focus-cam.transform.position);
        }
        void CinematicTick(float dt){
            hallIntro=Mathf.Max(0,hallIntro-dt);HallTalkTick(dt);
        }
        void HallTickOutside(float dt){
            ExpeditionTick();
            nearHall=-1;
            stablehand.GroundLevel=Ground(StableHandSite);
            Vector3 face=(walkPos-StableHandSite);face=face.sqrMagnitude>.01f?face.normalized:Vector3.forward;
            if((walkPos-StableHandSite).sqrMagnitude<28*28){
                bool snap=!stablehand.root.gameObject.activeSelf;stablehand.root.gameObject.SetActive(true);
                stablehand.Set(new Fighter{x=StableHandSite.x,z=StableHandSite.z,fx=face.x,fz=face.z,action="idle"},snap);
                if(snap)stablehand.root.position=valley.At(StableHandSite);
                stablehand.UpdatePose(dt,145,false,Vector3.zero,true);
            }else stablehand.root.gameObject.SetActive(false);
            if(racing || carrying || FieldActive || mounted || worldY>.1f)return;
            float best=3.1f*3.1f;
            for(int i=0;i<3;i++){
                float d=(walkPos-HallDoor(i)).sqrMagnitude;
                if(d<best){nearHall=i;best=d;}
            }
            if((walkPos-horsePos).sqrMagnitude<6.25f && nearHall<0)nearHall=3;
        }
        void ReleaseHalls(){
            foreach(var keeper in hallKeepers)keeper?.Release();
            stablehand?.Release();
        }
    }
}
