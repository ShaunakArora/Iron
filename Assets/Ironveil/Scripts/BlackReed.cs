using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Overlook {
    public sealed partial class RoofDuel {
        const string ReedPatrolKey="ote.patrol.";
        static readonly Vector3[] PatrolHomes={Bank(-8,-24),Bank(23,14),Bank(72,15)};
        static readonly string[] PatrolNames={"Jin   ·   The lookout","Lan   ·   The enforcer","Shun   ·   The captain"};
        static readonly string[] PatrolPlaces={"Southern ridge","Bamboo pass","Kiln ridge"};
        static readonly string[] PatrolLore={
            "A charcoal receipt: the Black Reed were paid to seize the ferry register. Jin says he never knew whose families it would erase.",
            "Lan yields a folded order bearing the patron's mark. The hired company was promised ownership of the old school.",
            "Shun breaks his contract seal. He returns the stolen deed. The families can decide the school's future themselves."
        };
        sealed class FieldOpponent {
            public Boxer body;
            public Vector3 pos,face=Vector3.forward,velocity;
            public float wait,clock,tell,stagger,knockout;
            public int health,way,sequence,posture;
            public FieldRules.Strike strike;
            public bool attacking,hit;
            public Transform flag;
        }
        Transform patrolStage,reedMedal;
        FieldOpponent[] patrols;
        bool patrolQuest,wearReed,fieldSuspended,fieldTouchGuard,fieldTouching;
        float deflectUntil=-10,fieldVictoryAt=-10;
        int fieldVictoryLine;
        bool fieldCelebrating;
        int patrolBits,trackedPatrol=-1,fieldEnemy=-1,fieldHP=100,fieldCombo;
        float fieldComboTime,fieldClock,fieldGuardTap,fieldDodge,fieldStun,fieldCounter,fieldBuffer,fieldTextUntil;
        bool fieldAttack,fieldHit,fieldGuard,fieldDashPressed,fieldGuardPressed,fieldGuardHeld;
        int fieldFocus,fieldForm;
        static readonly string[] FormName={"Willow","Torrent","Crane","Stone"};
        int BreakForm(FieldOpponent opponent)=>(fieldEnemy+opponent.sequence/2+1)%4;
        void CycleForm(){
            if(!FieldActive || fieldAttack || fieldStun>0)return;
            fieldForm=(fieldForm+1)%4;
        }
        bool AddPressure(FieldOpponent target,int amount){
            target.posture+=amount;
            if(target.posture<100)return false;
            target.posture=0;target.tell=0;target.attacking=false;target.wait=.34f;
            target.stagger=1.03f;fieldCounter=1.35f;
            return true;
        }
        string fieldQueued="",fieldText="";
        Vector3 fieldDodgeDir;
        FieldRules.Strike fieldStrike;
        bool FieldActive=>fieldEnemy>=0;
        int PatrolCount=>((patrolBits&1)!=0?1:0)+((patrolBits&2)!=0?1:0)+((patrolBits&4)!=0?1:0);
        bool PatrolWon(int i)=>(patrolBits&(1<<i))!=0;

        void BuildPatrols(){
            patrolStage=SkyDeck.Pivot(village,"Black Reed patrols",Vector3.zero);
            patrols=new FieldOpponent[3];
            for(int i=0;i<patrols.Length;i++){
                var p=new FieldOpponent{pos=PatrolHomes[i],health=FieldRules.EnemyHealth(i)};
                p.body=new Boxer(deck,patrolStage,1,i+1,false,true,new[]{"Jin","Lan","Shun"}[i]){Landscape=valley};
                p.body.root.name=PatrolNames[i];p.body.root.gameObject.SetActive(false);
                p.flag=deck.Cast.standards[i];p.flag.SetParent(patrolStage,true);
                patrols[i]=p;
            }
            patrolStage.gameObject.SetActive(false);
        }
        void StorePatrol(){
            PlayerPrefs.SetInt(ReedPatrolKey+"accepted",patrolQuest?1:0);
            PlayerPrefs.SetInt(ReedPatrolKey+"won",patrolBits);
            PlayerPrefs.SetInt(ReedPatrolKey+"wear",wearReed?1:0);
            PlayerPrefs.Save();
        }
        void ResetOpponent(int i){
            var p=patrols[i];
            p.pos=PatrolHomes[i];p.face=Vector3.forward;p.velocity=Vector3.zero;
            p.health=FieldRules.EnemyHealth(i);p.wait=1.25f;p.tell=p.clock=p.stagger=p.knockout=0;
            p.attacking=p.hit=false;p.sequence=p.way=0;
        }
        void EnterPatrols(){
            patrolQuest=PlayerPrefs.GetInt(ReedPatrolKey+"accepted")==1;
            patrolBits=PlayerPrefs.GetInt(ReedPatrolKey+"won")&7;
            wearReed=PlayerPrefs.GetInt(ReedPatrolKey+"wear",1)==1;
            if(patrolBits==7)Unlock(12);
            trackedPatrol=-1;ResetField();fieldVictoryAt=-10;fieldCelebrating=false;
            patrolStage.gameObject.SetActive(patrolQuest);
            for(int i=0;i<patrols.Length;i++){
                ResetOpponent(i);
                patrols[i].body.root.gameObject.SetActive(false);
                patrols[i].flag.gameObject.SetActive(false);
            }
            ApplyReedMedal();
        }
        void ApplyReedMedal(){
            if((badges&(1<<12))==0 || explorer==null || !explorer.root)return;
            if(!guardianMedal)return;
            if(!reedMedal)reedMedal=Instantiate(guardianMedal,explorer.HipsBone,false).transform;
            reedMedal.gameObject.SetActive(wearReed);
        }
        void ResetField(){
            fieldEnemy=-1;fieldHP=100;fieldCombo=0;
            fieldClock=fieldDodge=fieldStun=fieldCounter=fieldComboTime=0;
            fieldAttack=fieldHit=false;fieldTextUntil=0;ClearFieldInput();
        }
        void ClearFieldInput(){
            fieldQueued="";fieldBuffer=fieldGuardTap=0;
            fieldGuard=fieldGuardPressed=fieldGuardHeld=fieldDashPressed=fieldTouchGuard=fieldTouching=false;
        }
        void LeavePatrols(){
            ResetField();trackedPatrol=-1;fieldVictoryAt=-10;fieldCelebrating=false;
            if(explorer!=null)explorer.StopVictory();
            if(lineSource)lineSource.Stop();
            if(patrolStage)patrolStage.gameObject.SetActive(false);
            if(reedMedal){Destroy(reedMedal.gameObject);reedMedal=null;}
        }
        void ReleasePatrols(){
            if(patrols!=null)foreach(var p in patrols)p?.body?.Release();
        }
        void QueueField(string input){fieldQueued=input;fieldBuffer=.47f;}
        void ReadFieldKeys(){
            fieldGuardHeld=fieldTouchGuard;
            if(Pressed(EdgeAction.Grab))CycleForm();
            if(Pressed(EdgeAction.Punch))QueueField("jab");
            if(Pressed(EdgeAction.Kick))QueueField("kick");
            if(Pressed(EdgeAction.Style))QueueField("special");
            if(Pressed(EdgeAction.Weapon))QueueField("weapon");
            fieldGuardHeld|=Held(EdgeAction.Guard);
            fieldGuardPressed|=Pressed(EdgeAction.Guard);
            fieldDashPressed|=Pressed(EdgeAction.Dodge);
        }
        bool TerrainClear(Vector3 p){
            if(!IsHub(p))return HighPassClear(p);
            if(p.x>27.65f && p.x<46.35f && FerryPaths.Crossing(p.z)>1.83f && Ground(p)<.3f)return false;
            return GroundClear(p,.32f,1.55f);
        }
        bool FieldLine(Vector3 a,Vector3 b){
            if(Mathf.Abs(Ground(a)-Ground(b))>1.35f)return false;
            int n=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)*5));
            for(int i=1;i<=n;i++)if(!TerrainClear(Vector3.Lerp(a,b,i/(float)n)))return false;
            return true;
        }
        Vector3 MoveOpponent(Vector3 from,Vector3 delta){
            Vector3 p=from+Vector3.right*delta.x;if(TerrainClear(p))from=p;
            p=from+Vector3.forward*delta.z;if(TerrainClear(p))from=p;
            return from;
        }
        bool FieldBodyBlocks(Vector3 candidate){
            if(!FieldActive)return false;
            Vector3 p=patrols[fieldEnemy].pos;
            return (candidate-p).sqrMagnitude<.69f*.69f &&
                (candidate-p).sqrMagnitude<(walkPos-p).sqrMagnitude;
        }
        void FieldCue(string text){fieldText=text;fieldTextUntil=Time.unscaledTime+1.25f;}
        void FieldBegin(int index){
            fieldVictoryAt=-10;fieldCelebrating=false;explorer.StopVictory();
            remedyUsed=false;fieldFocus=25;fieldEnemy=index;fieldHP=100;fieldCombo=0;fieldComboTime=0;fieldTextUntil=0;
            fieldStun=fieldDodge=fieldCounter=0;fieldAttack=false;fieldClock=0;ClearFieldInput();
            fieldForm=equipped%4;patrols[index].posture=0;patrols[index].wait=.42f;patrols[index].tell=0;
            weatherPanel=false;noticeUntil=0;nearSite=-1;FieldCue("Black Reed   ·   Ready");
            if(bell)Ring(.18f);
        }
        void FieldRetreat(){
            int index=fieldEnemy;if(index<0)return;
            ResetField();ResetOpponent(index);
            patrols[index].body.root.gameObject.SetActive(false);
            Notice("You left the patrol's territory. Restored health. Return whenever you are ready.",4);
        }
        bool fieldPower;
        void FieldStartAttack(bool jumping){
            fieldPower=fieldQueued=="weapon";
            if(fieldCombo>=3)fieldCombo=0;
            if(fieldQueued=="weapon"){
                if(fieldFocus<50 || jumping || worldY>.12f){
                    fieldBuffer=0;fieldQueued="";FieldCue(fieldFocus<50?"Need 50 focus":"Land first");return;
                }
                fieldFocus-=50;fieldStrike=FieldRules.Get(WeaponArt.Keys[equipped%4]);
            }else fieldStrike=fieldQueued=="special" && equippedTechnique>0 && Learned(equippedTechnique) && worldY<=.12f && !jumping?
                FieldRules.Get(TechniqueKeys[equippedTechnique]):fieldQueued=="special" && worldY<=.12f && !jumping?FieldRules.Get(WeaponArt.Keys[equipped%4]):FieldRules.Select(fieldQueued,fieldCombo,worldY>.12f || jumping,equipped,fieldCounter>0);
            fieldQueued="";fieldBuffer=0;fieldAttack=true;fieldHit=false;fieldClock=0;fieldGuard=false;
            if(fieldStrike.key=="riposte")fieldCounter=0;
        }
        Vector3 FieldSteer(Vector3 target,float dt,bool jumping){
            if(!patrolQuest || carrying || racing){
                if(FieldActive)FieldRetreat();
                ClearFieldInput();return target;
            }
            if(!FieldActive){
                for(int i=0;i<3;i++){
                    if(PatrolWon(i))continue;
                    if((walkPos-patrols[i].pos).sqrMagnitude<5.5f*5.5f && FieldLine(walkPos,patrols[i].pos)){
                        FieldBegin(i);break;
                    }
                }
            }
            if(!FieldActive){ClearFieldInput();return target;}
            var enemy=patrols[fieldEnemy];
            if((walkPos-PatrolHomes[fieldEnemy]).sqrMagnitude>11*11 || (walkPos-enemy.pos).sqrMagnitude>10*10){
                FieldRetreat();return target;
            }
            ReadFieldKeys();
            if(Pressed(EdgeAction.Remedy))UseRemedy();
            fieldComboTime=Mathf.Max(0,fieldComboTime-dt);if(fieldComboTime==0)fieldCombo=0;
            fieldCounter=Mathf.Max(0,fieldCounter-dt);fieldStun=Mathf.Max(0,fieldStun-dt);
            fieldDodge=Mathf.Max(0,fieldDodge-dt);
            fieldBuffer=Mathf.Max(0,fieldBuffer-dt);if(fieldBuffer==0)fieldQueued="";
            fieldGuardTap=Mathf.Max(0,fieldGuardTap-dt);
            if(fieldGuardPressed)fieldGuardTap=.48f;
            bool ready=!fieldAttack && fieldStun<=0 && fieldDodge<=0;
            var toward=(enemy.pos-walkPos).normalized;
            if(ready && fieldDashPressed && worldY<=0){
                fieldDodge=.22f;fieldDodgeDir=target.sqrMagnitude>.1f?target.normalized:-toward;
                fieldGuardTap=0;fieldGuard=false;
            }else if(ready && fieldBuffer>0){FieldStartAttack(jumping && worldY<=0);}
            fieldDashPressed=fieldGuardPressed=false;
            fieldGuard=fieldDodge<=0 && fieldStun<=0 && !fieldAttack && (fieldGuardHeld || fieldGuardTap>0) && worldY<=0;
            if(fieldDodge>0)return fieldDodgeDir*8.2f;
            if(fieldStun>0)return Vector3.zero;
            if(fieldAttack){
                float d=Vector3.Distance(walkPos,enemy.pos);
                return fieldClock<fieldStrike.contact/60f && d>.9f && d<fieldStrike.reach+1?
                    toward*2.25f:target*.18f;
            }
            return Vector3.ClampMagnitude(target,fieldGuard?1.6f:4.0f);
        }
        void FieldImpact(bool playerHit){
            if(thud && speaker){speaker.pitch=playerHit?1.08f:.91f;speaker.PlayOneShot(thud,.56f);}
        }
        void WinPatrol(int index){
            var p=patrols[index];p.health=0;p.knockout=.72f;p.attacking=false;p.tell=0;p.stagger=.7f;
            patrolBits=FieldRules.WinMask(patrolBits,index);StorePatrol();PayPatrol(index);
            if(p.flag)p.flag.gameObject.SetActive(false);
            ResetField();if(trackedPatrol==index)trackedPatrol=-1;guideAt=0;
            CompleteMission("Patrol defeated • "+PatrolNames[index]);
            if(patrolBits==7){Unlock(12);ApplyReedMedal();}
            Notice(PatrolLore[index]+(patrolBits==7?" Guardian crest earned. Wear your crest in Map > Patrols.":"  Patrol cleared   ·   "+PatrolCount+" of 3."),12);
            if(bell)Ring(.48f);
            fieldVictoryAt=Time.time;fieldVictoryLine=2*(equipped%4);fieldCelebrating=true;
            if(voiceOn && lineSource && lines[fieldVictoryLine])lineSource.PlayOneShot(lines[fieldVictoryLine],.78f);
        }
        void FieldCelebrate(Vector3 target){
            if(!fieldCelebrating)return;
            float elapsed=Time.time-fieldVictoryAt;
            if(FieldActive || target.sqrMagnitude>.04f || worldY>.01f || elapsed>2.7f){
                explorer.StopVictory();fieldCelebrating=false;return;
            }
            var env=envelopes[fieldVictoryLine];
            int frame=Mathf.FloorToInt(elapsed*30);
            float mouth=frame>=0 && frame<env.Length?env[frame]/255f:0;
            explorer.Celebrate(elapsed,mouth);
        }
        void LoseField(){
            int index=fieldEnemy;ResetField();ResetOpponent(index);
            patrols[index].body.root.gameObject.SetActive(false);
            PlacePlayer(Stops[0],0);
            Notice("Master Ren: A fall is a lesson. Your health is restored. All previously earned rewards are safe.",8);
        }
        void FieldTick(float dt){
            if(!patrolQuest)return;
            for(int i=0;i<patrols.Length;i++){
                var p=patrols[i];p.velocity=Vector3.zero;
                if(PatrolWon(i)){
                    if(p.knockout>0){
                        p.knockout-=dt;
                        FieldSurrender(p,dt);
                    }else if(p.body.root.gameObject.activeSelf && (p.pos-walkPos).sqrMagnitude>64){
                        p.body.root.gameObject.SetActive(false);
                    }
                    continue;
                }
                if(fieldEnemy!=i){
                    // A small square route with pauses on the ridge, no interference with story roads.
                    p.wait=Mathf.Max(0,p.wait-dt);
                    if(p.wait<=0){
                        Vector3 goal=PatrolHomes[i]+new Vector3(p.way==0||p.way==3?-1.25f:1.25f,0,p.way<2?-1.25f:1.25f);
                        Vector3 old=p.pos;p.pos=MoveOpponent(p.pos,Vector3.ClampMagnitude(goal-p.pos,dt*1.04f));
                        p.velocity=(p.pos-old)/Mathf.Max(.001f,dt);
                        if(p.velocity.sqrMagnitude>.01f)p.face=p.velocity.normalized;
                        if((goal-p.pos).sqrMagnitude<.01f){p.way=(p.way+1)%4;p.wait=1.25f;}
                    }
                    FieldPose(p,dt,false);continue;
                }
                var diff=walkPos-p.pos;float distance=diff.magnitude;
                if(distance>.01f)p.face=diff/distance;
                p.stagger=Mathf.Max(0,p.stagger-dt);
                if(fieldAttack){
                    fieldClock+=dt;
                    if(!fieldHit && fieldClock>=fieldStrike.contact/60f){
                        fieldHit=true;
                        bool reachable=distance<=fieldStrike.reach && FieldLine(walkPos,p.pos);
                        if(reachable){
                            if(!WeaponArt.IsWeapon(fieldStrike.key) || !fieldPower)fieldFocus=Mathf.Min(100,fieldFocus+14);
                            bool broken=AddPressure(p,(fieldForm==BreakForm(p)?2:1)*(10+fieldStrike.damage/2));
                            int dealt=fieldStrike.damage+(broken?8:0)+(WeaponArt.IsWeapon(fieldStrike.key)?Roster.RankBonus(equipped):0);
                            p.health-=dealt;fieldCombo=Mathf.Min(3,fieldCombo+1);fieldComboTime=1.18f;
                            FieldImpact(true);FieldCue(broken?"Posture broken   +8":(WeaponArt.IsWeapon(fieldStrike.key)?WeaponArt.Title(fieldStrike.key):fieldStrike.key.ToUpperInvariant())+"   ·   "+dealt);
                            if(p.health<=0){WinPatrol(i);return;}
                            // Heavy blows can interrupt a visible wind-up. Light strikes retain its warning.
                            if(fieldStrike.damage>=17 && p.tell>0){p.tell=0;p.wait=.64f;p.stagger=.22f;}
                        }else{fieldCombo=0;FieldCue("Out of reach");}
                    }
                    if(fieldClock>=fieldStrike.length/60f){fieldAttack=false;fieldClock=0;}
                }
                if(p.attacking){
                    p.clock+=dt;
                    if(!p.hit && p.clock>=p.strike.contact/60f){
                        p.hit=true;
                        bool reachable=distance<=p.strike.reach && worldY<.72f && FieldLine(p.pos,walkPos);
                        if(reachable){
                            bool deflect=fieldGuard && fieldGuardTap>.34f && fieldDodge<=0;
                            int damage=deflect?0:FieldRules.Damage(FieldRules.EnemyDamage(i,p.strike.key!="jab"),fieldGuard,fieldDodge>0);
                            fieldHP=Mathf.Max(0,fieldHP-damage);
                            if(damage>0)fieldFocus=Mathf.Min(100,fieldFocus+8);
                            if(fieldDodge>0){fieldCounter=1.4f;FieldCue("Perfect dodge");}
                            else if(deflect){
                                deflectUntil=Time.unscaledTime+.15f;fieldGuardTap=0;p.attacking=false;p.stagger=.55f;p.wait=.33f;
                                fieldCounter=1.4f;fieldFocus=Mathf.Min(100,fieldFocus+18);
                                bool shattered=AddPressure(p,fieldForm==BreakForm(p)?55:32);
                                FieldCue(shattered?"Posture broken":"Deflect");FieldImpact(true);
                                deck.spark.position=valley.At(walkPos)+Vector3.up*1.3f-p.face*.4f;
                                StrikeFlash(1);
                            }
                            else if(fieldGuard){fieldCounter=1.4f;FieldCue("Blocked");FieldImpact(false);}
                            else {fieldCombo=0;fieldAttack=false;fieldStun=.25f;FieldCue("Hit   ·   "+damage);FieldImpact(false);}
                            if(fieldHP==0){LoseField();return;}
                        }else if(fieldDodge>0){fieldCounter=1.4f;FieldCue("Perfect dodge");}
                    }
                    if(p.clock>=p.strike.length/60f){
                        p.attacking=false;p.wait=i==0?.63f:i==1?.48f:.36f;
                    }
                }else if(p.tell>0){
                    p.tell-=dt;
                    if(p.tell<=0){p.attacking=true;p.clock=0;p.hit=false;}
                }else if(p.stagger<=0){
                    p.wait=Mathf.Max(0,p.wait-dt);
                    if(distance>1.35f && FieldLine(p.pos,walkPos)){
                        Vector3 old=p.pos;
                        p.pos=MoveOpponent(p.pos,p.face*Mathf.Min(dt*(1.72f+.18f*i),distance-1.33f));
                        p.velocity=(p.pos-old)/Mathf.Max(dt,.001f);
                    }else if(distance<1.85f && p.wait<=0 && FieldLine(p.pos,walkPos)){
                        bool heavy=(++p.sequence%3)==0 || i==2 && p.sequence%2==0;
                        p.strike=FieldRules.Get(heavy?(i==2?"sidekick":"kick"):"jab");p.tell=FieldRules.TellTime(i);
                    }
                }
                FieldPose(p,dt,true);
            }
        }
        void FieldSurrender(FieldOpponent p,float dt){
            if(!p.body.root.gameObject.activeSelf)return;
            p.body.GroundLevel=Ground(p.pos);
            p.body.Surrender(Mathf.Clamp01(1-p.knockout/.72f));
        }
        static void StrikePose(Fighter f,FieldRules.Strike strike,float clock){
            int frame=Mathf.FloorToInt(clock*60);
            f.lastHit=strike.key;
            if(frame<strike.contact){f.action=strike.key;f.frames=strike.contact-frame;}
            else {f.action="recover";f.frames=Mathf.Max(0,strike.length-1-frame);f.trail=f.frames+1;}
        }
        void FieldPose(FieldOpponent p,float dt,bool fight){
            bool show=(p.pos-walkPos).sqrMagnitude<35*35;
            bool was=p.body.root.gameObject.activeSelf;
            if(!show){if(was)p.body.root.gameObject.SetActive(false);return;}
            if(!was)p.body.root.gameObject.SetActive(true);
            var f=new Fighter{x=p.pos.x,z=p.pos.z,fx=p.face.x,fz=p.face.z,mx=p.velocity.x,mz=p.velocity.z,action="idle"};
            if(fight){
                if(p.knockout>0 || p.stagger>0){f.action="stun";f.reaction="bodyHit";f.frames=Mathf.Clamp(Mathf.CeilToInt((p.knockout>0?p.knockout:p.stagger)*60),0,19);}
                else if(p.attacking)StrikePose(f,p.strike,p.clock);
                else if(p.tell>0)f.action="guard";
            }
            p.body.GroundLevel=Ground(p.pos);p.body.Set(f,!was);
            if(!was)p.body.root.position=valley.At(p.pos);
            p.body.UpdatePose(dt,145,false,Vector3.zero,!fight,fight);
        }
        Fighter FieldPlayerPose(Vector3 face){
            var f=new Fighter{x=walkPos.x,z=walkPos.z,y=worldY,vy=worldVy,fx=face.x,fz=face.z,mx=walkVelocity.x,mz=walkVelocity.z,action="idle"};
            if(!FieldActive)return f;
            var aim=(patrols[fieldEnemy].pos-walkPos).normalized;
            if(aim.sqrMagnitude>.01f){f.fx=aim.x;f.fz=aim.z;}
            if(fieldDodge>0){f.action="dash";f.evade="pull";f.frames=Mathf.Clamp(Mathf.CeilToInt(fieldDodge/.22f*10),0,10);}
            else if(fieldStun>0){f.action="stun";f.reaction="headHit";f.frames=Mathf.CeilToInt(fieldStun*60);}
            else if(fieldAttack)StrikePose(f,fieldStrike,fieldClock);
            else if(fieldGuard)f.action="guard";
            return f;
        }
        void TrackPatrol(int index){
            if(!patrolQuest){patrolQuest=true;StorePatrol();patrolStage.gameObject.SetActive(true);}
            FollowSchool();trackedPatrol=index;guideAt=0;journal=false;weatherPanel=false;SaveMissionSelection();
            Notice("Follow the trail to "+PatrolPlaces[index]+".",4);
        }
        string FieldObjective(){
            if(FieldActive)return PatrolNames[fieldEnemy];
            if(racing || carrying)return null;
            if(trackedPatrol>=0 && !PatrolWon(trackedPatrol))return "Black Reed   ·   "+PatrolPlaces[trackedPatrol];
            return null;
        }
    }
}
