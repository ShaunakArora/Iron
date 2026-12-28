using System.Collections.Generic;
using UnityEngine;

namespace Overlook {
    public sealed partial class RoofDuel {
        readonly HashSet<Collider> worldSolids=new HashSet<Collider>();
        readonly Collider[] worldHits=new Collider[96];
        readonly List<WorldDoor> doors=new List<WorldDoor>();
        bool publicRoom;
        Transform publicRoomRoot;
        Vector3 publicExit,publicBase;
        string publicName;
        static bool IsHub(Vector3 p)=>p.x>=-166 && p.x<=190 && p.z>=-104 && p.z<=124;
        void PrepareWorldTile(GameObject[] objects){
            worldSolids.RemoveWhere(c=>!c);doors.RemoveAll(d=>!d);
            foreach(var ob in objects)PrepareWorldGeometry(ob.transform);
            Physics.SyncTransforms();
        }
        void LinkTerrainNeighbors(){
            if(reachScenes==null || reachScenes.Length!=25)return;
            Terrain Lookup(int x,int z){if(x<0 || z<0 || x>=5 || z>=5)return null;return mountain.TryGetValue(reachScenes[z*5+x],out var n)?n:null;}
            for(int z=0;z<5;z++)for(int x=0;x<5;x++){var t=Lookup(x,z);if(t)t.SetNeighbors(Lookup(x-1,z),Lookup(x,z+1),Lookup(x+1,z),Lookup(x,z-1));}
        }
        void PrepareWorldGeometry(Transform root){
            // No collision for foliage cards, particles, disabled mesh objects, or invisible helpers.
            foreach(var c in root.GetComponentsInChildren<Collider>(true)){
                if(c is TerrainCollider || c.name=="Horse" || !c.gameObject.activeInHierarchy)continue;
                var r=c.GetComponent<Renderer>();
                bool treeTrunk=c is BoxCollider && c.GetComponent<LODGroup>() && c.GetComponentInChildren<MeshRenderer>();
                if(!treeTrunk && !c.GetComponent<WorldSolid>() && (!r || !r.enabled || !r.gameObject.activeInHierarchy)){c.enabled=false;continue;}
                if(c.enabled && !c.isTrigger)worldSolids.Add(c);
            }
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true)){
                string n=r.name;
                bool building=n.StartsWith("Village ") || n.EndsWith(" eaves") || n.StartsWith("Coastal house") || n.StartsWith("Coastal shrine") || n.StartsWith("Moss Rock") || n.StartsWith("Torii") || n.StartsWith("Pagoda") || n.StartsWith("Shrine interior") || n.StartsWith("Gallery walls") || n.StartsWith("Stonework") || n.StartsWith("Room wall");
                if(r.GetComponent<BoxCollider>())continue;
                if(!building || !r.enabled || !r.gameObject.activeInHierarchy || n.StartsWith("Village 695043"))continue;
                var filter=r.GetComponent<MeshFilter>();if(!filter || !filter.sharedMesh)continue;
                var mesh=r.GetComponent<MeshCollider>();if(!mesh)mesh=r.gameObject.AddComponent<MeshCollider>();
                mesh.sharedMesh=filter.sharedMesh;mesh.enabled=true;worldSolids.Add(mesh);
            }
            foreach(var d in root.GetComponentsInChildren<WorldDoor>(true))if(!doors.Contains(d))doors.Add(d);
            // Sync once per tile or at the village/room boundary.
        }
        bool VisibleClear(Vector3 lower,float radius,float length){
            int count=Physics.OverlapCapsuleNonAlloc(lower,lower+Vector3.up*length,radius,worldHits,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)if(worldHits[i] && worldHits[i].enabled && worldHits[i].gameObject.activeInHierarchy && worldSolids.Contains(worldHits[i]))return false;
            return true;
        }
        bool GroundClear(Vector3 p,float radius,float height){
            float y=Ground(p);
            return VisibleClear(new Vector3(p.x,y+radius+.12f,p.z),radius,Mathf.Max(0,height-2*radius-.12f));
        }
        bool HorseObstructs(Vector3 p){
            if(horse==null || !horse.root.gameObject.activeInHierarchy)return false;
            Vector3 diff=p-horsePos;Vector3 right=Vector3.Cross(Vector3.up,horseFacing);
            float z=Vector3.Dot(diff,horseFacing),x=Vector3.Dot(diff,right);
            return Mathf.Abs(x)<.80f && Mathf.Abs(z)<1.40f && diff.sqrMagnitude<(walkPos-horsePos).sqrMagnitude;
        }
        WorldDoor ClosestPublicDoor(){
            if(mounted || racing || carrying || FieldActive || indoor>=0 || publicRoom)return null;
            WorldDoor nearest=null;float best=3.0f*3.0f;
            foreach(var door in doors){
                if(!door || !door.gameObject.activeInHierarchy)continue;
                var at=door.Entrance;float d=(Bank(at.x,at.z)-walkPos).sqrMagnitude;
                if(d<best){nearest=door;best=d;}
            }
            return nearest;
        }
        bool PublicDoorNear()=>ClosestPublicDoor()!=null;
        string PublicDoorName(){var door=ClosestPublicDoor();return door?door.displayName:"House";}
        bool TryPublicDoor(){
            if(nearHall>=0 && IsHub(walkPos))return false;
            var door=ClosestPublicDoor();if(!door || !door.interior)return false;
            publicExit=Bank(door.Entrance.x,door.Entrance.z);publicName=door.displayName;nearHall=nearSite=nearSupply=-1;
            publicRoom=true;worldVelocityReset();worldTouch=Vector2.zero;
            publicRoomRoot=Instantiate(door.interior,transform).transform;
            publicBase=new Vector3(0,1800,0);publicRoomRoot.position=publicBase;
            publicRoomRoot.localScale=Vector3.one;PrepareWorldGeometry(publicRoomRoot);Physics.SyncTransforms();
            explorer.root.SetParent(publicRoomRoot,true);village.gameObject.SetActive(false);
            foreach(var pair in loadedRoots)if(pair.Key!=arenaWanted)foreach(var ob in pair.Value)if(ob)ob.SetActive(false);
            if(valleyRain)valleyRain.gameObject.SetActive(false);
            roomPos=Bank(0,-2.6f);roomYaw=0;PublicPose(Vector3.zero,.01f,true);
            return true;
        }
        void PublicPose(Vector3 velocity,float dt,bool snap){
            Vector3 face=velocity.sqrMagnitude>.01f?velocity.normalized:explorer.root.forward;
            explorer.GroundLevel=publicBase.y;
            explorer.Set(new Fighter{x=roomPos.x,z=roomPos.z,fx=face.x,fz=face.z,mx=velocity.x,mz=velocity.z,action="idle"},snap);
            explorer.UpdatePose(dt,250,false,Vector3.zero,true,false,true);
            explorer.root.position=new Vector3(roomPos.x,publicBase.y,roomPos.z);
            Vector3 focus=explorer.root.position+Vector3.up*1.35f;
            Vector3 goal=focus+Quaternion.Euler(12,roomYaw,0)*Vector3.back*2.8f;
            goal.x=Mathf.Clamp(goal.x,-3.25f,3.25f);goal.z=Mathf.Clamp(goal.z,-3.25f,3.25f);
            cam.transform.position=Vector3.Lerp(cam.transform.position,goal,snap?1:1-Mathf.Exp(-14*dt));
            cam.transform.LookAt(focus);
        }
        bool PublicClear(Vector3 p)=>Mathf.Abs(p.x)<3.25f && Mathf.Abs(p.z)<3.25f && VisibleClear(new Vector3(p.x,publicBase.y+.43f,p.z),.30f,1.02f);
        void PublicRoomTick(){
            if(BackPressed() || Pressed(EdgeAction.Interact) && roomPos.z< -1.9f){LeavePublicRoom();return;}
            float dt=Mathf.Min(.05f,Time.deltaTime);
            var input=worldTouch+new Vector2(Axis(EdgeAction.Right,EdgeAction.Left),Axis(EdgeAction.Forward,EdgeAction.Back));worldTouch=Vector2.zero;
            roomYaw+=Axis(EdgeAction.OrbitRight,EdgeAction.OrbitLeft)*100*dt;
            var step=Quaternion.Euler(0,roomYaw,0)*Vector3.ClampMagnitude(Bank(input.x,input.y),1)*2.2f*dt;
            var before=roomPos;var p=roomPos+Vector3.right*step.x;if(PublicClear(p))roomPos=p;
            p=roomPos+Vector3.forward*step.z;if(PublicClear(p))roomPos=p;
            PublicPose((roomPos-before)/Mathf.Max(.001f,dt),dt,false);
        }
        void LeavePublicRoom(){
            publicRoom=false;explorer.root.SetParent(village,true);
            if(publicRoomRoot)Destroy(publicRoomRoot.gameObject);
            village.gameObject.SetActive(true);
            if(valleyRain){valleyRain.gameObject.SetActive(true);valleyRain.Play();}
            walkPos=publicExit;expedition=!IsHub(walkPos);
            if(expedition){waitingPass=true;worldVelocityReset();}else {Physics.SyncTransforms();PlacePlayer(publicExit,180);}
        }
        void PublicRoomHUD(){
            ShadowText(24,24,420,40,publicName,25,Paper,TextAnchor.MiddleLeft);
            if(Button(W-194,22,170,44,"Leave house")){LeavePublicRoom();return;}
            if(roomPos.z< -1.9f && InteractionPrompt("Door","leave",H-154))LeavePublicRoom();
            if(touch)WalkingPad();
        }
        static readonly string[] PortNames={"East Coast Ferry","Eastern Isle Ferry","South Coast Ferry","Southern Isle Ferry","North Coast Ferry","Northern Isle Ferry"};
        static readonly Vector3[] Ports={Bank(7390,-1000),Bank(8260,-1000),Bank(2611,-8991),Bank(3900,-10967),Bank(474,7395),Bank(2177,12045)};
        void DiscoverCoast(){
            int port=NearbyPort();if(port<0)return;
            int seen=PlayerPrefs.GetInt("iv.coast.visited",0);
            if((seen & (1<<port))!=0)return;
            PlayerPrefs.SetInt("iv.coast.visited",seen | (1<<port));coins=Mathf.Min(9999,coins+20);SaveSupplies();
            Notice(PortNames[port]+" discovered  ·  +20 coins",4);
        }
        int NearbyPort(){
            for(int i=0;i<Ports.Length;i++)if((walkPos-Ports[i]).sqrMagnitude<144)return i;
            return -1;
        }
        bool TryFerry(){
            int port=NearbyPort();if(port<0 || waitingPass || carrying || racing || FieldActive)return false;
            mounted=false;walkPos=Ports[port^1]+Vector3.right*3;waitingPass=true;reachMap=false;worldVelocityReset();
            return true;
        }
        Texture2D coastMap;
        void RegionalMap(){
            if(!coastMap)coastMap=Resources.Load<Texture2D>("CoastMap");
            RectFill(0,0,W,H,Tint);
            float size=Mathf.Min(H-100,W-250),x=(W-size)*.5f,y=(H-size)*.5f;
            RectFill(x-15,y-39,size+30,size+55,Ink);
            Type(x,y-34,size,32,"30 × 30 km   •   Ironveil coast",21,Paper,true);
            if(coastMap)GUI.DrawTexture(new Rect(x,y,size,size),coastMap);
            Vector2 MapPoint(Vector3 p)=>new Vector2(x+(p.x+Half)/30000*size,y+(Half-p.z)/30000*size);
            var here=MapPoint(walkPos);Diamond(here.x,here.y,10,Paper);
            var home=MapPoint(Vector3.zero);Diamond(home.x,home.y,10,Lime);
            for(int i=0;i<Ports.Length;i++){var port=MapPoint(Ports[i]);RectFill(port.x-4,port.y-4,8,8,Blue);}
            var m=CurrentMission();if(m.route){var goal=MapPoint(m.point);Diamond(goal.x,goal.y,9,Lime);}
            if(Button(x+size-106,y-34,106,30,"Close"))reachMap=false;
            if(expedition && !carrying && !racing && Button(x-116,y+8,108,44,"Return home")){
                reachMap=false;mounted=false;waitingPass=false;
                walkPos=FlatPoint(playerArrival,Bank(0,-17));horsePos=StableSite;expedition=false;
                PlacePlayer(walkPos,0);AnimalTick(.016f);
            }
            Type(x,y+size+3,size,22,"White: Ronin    Gold: objective    Blue: ferry terminals",14,Paper,true);
        }
    }
}
