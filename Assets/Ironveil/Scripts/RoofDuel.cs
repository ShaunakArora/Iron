using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Overlook {
    public sealed partial class RoofDuel : MonoBehaviour {
        public Camera cam;

        SkyDeck deck;
        Boxer[] avatars;
        AudioSource speaker;
        AudioClip thud,bell;
        EdgeWire wire;
        Snapshot state;
        Command cmd=new Command();
        public string serviceEndpoint=>OnlineAddress.Resolve();
        [Header("Presentation")]
        [Tooltip("Generated native fighter and resident prefabs, keyed by their asset names.")]
        public GameObject[] castPrefabs;
        public Texture2D titleArt;
        public Font headingFont,bodyFont;
        LocalArena localFight;
        string alias="Player 1",room="",url="",issue="",message="";
        int probeId,latency=-1,retries;
        float probeAt,nextProbe,retryAt;
        bool retrying;
        Hello session;
        void OpenSocket(){
            latency=-1;retrying=false;lastSeen=nextProbe=Time.unscaledTime;
            wire=new EdgeWire(url,JsonUtility.ToJson(session));
        }
        void RecoverSocket(){
            if(session==null || retries>=2){Close("Could not reconnect. Try again or play locally.");return;}
            if(state!=null && session.mode!="quick" && !string.IsNullOrEmpty(state.code)){
                session.mode="join";session.room=state.code;
            }
            wire?.Dispose();wire=null;state=null;pause=worldControls=false;
            StopPreview();CleanInputs();retrying=true;retryAt=Time.unscaledTime+(++retries);
        }
        void Probe(){
            if(wire==null || state==null || Time.unscaledTime<nextProbe)return;
            int id=probeId>=2147483646?1:probeId+1;
            if(wire.Send("{\"probe\":"+id+"}")){
                probeId=id;probeAt=Time.unscaledTime;nextProbe=probeAt+2;
            }
        }
        float surgeAt=-10;
        float nextSend,lastSeen,messageEnd,sparksEnd,shake;
        int stickId=-1;
        Vector2 stickOrigin,stick;
        bool touch,pause,wantStart;
        int difficultyIndex=0;
        static readonly string[] Levels={"easy","normal","hard","champion"};
        float shakeX,shakeY,impactScale,cutTime;
        bool StageLoading=>arenaWanted!="" && !loadedRoots.ContainsKey(arenaWanted) && !failedScenes.Contains(arenaWanted);
        bool Match=>state!=null && state.phase=="fight";
        bool Shared=>state!=null && state.kind=="shared";
        int Mine=>state!=null && state.players.Length>1 && state.me==state.players[1].id?1:0;
        void Start(){
            if(!cam)cam=Camera.main;
            if(!cam){Debug.LogError("Ironveil needs a Main Camera.");enabled=false;return;}
            Application.runInBackground=true;
            if(!titleArt)titleArt=Resources.Load<Texture2D>("FirstLight");
            if(!headingFont)headingFont=Resources.Load<Font>("EdgeDisplay");
            if(!bodyFont)bodyFont=Resources.Load<Font>("EdgeText");
            ApplyGraphics(PlayerPrefs.GetInt("ote.quality",Application.isMobilePlatform || Application.platform==RuntimePlatform.WebGLPlayer?0:2));
            if(!valleyChart)valleyChart=Resources.Load<Texture2D>("ValleyChart");
            var cast=authoredLandscape?authoredLandscape.GetComponentInChildren<VillageCast>(true):null;
            if(!cast || !cast.Valid() || !authoredArena || !authoredCity || !authoredHorse){
                Debug.LogError("Restore the Ironveil 1.9 World prefab and scene references.");enabled=false;return;
            }
            deck=new SkyDeck(transform,authoredCity,authoredArena,cast,weaponPrefabs);
            StartAtlas();
            deck.SetCast(castPrefabs);deck.Visible(true);
            if(authoredLandscape)authoredLandscape.gameObject.SetActive(false);
            LoadProfile();
            avatars=new[]{new Boxer(deck,transform,0,equipped),new Boxer(deck,transform,1,1)};
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=SkyDeck.Hex("E7AC93");
            cam.farClipPlane=140;
            cam.nearClipPlane=.09f;
            cam.fieldOfView=44;
            speaker=gameObject.AddComponent<AudioSource>();
            thud=Resources.Load<AudioClip>("EdgeImpact");
            bell=Resources.Load<AudioClip>("EdgeBell");
            touch=PlayerPrefs.GetInt("ote.touch",Application.isMobilePlatform?1:0)==1;
            url=serviceEndpoint;
            alias=PlayerPrefs.GetString("edge.name",alias);

            browse=equipped;ShowModel();
            CameraTick(true);
            if(startInValley){Switch(Page.Story);EnterWorld();}
        }
        void Connect(string mode){
            if(wire!=null || localFight!=null)return;
            issue="";room=room.Trim().ToUpperInvariant();
            if(mode=="join" && !System.Text.RegularExpressions.Regex.IsMatch(room,"^[ACDEFGHJKMNPQRTUVWXYZ2346789]{5}$")){
                issue="Check the five characters on your invitation.";return;
            }
            bool online=mode=="join" || mode=="room" || mode=="quick";
            if(online && (!Uri.TryCreate(url,UriKind.Absolute,out var dst) || (dst.Scheme!="ws" && dst.Scheme!="wss"))){
                issue="Online play is unavailable in this build.";return;
            }
            alias=string.IsNullOrWhiteSpace(alias)?"Player":alias.Trim();
            PlayerPrefs.SetString("edge.name",alias);PlayerPrefs.Save();
            lastSeen=Time.unscaledTime;
            ExitWorld();
            Hello hello=BuildHello(mode);
            StartArena();
            if(online){retries=0;session=hello;OpenSocket();return;}
            localFight=new LocalArena(hello);
            Receive(localFight.Picture());
        }
        void CleanInputs(){
            cmd=new Command();stick=Vector2.zero;stickId=-1;wantStart=false;
        }
        void Close(string msg=""){
            session=null;retrying=false;latency=-1;StopArena();EndCourt();wire?.Dispose();wire=null;localFight=null;
            issue=msg;state=null;pause=false;worldControls=false;
            speakerIndex=-1;caption="";lineSource.Stop();
            messageEnd=sparksEnd=0;
            CleanInputs();
            deck.Radius(6.4f);
            for(int i=0;i<2;i++){
                float s=i==0?-1:1;
                avatars[i].DrawWeapon(false);
                avatars[i].Set(new Fighter{action="idle",x=s*2.6f,fx=-s},true);
            }
        }
        bool shuttingDown;
        void OnDestroy(){
            if(shuttingDown)return;
            shuttingDown=true;DisposeAtlas();
            wire?.Dispose();wire=null;
            // Unity can destroy the camera, light and child transforms in any order.
            // Do not use normal scene-transition code during destruction.
            StopValleyWeather();
            if(inWorld || inTrial)Dusk();
            inWorld=inTrial=false;
            ReleaseStage();
            if(avatars!=null)foreach(var avatar in avatars)avatar?.Release();
            ReleaseWorld();
            if(fade)Destroy(fade);
        }
        void OnApplicationFocus(bool focus){
            fieldSuspended=!focus;
            if(!focus){ClearFieldInput();worldTouch=Vector2.zero;worldJump=false;if(Match){pause=true;CleanInputs();}}
        }
        void Ring(float volume){speaker.pitch=1;speaker.PlayOneShot(bell,volume);}
        void Receive(Snapshot f){
            if(!string.IsNullOrEmpty(f.error)){
                if(wire!=null && f.error.StartsWith("Connection lost")){RecoverSocket();return;}
                Close(f.error.StartsWith("Version mismatch")?"The game and service versions differ. Use the protocol 7 server supplied with the game.":f.error);
                return;
            }
            if(f.rules!=7 || !f.vitality){Close("The game and service versions differ. Use the protocol 7 server supplied with the game.");return;}
            pictureAt=Time.unscaledTime;
            if(f.players==null || f.players.Length<1 || f.players.Length>2 || f.phase==null){
                Close("Could not read this session. Please try again.");return;
            }
            if(wire!=null){
                if(f.echo>0 && f.echo==probeId && probeAt>=0){
                    latency=Mathf.RoundToInt(1000*(Time.unscaledTime-probeAt));probeAt=-1;
                }
                if(state==null){retries=0;probeAt=-1;}
            }
            bool changed=state?.phase!=f.phase;
            bool fresh=state==null || f.serial!=state.serial;
            state=f;
            if(f.phase!="lobby" && f.players.Length!=2){Close("Waiting for a second fighter.");return;}
            if(changed || f.phase=="lobby"){
                for(int i=0;i<f.players.Length;i++)Dress(i,f.players[i].look);
            }
            foreach(var avatar in avatars)avatar.DrawWeapon(false);
            if(fresh && !f.coach && f.cue=="slip" && f.actor==f.me && mode!="party" && mode!="shared")Unlock(5);
            if(changed)OnPhase(f);
            if(changed){
                CleanInputs();pause=false;worldControls=false;messageEnd=0;
                if(f.phase=="countdown"){surgeAt=-10;shake=0;contactTime=-10;}
                if(f.phase=="intermission")cutTime=Time.time;
                if(f.phase=="lobby" || f.phase=="results"){
                    for(int i=0;i<2;i++){
                        float sign=i==0?-1:1;
                        avatars[i].Set(new Fighter{action="idle",x=sign*2.6f,fx=-sign},true);
                    }
                }
            }
            if(f.phase=="lobby" || f.phase=="results")return;
            if(f.players.Length!=2){Close("Waiting for a second fighter. Rejoin the room.");return;}
            deck.Radius(f.radius);
            if(inTrial)court.localScale=new Vector3(f.radius/6.4f,1,f.radius/6.4f);
            for(int i=0;i<2;i++){
                var body=f.players[i];
                if(i==speakerIndex){
                    // Hold a stable pose even if the winning blow came in the air.
                    if(changed)avatars[i].Set(new Fighter{x=body.x,z=body.z,fx=body.fx,fz=body.fz,action="idle"},false);
                }else avatars[i].Set(body,changed && f.phase=="countdown");
            }
            if(!fresh)return;
            string who=f.actor==0?"":(f.players[0].id==f.actor?f.players[0].name:f.players[1].name);
            messageEnd=Time.time+.59f;
            switch(f.cue){
                case "ko":case "time":message="";if(bell)Ring(.42f);return;
                case "tidecut":case "emberrush":case "rookfall":case "valearc":message=WeaponArt.Title(f.cue);break;
                case "fight":message="FIGHT";if(bell)Ring(.4f);return;
                case "ledge":message="";return;
                case "save":message=who+"   ·   SAVED";return;
                case "out": case "center":if(bell)Ring(.3f);message="";return;
                case "grab":message="";return;
                case "vault":message=who+"   ·   VAULT";Ring(.2f);return;
                case "surge":message="FULL FOCUS   ·   +12";surgeAt=Time.time;break;
                case "block":message="BLOCK";Ring(.09f);return;
                case "slip":message="PERFECT DODGE";if(!steadyView)contactTime=Time.time;return;
                case "riposte":message="RETURN CROSS";break;
                case "reverse":message="REVERSAL";break;
                case "clash":message="CLASH";break;
                case "throw":message="THROW";break;
                case "finish":message="3 HITS   ·   POWER KICK";break;
                case "hook":message="3 HITS   ·   HOOK";break;
                case "sweep":message="2 HITS   ·   SWEEP";break;
                case "airkick":message="FLYING KICK";break;
                case "backkick":message="SPINNING BACK KICK";break;
                case "uppercut":message="UPPERCUT";break;
                case "knee":message="KNEE STRIKE";break;
                case "sidekick":message="SIDE KICK";break;
                case "airjab":message="AIR PUNCH";break;
                case "cross":message="2 HITS";break;
                case "kick":message="KICK";break;
                case "jab":message="";break;
                default:message="";return;
            }
            if(thud){speaker.pitch=f.cue=="jab"?1.18f:f.cue=="kick" ? .92f:1;speaker.PlayOneShot(thud,.7f);}
            if(!steadyView && f.cue!="jab" && f.cue!="cross")contactTime=Time.time;
            shake=steadyView?0:f.cue=="jab" || f.cue=="cross" ? .028f:.068f;
            impactScale=f.cue=="jab" || f.cue=="cross" ? .58f:f.cue=="finish" ? 1.22f:.86f;
            float height=f.cue=="sweep" ? .52f:f.cue=="kick" || f.cue=="throw" ? 1.07f:1.43f;
            var victim=f.players[f.players[0].id==f.actor?1:0];
            var striker=f.players[f.players[0].id==f.actor?0:1];
            deck.spark.position=Vector3.Lerp(victim.Pos,striker.Pos,f.cue=="clash" ? .5f:.19f)+Vector3.up*height;
            sparksEnd=Time.time+.145f;StrikeFlash(impactScale);
        }
        void Update(){
            if(shuttingDown || !cam || avatars==null)return;
            StreamAtlas();CaptureBinding();
            if(arenaWanted!="" && failedScenes.Contains(arenaWanted)){Close("Blade Terrace could not load. Check that it is enabled in the build scene list.");return;}
            if(retrying && Time.unscaledTime>=retryAt)OpenSocket();
            if(page==Page.Story && state==null && wire==null && !reading){if(!inWorld)EnterWorld();WorldTick();if(!expedition && !publicRoom)MissionTick();return;}
            for(int i=0;i<8 && wire!=null;i++){
                string raw=wire.Poll();
                if(string.IsNullOrEmpty(raw))break;
                lastSeen=Time.unscaledTime;
                Snapshot next;
                try{next=JsonUtility.FromJson<Snapshot>(raw);}catch(Exception){Close("Check the server version.");break;}
                if(next==null){Close("Invalid server response.");break;}
                Receive(next);
            }
            if(wire!=null && Time.unscaledTime-lastSeen>10)RecoverSocket();
            if(Match)Controls();
            if(localFight!=null && !pause && !StageLoading){
                Snapshot nextFrame=localFight.Advance(Time.unscaledDeltaTime,cmd,wantStart);
                cmd.jump=cmd.second.jump=false;cmd.move=cmd.second.move="";cmd.start=wantStart=false;
                if(nextFrame!=null)Receive(nextFrame);
            }
            bool pressed=cmd.jump || cmd.second.jump || cmd.move!="" || cmd.second.move!="";
            if(wire!=null && (wantStart || (Match && (pressed || Time.unscaledTime>=nextSend)))){
                cmd.start=wantStart;
                if(wire.Send(JsonUtility.ToJson(cmd))){
                    nextSend=Time.unscaledTime+.016f;
                    cmd.jump=cmd.second.jump=false;cmd.move=cmd.second.move="";cmd.start=wantStart=false;
                }
            }
            Probe();
            float dt=Mathf.Min(Time.deltaTime,.08f);
            bool viewer=state==null && page==Page.Locker;
            if(viewer)UpdateAtelier(dt);
            avatars[0].ViewerFrame=viewer && playing?(float?)takeClock:null;
            for(int i=0;i<2;i++){
                Hand hand=i==1 && Shared?cmd.second:cmd;
                bool local=Match && (Shared || Mine==i);
                Vector3 intent=local?Vector3.ClampMagnitude(new Vector3(hand.x,0,hand.z),1):Vector3.zero;
                bool posing=i==0 && !playing && state==null && (page==Page.Home || viewer);
                avatars[i].UpdatePose(dt,state?.radius??6.4f,local,intent,posing);
                if(state!=null && state.phase=="intermission" && state.players[i].action=="down")
                    avatars[i].Surrender((Time.time-cutTime)*1.75f);
            }
            Celebrate();
            deck.spark.gameObject.SetActive(sparksEnd>Time.time);
            float remain=Mathf.Clamp01((sparksEnd-Time.time)/.145f);
            deck.spark.localScale=Vector3.one*impactScale*(.25f+.85f*Mathf.Sin(remain*2.6f))*Mathf.Clamp01(remain*4);
            
            deck.spark.rotation=cam.transform.rotation*Quaternion.Euler(0,0,32*remain);
            CameraTick(false);
        }
        void CameraTick(bool snap){
            bool home=state==null || state.phase=="lobby" || state.phase=="results";
            Vector3 a=avatars[0].root.position,b=avatars[1].root.position;
            Vector3 focus=(a+b)*.5f;
            focus.y=0;
            focus=Vector3.ClampMagnitude(focus,5);
            float separation=Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));
            float zoom=Mathf.Max(1,1.53f/cam.aspect);
            float back=Mathf.Clamp(4.45f+1.06f*separation,5.9f,18.5f)*zoom;
            Vector3 goal=home?new Vector3(5.2f,3.9f,-10):focus+new Vector3(0,back*.70f,-back);
            Vector3 target=home?new Vector3(-.2f,1.8f,0):focus+Vector3.up*.76f;
            bool knockout=state!=null && state.phase=="intermission" && state.cue=="ko";
            float rate=7;
            if(!home)FightFraming(a,b,ref goal,ref target,ref rate);
            if(!steadyView && Match && localFight!=null && Time.time-surgeAt<.43f){
                float pulse=1-Mathf.SmoothStep(0,1,(Time.time-surgeAt)/.43f);
                Vector3 cutFocus=(a+b)*.5f+Vector3.up*1.07f;
                Vector3 cutEye=cutFocus+new Vector3(.7f,.36f,-(4.3f+.62f*separation)*zoom);
                goal=Vector3.Lerp(goal,cutEye,pulse);target=Vector3.Lerp(target,cutFocus,pulse);rate=32;
            }
            if(!steadyView && knockout && state.winner!=0){
                int victor=state.players[0].id==state.winner?0:1;
                Vector3 victorAt=avatars[victor].root.position,other=avatars[1-victor].root.position;
                var forward=(other-victorAt).normalized;
                if(forward.sqrMagnitude<.01f)forward=Vector3.forward;
                var side=Vector3.Cross(Vector3.up,forward);
                if(side.z>0)side=-side;
                float cut=Mathf.SmoothStep(0,1,(Time.time-cutTime)/.7f);
                target=Vector3.Lerp(other+Vector3.up*.92f,victorAt+Vector3.up*1.24f,cut);
                goal=target+(side*Mathf.Lerp(3.6f,2.73f,cut)+forward*.99f)*zoom+Vector3.up*.61f;
                rate=15;
            }
            if(!steadyView && state!=null && speakerIndex>=0 && Time.time-cutTime>.64f){
                var winner=avatars[speakerIndex].root;
                target=winner.position+Vector3.up*1.43f;
                float u=Mathf.SmoothStep(0,1,(Time.time-cutTime-.64f)/2.94f);
                goal=target+(winner.forward*Mathf.Lerp(2.15f,1.72f,u)+winner.right*Mathf.Lerp(.46f,-.13f,u))*zoom+Vector3.up*.26f;
                if(Time.time-cutTime<.71f)snap=true;
                rate=16;
            }
            if(state==null && (page==Page.Locker || page==Page.Home)){
                float offset=1.17f*cam.aspect/1.77f;
                target=new Vector3(-offset,1,0);goal=target+new Vector3(0,.23f,-3.03f);
                if(page==Page.Locker)PoseReelCamera(ref goal,ref target);
                rate=14;
            }
            if(mode=="bot" && Match && state.phase!="intermission"){
                target=(a+b)*.5f;target.y=1.12f+Mathf.Max(a.y,b.y)*.45f;
                goal=target+new Vector3(0,.46f,-Mathf.Clamp(2.85f+separation*.73f,4.35f,13f)*zoom);
                rate=11;
            }
            if(state!=null && state.phase=="countdown" && state.pause>138)snap=true;
            float t=snap?1:1-Mathf.Exp(-rate*Time.deltaTime);
            shake=Mathf.MoveTowards(shake,0,Time.deltaTime*.83f);
            Vector3 stable=cam.transform.position-new Vector3(shakeX,shakeY,0);
            shakeX=shake*Mathf.Sin(Time.time*146);shakeY=shake*Mathf.Sin(Time.time*108);
            cam.transform.position=Vector3.Lerp(stable,goal,t)+new Vector3(shakeX,shakeY,0);
            cam.transform.rotation=Quaternion.Slerp(cam.transform.rotation,Quaternion.LookRotation(target-cam.transform.position),t);
        }
        void TouchPoint(int id,Vector2 pos,bool down,bool up){
            if(down){
                if(pos.x<W*.43f && stickId<0){stickId=id;stickOrigin=pos;}
                else for(int i=0;i<Moves.Length;i++)if(TouchRect(i).Contains(pos)){
                    if(i==5)cmd.jump=true;else cmd.move=Moves[i];
                    break;
                }
            }
            if(id==stickId){
                stick=Vector2.ClampMagnitude((pos-stickOrigin)/66,1);
                if(up){stickId=-1;stick=Vector2.zero;}
            }
        }
        void Controls(){
            if(BackPressed()){if(pause && worldControls)worldControls=false;else pause=!pause;CleanInputs();}
            if(pause)return;
            if(touch && !Shared){
#if ENABLE_INPUT_SYSTEM
                if(Touchscreen.current!=null)foreach(var slot in Touchscreen.current.touches){
                    if(!slot.press.isPressed && !slot.press.wasReleasedThisFrame)continue;
                    Vector2 p=slot.position.ReadValue();
                    TouchPoint(slot.touchId.ReadValue(),ToHUD(p),slot.press.wasPressedThisFrame,slot.press.wasReleasedThisFrame);
                }
#else
                foreach(Touch t in Input.touches)
                    TouchPoint(t.fingerId,ToHUD(t.position),t.phase==TouchPhase.Began,t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled);
#endif
                cmd.x=stick.x;cmd.z=-stick.y;
#if ENABLE_INPUT_SYSTEM
                ReadPad(cmd,false);
#endif
                return;
            }
            ReadArenaHand(cmd,false);
            if(mouseCombat){
#if ENABLE_INPUT_SYSTEM
                var m=Mouse.current;
                if(m!=null){
                    if(m.leftButton.wasPressedThisFrame && !OverMenu(m.position.ReadValue()))cmd.move="jab";
                    if(m.rightButton.wasPressedThisFrame && !OverMenu(m.position.ReadValue()))cmd.move="kick";
                }
#else
                if(Input.GetMouseButtonDown(0) && !OverMenu(Input.mousePosition))cmd.move="jab";
                if(Input.GetMouseButtonDown(1) && !OverMenu(Input.mousePosition))cmd.move="kick";
#endif
            }
            if(Shared)ReadArenaHand(cmd.second,true);
        }
        void ReadArenaHand(Hand hand,bool second){
            int offset=second?(int)EdgeAction.P2Forward:0;
            bool Tap(EdgeAction a)=>Pressed((EdgeAction)(offset+(int)a));
            bool Hold(EdgeAction a)=>Held((EdgeAction)(offset+(int)a));
            hand.x=(Hold(EdgeAction.Right)?1:0)-(Hold(EdgeAction.Left)?1:0);
            hand.z=(Hold(EdgeAction.Forward)?1:0)-(Hold(EdgeAction.Back)?1:0);
            if(Tap(EdgeAction.Punch))hand.move="jab";
            if(Tap(EdgeAction.Kick))hand.move="kick";
            if(Tap(EdgeAction.Grab))hand.move="grab";
            if(Tap(EdgeAction.Guard))hand.move="guard";
            if(Tap(EdgeAction.Dodge))hand.move="dash";
            if(Tap(EdgeAction.Jump))hand.jump=true;
            if(Tap(EdgeAction.Style))hand.move="special";
            if(Pressed(second?EdgeAction.P2Weapon:EdgeAction.Weapon))hand.move="weapon";
#if ENABLE_INPUT_SYSTEM
            ReadPad(hand,second);
#endif
        }
#if ENABLE_INPUT_SYSTEM
        void ReadPad(Hand hand,bool second){
            int slot=second?1:0;
            if(Gamepad.all.Count>slot){
                var pad=Gamepad.all[slot];
                Vector2 axis=pad.leftStick.ReadValue();
                if(axis.sqrMagnitude<.01f)axis=pad.dpad.ReadValue();
                if(axis.sqrMagnitude>.01f){hand.x=axis.x;hand.z=axis.y;}
                if(pad.buttonWest.wasPressedThisFrame)hand.move="jab";
                if(pad.buttonNorth.wasPressedThisFrame)hand.move="kick";
                if(pad.buttonSouth.wasPressedThisFrame)hand.jump=true;
                if(pad.buttonEast.wasPressedThisFrame)hand.move="grab";
                if(pad.leftShoulder.wasPressedThisFrame)hand.move="guard";
                if(pad.rightShoulder.wasPressedThisFrame)hand.move="dash";
                if(pad.leftTrigger.wasPressedThisFrame)hand.move="special";
                if(pad.rightTrigger.wasPressedThisFrame)hand.move="weapon";
            }
        }
#endif
        bool OverMenu(Vector2 p)=>MenuRect.Contains(ToHUD(p));
    }
}
