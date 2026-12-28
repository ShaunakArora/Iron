using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
namespace Overlook {
    public sealed partial class RoofDuel {
        [Header("Weapon arts in roster order")]
        public GameObject[] weaponPrefabs;
        [Header("Sky panoramas")]
        public Texture2D sunset,overcast,snowfield;
        [Header("Optional attachments • supply licensed prefabs")]
        public GameObject teaBowl,riverSeal,guardianMedal,travelSatchel,jadeToken,silkSash;
        [Header("Optional wildlife • place animated instances under Village Cast")]
        public GameObject crow,fox,koi;
        [Header("Coastal world streaming")]
        public float gallopSpeed=14f;
        public float streamMargin=280;
        public string[] reachScenes;
        public string[] arenaScenes;
        static readonly string[] ArenaTitles={"Blade Terrace"};
        int stageIndex;
        string arenaWanted="";
        bool expedition,waitingPass,reachMap;
        const float Span=6000,Half=15000;
        Vector3 originOffset;
        
        float windEnd,windNext;
        readonly Dictionary<string,GameObject[]> loadedRoots=new Dictionary<string,GameObject[]>();
        readonly Dictionary<string,Terrain> mountain=new Dictionary<string,Terrain>();
        readonly Dictionary<string,Transform> landmarks=new Dictionary<string,Transform>();
        readonly HashSet<string> wanted=new HashSet<string>();
        readonly HashSet<string> unloading=new HashSet<string>();
        readonly HashSet<string> failedScenes=new HashSet<string>();
        readonly List<string> discard=new List<string>();
        AsyncOperation pendingScene;
        string pendingName;
        Material passSky;
        ParticleSystem wind;
        string areaIssue="";
        int Tile(float x)=>Mathf.Clamp(Mathf.FloorToInt((x+Half)/Span),0,4);
        int TileIndex(Vector3 p)=>Tile(p.z)*5+Tile(p.x);
        Vector3 AtlasPoint=>walkPos+originOffset;
        string AtTile(Vector3 p)=>reachScenes[TileIndex(p)];
        void StartAtlas(){
            stageIndex=0;

        }
        void NextStage(){stageIndex=0;}
        void StartArena(){
            areaIssue="";arenaWanted="BladeTerrace";failedScenes.Remove(arenaWanted);deck.Visible(false);
        }
        void StopArena(){
            if(arenaWanted=="")return;
            ForgetScene(arenaWanted);
            arenaWanted="";
            if(deck!=null)deck.Visible(true);
            if(cam)cam.clearFlags=CameraClearFlags.SolidColor;
            RenderSettings.fogColor=SkyDeck.Hex("E1A18C");RenderSettings.fogStartDistance=18;RenderSettings.fogEndDistance=115;
            if(passSky){RenderSettings.skybox=previousStageSky;Destroy(passSky);passSky=null;}
        }
        Material previousStageSky;
        void SetPanoramas(){
            if(!dawnSky)return;
            dawnSky.SetTexture("_Sunset",sunset);dawnSky.SetTexture("_Overcast",overcast);
            dawnSky.SetTexture("_Snowfield",snowfield);
        }
        void ShowArena(){
            deck.Visible(false);
            var shader=Resources.Load<Shader>("EdgeHorizon");
            if(!shader || !shader.isSupported || passSky)return;
            previousStageSky=RenderSettings.skybox;
            passSky=new Material(shader);
            passSky.SetTexture("_Sunset",overcast?overcast:sunset);
            RenderSettings.skybox=passSky;cam.clearFlags=CameraClearFlags.Skybox;
            RenderSettings.fogColor=SkyDeck.Hex("9DAFBA");RenderSettings.fogStartDistance=35;RenderSettings.fogEndDistance=140;
        }
        void DisposeAtlas(){
            Shader.SetGlobalVector("_TrailWind",Vector4.zero);
            if(passSky){RenderSettings.skybox=previousStageSky;Destroy(passSky);}
            if(windMaterial)Destroy(windMaterial);
            if(contactMaterial)Destroy(contactMaterial);
        }
        bool Want(string key)=>key!="" && (arenaWanted==key || inWorld && indoor<0 && !publicRoom && wanted.Contains(key));
        void ForgetScene(string key){
            if(loadedRoots.TryGetValue(key,out var objects))foreach(var obj in objects)if(obj)obj.SetActive(false);
            loadedRoots.Remove(key);mountain.Remove(key);landmarks.Remove(key);LinkTerrainNeighbors();
            if(!SceneManager.GetSceneByName(key).isLoaded || unloading.Contains(key))return;
            var op=SceneManager.UnloadSceneAsync(key);
            if(op!=null){unloading.Add(key);op.completed+=_=>unloading.Remove(key);}
        }
        void RegisterScene(string key){
            Scene s=SceneManager.GetSceneByName(key);
            if(!s.IsValid() || !s.isLoaded){failedScenes.Add(key);areaIssue="Could not load "+key;return;}
            var objects=s.GetRootGameObjects();
            loadedRoots[key]=objects;
            if(!Want(key)){ForgetScene(key);return;}
            if(key==arenaWanted){
                var usable=new List<VaultLantern>();
                foreach(var item in objects)usable.AddRange(item.GetComponentsInChildren<VaultLantern>(true));
                localFight?.BindLanterns(usable.ToArray());
                ShowArena();return;
            }
            foreach(var ob in objects){
                
                if(ob.name.StartsWith("Pass "))landmarks[key]=ob.transform;
                var t=ob.GetComponent<Terrain>();
                if(!t || !t.terrainData)continue;
                mountain[key]=t;
                t.heightmapPixelError=qualityMode==0?10:qualityMode==1?6:3;
                t.basemapDistance=qualityMode==0?150:350;
            }
            PrepareWorldTile(objects);
            LinkTerrainNeighbors();
            if(!mountain.ContainsKey(key)){areaIssue="Check TerrainData in "+key;failedScenes.Add(key);ForgetScene(key);}
        }
        void StreamAtlas(){
            if(!inWorld && arenaWanted=="" && loadedRoots.Count==0 && pendingScene==null)return;
            wanted.Clear();
            string active="";
            if(inWorld && indoor<0 && !publicRoom && reachScenes!=null && reachScenes.Length==25){
                Vector3 p=AtlasPoint;active=AtTile(p);
                float border=VisualTier==0?280:850;
                for(int z=Tile(p.z-border);z<=Tile(p.z+border);z++)
                    for(int x=Tile(p.x-border);x<=Tile(p.x+border);x++)wanted.Add(reachScenes[z*5+x]);
            }
            if(pendingScene!=null && pendingScene.isDone){pendingScene=null;RegisterScene(pendingName);}
            discard.Clear();
            foreach(var pair in loadedRoots)if(!Want(pair.Key))discard.Add(pair.Key);
            foreach(string item in discard)ForgetScene(item);
            if(pendingScene!=null)return;
            if(arenaWanted!="" && RequestScene(arenaWanted))return;
            if(active!="" && RequestScene(active))return;
            foreach(string key in wanted)if(RequestScene(key))break;
        }
        bool RequestScene(string key){
            if(loadedRoots.ContainsKey(key) || unloading.Contains(key) || failedScenes.Contains(key))return false;
            if(!Application.CanStreamedLevelBeLoaded(key)){
                failedScenes.Add(key);areaIssue="Add "+key+" to the build scene list.";Debug.LogWarning(areaIssue);return false;
            }
            pendingName=key;pendingScene=SceneManager.LoadSceneAsync(key,LoadSceneMode.Additive);
            if(pendingScene==null){failedScenes.Add(key);areaIssue="Load failed for "+key;}
            return pendingScene!=null;
        }
        float ReachGround(float x,float z){
            if(reachScenes==null || reachScenes.Length!=25)return valley.HubGround(x,z);
            string key=AtTile(Bank(x,z)+originOffset);
            if(!mountain.TryGetValue(key,out var t) || !t)return 0;
            float terrain=t.SampleHeight(new Vector3(x,0,z))+t.transform.position.y;
            // The editable foothill apron connects the old village to the central terrain.
            float apron=Mathf.Max(Mathf.Abs(x-12)-178,Mathf.Abs(z-10)-114);
            if(apron<48 && apron>=0){
                float blend=Mathf.SmoothStep(0,1,apron/48);
                return Mathf.Lerp(valley.HubGround(x,z),terrain,blend)+.025f*(1-blend);
            }
            return terrain;
        }
        bool HighPassClear(Vector3 p){
            if(IsHub(p))return GroundClear(p,.32f,1.55f);
            if(reachScenes==null || reachScenes.Length!=25 || Mathf.Abs(p.x)>Half-2 || Mathf.Abs(p.z)>Half-2 || !mountain.ContainsKey(AtTile(p)))return false;
            float y=Ground(p);if(Mathf.Abs(Ground(p+Vector3.right)-y)>.95f || Mathf.Abs(Ground(p+Vector3.forward)-y)>.95f)return false;
            return (y>=.12f || Mathf.Abs(p.x-12)<236 && Mathf.Abs(p.z-10)<172) && Mathf.Abs(y-Ground(walkPos))<1.15f && GroundClear(p,mounted?.62f:.32f,mounted?2.1f:1.55f);
        }
        void ReachTick(){
            if(waitingPass){
                if(BackPressed()){waitingPass=false;Switch(Page.Home);return;}
                if(!mountain.ContainsKey(AtTile(walkPos)))return;
                waitingPass=false;horsePos=walkPos+Vector3.right*2;PlacePlayer(walkPos,0);AnimalTick(.01f);WorldCamera(true);return;
            }
            nearHall=nearSite=nearSupply=-1;
            if(ReviewOverlayTick())return;
            if(BackPressed()){if(reachMap)reachMap=false;else if(bagOpen)bagOpen=false;else Switch(Page.Home);return;}
            if(Pressed(EdgeAction.Map))reachMap=!reachMap;
            if(Pressed(EdgeAction.Inventory))bagOpen=!bagOpen;
            if(reachMap || bagOpen){worldTouch=Vector2.zero;walkVelocity=Vector3.zero;return;}
            float dt=Mathf.Min(.05f,Time.deltaTime);ApplyValleyWeather(dt);
            if(dawnSky)dawnSky.SetFloat("_SnowMix",Mathf.InverseLerp(550,1100,Ground(walkPos)));
            if(Pressed(EdgeAction.Interact)){if(TryFerry() || TryPublicDoor())return;ReachRide();}
            var input=worldTouch+new Vector2(Axis(EdgeAction.Right,EdgeAction.Left),Axis(EdgeAction.Forward,EdgeAction.Back));worldTouch=Vector2.zero;
            worldYaw+=Axis(EdgeAction.OrbitRight,EdgeAction.OrbitLeft)*115*dt;
#if ENABLE_INPUT_SYSTEM
            var m=Mouse.current;
            if(m!=null && m.rightButton.isPressed){var delta=m.delta.ReadValue();worldYaw+=delta.x*.18f;tilt=Mathf.Clamp(tilt-delta.y*.12f,-14,48);}
#endif
            bool rush=Held(EdgeAction.Dodge) || touch && autoRun;
            float speed=mounted?(rush?gallopSpeed:7.1f):(rush?5.65f:2.7f);
            var move=Quaternion.Euler(0,worldYaw,0)*Bank(input.x,input.y);
            walkVelocity=Vector3.MoveTowards(walkVelocity,Vector3.ClampMagnitude(move,1)*speed,dt*(mounted?18:24));
            var p=walkPos+Vector3.right*walkVelocity.x*dt;if(Walkable(p))walkPos=p;else walkVelocity.x=0;
            p=walkPos+Vector3.forward*walkVelocity.z*dt;if(Walkable(p))walkPos=p;else walkVelocity.z=0;
            if(worldY<=0 && (worldJump || Pressed(EdgeAction.Jump)))worldVy=mounted?6.6f:6;
            worldJump=false;worldVy-=19*dt;worldY=Mathf.Max(0,worldY+worldVy*dt);if(worldY<=0)worldVy=0;
            AnimalTick(dt);
            if(!mounted){
                var face=move.sqrMagnitude>.01f?move.normalized:explorer.root.forward;
                explorer.Set(FieldPlayerPose(face),false);explorer.GroundLevel=Ground(walkPos);
                explorer.UpdatePose(dt,145,false,Vector3.zero,true);
            }
            DiscoverCoast();WindTick();WorldCamera(false);
        }
        void ReachRide(){
            if(waitingPass || worldY>0)return;
            if(mounted){Dismount();return;}
            if((horsePos-walkPos).sqrMagnitude<9)Mount();
            else {var at=walkPos+Quaternion.Euler(0,worldYaw,0)*Vector3.right*2.4f;if(HorseClear(at)){horsePos=at;horse.root.position=valley.At(at);}}
        }
        void ReachHUD(){
            if(waitingPass){Center(W/2-280,H/2-32,560,64,areaIssue==""?"Loading coastline…":areaIssue,23,Paper);return;}
            if(reachMap){RegionalMap();return;}
            var mission=CurrentMission();MissionHUD(mission);
            var target=mission.point-walkPos;
            float d=Mathf.DeltaAngle(worldYaw,Mathf.Atan2(target.x,target.z)*Mathf.Rad2Deg);
            if(mission.route)ShadowText(W*.5f-160,24,320,34,(Mathf.Abs(d)<20?"AHEAD":Mathf.Abs(d)>145?"TURN BACK":d>0?"RIGHT":"LEFT")+"  "+(target.magnitude/1000f).ToString("0.00")+" km",20,Lime);
            if(Button(W-194,22,170,44,"Regional map"))reachMap=true;
            if(Button(W-194,74,170,44,"Quests"))OpenQuestDrawer();
            if(Button(W-194,126,170,44,"Controls"))OpenWorldControls();
            if(Button(W-194,178,170,44,"Inventory"))bagOpen=true;
            if(Button(W-194,230,170,44,"Main menu")){Switch(Page.Home);return;}
            int port=NearbyPort();
            if(port>=0 && InteractionPrompt(PortNames[port],"take ferry",H-154)){TryFerry();return;}
            if(port<0 && PublicDoorNear() && InteractionPrompt(PublicDoorName(),"enter",H-154)){TryPublicDoor();return;}
            if(port<0 && !PublicDoorNear() && Button(W-194,282,170,44,mounted?"Dismount":"Call or mount horse"))ReachRide();
            if(Time.unscaledTime<noticeUntil)ShadowText(W/2-280,H-235,560,45,worldNotice,18,Paper);
            if(touch)WalkingPad();
        }
        void CallWind(){
            if(!expedition)RefreshGuide();
            windEnd=Time.time+3.25f;windNext=Time.time;
        }
        ParticleSystem embers;
        Material contactMaterial;
        void StrikeFlash(float intensity){
            var pivot=deck.spark;pivot.localScale=Vector3.one;
            if(!embers){
                var shader=Resources.Load<Shader>("ValleyRain");
                if(!shader || !shader.isSupported)return;
                pivot.gameObject.SetActive(false);
                embers=pivot.gameObject.AddComponent<ParticleSystem>();
                var main=embers.main;main.playOnAwake=false;main.maxParticles=36;
                main.simulationSpace=ParticleSystemSimulationSpace.World;
                var em=embers.emission;em.enabled=false;
                var shape=embers.shape;shape.enabled=false;
                var r=pivot.GetComponent<ParticleSystemRenderer>();
                r.renderMode=ParticleSystemRenderMode.Stretch;r.velocityScale=.038f;r.lengthScale=2.7f;
                contactMaterial=new Material(shader);r.sharedMaterial=contactMaterial;
            }
            pivot.gameObject.SetActive(true);embers.Clear();embers.Play();
            for(int i=0;i<16;i++){
                var flash=new ParticleSystem.EmitParams{position=pivot.position,
                    velocity=Random.onUnitSphere*Random.Range(1f,4f)*intensity,
                    startLifetime=Random.Range(.065f,.14f),startSize=.051f,
                    startColor=Color.Lerp(new Color(1,.33f,.11f),new Color(1,.94f,.68f),Random.value)};
                embers.Emit(flash,1);
            }
        }
        Material windMaterial;
        void WindTick(){
            if(Pressed(EdgeAction.Wind))CallWind();
            float strength=Mathf.Clamp01((windEnd-Time.time)*1.7f);
            if(strength<=0){Shader.SetGlobalVector("_TrailWind",Vector4.zero);return;}
            
            var dir=(expedition?CurrentMission().point-walkPos:guide-walkPos).normalized;
            Shader.SetGlobalVector("_TrailWind",new Vector4(dir.x,dir.z,0,strength));
            // Wind influences foliage only; no floating square sprites.

        }
    }
}
