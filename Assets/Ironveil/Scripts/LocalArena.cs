using UnityEngine;
using System;
namespace Overlook {
    // Fixed-step offline simulation. Each display snapshot owns its Fighter objects.
    // Online moves and hit results are always controlled by the server.
    public sealed class LocalArena {
        sealed class Actor {
            public Fighter f;
            public string input="";
            public bool charged;
            public int activeLeft,timeout,jumpCD,airLock,jumpBuffer;
            public Vector2 push,travel,origin;
            public Vector2 Point {get=>new Vector2(f.x,f.z);set{f.x=value.x;f.z=value.y;}}
            public Vector2 Forward=>new Vector2(f.fx,f.fz);
            public Actor(int id,string name,int look,bool bot){
                f=new Fighter{id=id,name=string.IsNullOrWhiteSpace(name)?"Player":name,look=look,bot=bot};
                Spawn();
            }
            public void Spawn(){
                f=new Fighter{id=f.id,name=f.name,look=f.look,wins=f.wins,sets=f.sets,bot=f.bot,hp=120,focus=25,
                    x=f.id==1?-2.6f:2.6f,fx=f.id==1?1:-1,action="idle",lastHit="",telegraph="",evade="",reaction=""};
                charged=false;travel=push=Vector2.zero;input="";timeout=jumpCD=jumpBuffer=airLock=0;
            }
            public void Queue(Hand hand){
                if(hand.jump)jumpBuffer=9;
                if(!string.IsNullOrEmpty(hand.move)){input=hand.move;timeout=15;}
            }
            public void Set(string action,int frames){
                f.action=action;f.frames=frames;
                if(action!="idle" && action!="dash")f.opening=0;
            }
        }
        readonly Actor a,b;
        readonly Hello options;
        readonly System.Random random=new System.Random();
        readonly int target,level;
        int freeze,pause,remaining,round,tick,serial,actor,winner,cooldown;
        string phase,cue="";
        float accumulator;
        readonly Hand ai=new Hand();
        public LocalArena(Hello h){
            options=h;target=h.mode=="party" || h.mode=="bot"?1:h.mode=="story"?2:3;
            bool bot=h.mode=="story" || h.mode=="bot";
            a=new Actor(1,h.name,h.look,false);
            b=new Actor(-1,bot?"Sparring guardian":h.guest,h.other,bot);
            level=h.coach?0:h.difficulty=="champion"?3:h.difficulty=="hard"?2:h.difficulty=="normal"?1:0;
            Start();
        }
        VaultLantern[] lanterns=Array.Empty<VaultLantern>();
        public void BindLanterns(VaultLantern[] points){lanterns=points??Array.Empty<VaultLantern>();}
        VaultLantern NearLantern(Vector2 point){
            foreach(var lamp in lanterns)if(lamp && lamp.Near(point))return lamp;
            return null;
        }
        public bool OfferVault(Fighter f)=>f.y<=0 && f.action=="idle" && NearLantern(new Vector2(f.x,f.z))!=null;
        void Start(){foreach(var lamp in lanterns)if(lamp)lamp.Restore();round=0;a.f.wins=b.f.wins=a.f.returns=b.f.returns=a.f.slips=b.f.slips=0;NewRound();}
        void NewRound(){
            int ar=a.f.returns,br=b.f.returns,aslip=a.f.slips,bslip=b.f.slips;
            round++;phase="countdown";remaining=45*60;pause=144;winner=0;cue="";
            a.Spawn();b.Spawn();a.f.returns=ar;b.f.returns=br;a.f.slips=aslip;b.f.slips=bslip;
            freeze=cooldown=0;ai.x=ai.z=0;ai.move="";
        }
        void Cue(Actor who,string action){serial++;actor=who==null?0:who.f.id;cue=action;}
        public Snapshot Picture(){
            return new Snapshot{vitality=true,rules=7,coach=options.coach,kind=b.f.bot?"bot":"shared",me=1,owner=1,
                round=round,target=target,tick=tick,phase=phase,pause=pause,left=remaining/60f,serial=serial,cue=cue,
                actor=actor,winner=winner,radius=6.4f,difficulty=options.coach?"easy":options.difficulty,
                players=new[]{a.f.Copy(),b.f.Copy()},ready=Array.Empty<int>()};
        }
        public Snapshot Advance(float dt,Command input,bool again){
            if(again && phase=="results"){Start();accumulator=0;return Picture();}
            if(phase=="results")return null;
            if(phase=="fight"){a.Queue(input);if(!b.f.bot)b.Queue(input.second);}
            accumulator+=Mathf.Min(dt,.10f)*60;
            if(accumulator<1)return null;
            while(accumulator>=1){accumulator-=1;Step(input);}
            return Picture();
        }
        static bool Attack(string id)=>id=="grab" || id=="jab" || FieldRules.Get(id).key==id;
        void Bot(){
            var p=b.f;var diff=a.Point-b.Point;float dist=diff.magnitude;
            var dir=diff.normalized;int style=p.look%4;
            float range=options.coach?1.72f:style==0?1.71f:style==1?1.26f:style==2?1.21f:1.87f;
            float speed=dist>range? .56f+.13f*level:style==3 && !options.coach && dist<1.19f && cooldown>15?-.32f:0;
            ai.x=dir.x*speed;ai.z=dir.y*speed;ai.move="";
            if(options.mode!="bot" && style==0 && !options.coach && dist<3 && cooldown>12){
                ai.x+=dir.y*.31f;ai.z-=dir.x*.31f;
            }
            if(cooldown>0)cooldown--;
            if(p.action=="stun"){p.telegraph="";p.wait=0;return;}
            if(p.wait>0){
                ai.x=ai.z=0;
                if(--p.wait==0){ai.move=p.telegraph;p.telegraph="";cooldown=options.coach?65:Math.Max(5,random.Next(18,30)-level*6);}
            }else if(p.action=="idle"){
                if(!options.coach && level>0 && Attack(a.f.action) && a.f.frames==4 && p.guard<=0 && random.Next(8)<level)ai.move="guard";
                else if(cooldown==0 && dist<=range+.11f){
                    string[] list={"jab","kick","special",p.focus>=50?"weapon":"jab",dist<1.55f?"grab":"kick"};
                    string favourite=style==0?"special":style==1?"jab":style==2?"grab":"kick";
                    p.telegraph=options.coach?"kick":random.Next(3)==0?favourite:list[random.Next(list.Length)];
                    if(level==3 && a.f.action=="recover" && dist<1.96f)p.telegraph="jab";
                    if(level>=2 && a.f.action=="guard" && dist<1.58f)p.telegraph="grab";
                    p.wait=options.coach?33:Math.Max(3,random.Next(9,15)-level*3);
                }
            }else if(p.action=="recover" && p.combo>0 && level>0 && p.frames==9)ai.move=p.combo==1?"jab":"kick";
            b.Queue(ai);
        }
        static void Face(Actor p,Actor q){
            var dir=(q.Point-p.Point).normalized;
            if(dir.sqrMagnitude>.01f){p.f.fx=dir.x;p.f.fz=dir.y;}
        }
        void Prepare(Actor p,Actor q,Hand input){
            var f=p.f;string key=p.input;
            if(--p.timeout<=0)key=p.input="";
            if(f.guard>0)f.guard--;if(f.dash>0)f.dash--;if(f.opening>0)f.opening--;
            if(f.window>0 && --f.window==0)f.combo=0;
            if(f.trail>0)f.trail--;
            if(p.jumpCD>0)p.jumpCD--;if(p.jumpBuffer>0)p.jumpBuffer--;
            if(f.action=="caught"){
                if(key=="guard" && f.guard==0){f.guard=65;p.input="";Hit(p,q,"reverse");p.Set("reverse",15);}
                return;
            }
            if(f.action=="hold" || f.action=="down")return;
            if(Attack(f.action)){if(f.frames>5)Face(p,q);return;}
            if(f.action!="idle"){
                f.frames--;
                bool chain=f.action=="recover" && f.combo>0 && f.frames<=6 && (key=="jab" || key=="kick");
                bool slip=f.action=="dash" && f.opening>0 && key=="jab" && f.frames<=6;
                bool evade=f.action=="recover" && f.frames<=8 && (key=="dash" || p.jumpBuffer>0);
                if(f.frames>0 && !chain && !slip && !evade)return;
                p.Set("idle",0);
            }
            Face(p,q);
            if(p.jumpBuffer>0 && f.y<=0 && p.jumpCD==0){
                f.vy=8.7f;p.jumpCD=17;p.jumpBuffer=0;p.airLock=0;f.combo=0;
                var lamp=NearLantern(p.Point);
                if(lamp){
                    p.push=-p.Point.normalized*lamp.impulse;
                    f.vy=9.65f;lamp.Use();Cue(p,"vault");
                }
            }
            if(key=="")return;
            bool air=f.y>0 || f.vy>0;
            if(air && (p.airLock==1 || key=="guard" || key=="dash" || key=="grab" || key=="weapon"))return;
            if((key=="guard" && f.guard>0) || (key=="dash" && f.dash>0))return;
            p.input="";
            if(key=="guard"){f.guard=65;f.combo=0;p.Set("guard",16);return;}
            if(key=="dash"){
                var dir=new Vector2(input.x,input.z).normalized;
                if(options.mode=="bot"){dir=new Vector2(Mathf.Abs(input.x)>.05f?Mathf.Sign(input.x):-f.fx,0);}else if(dir.sqrMagnitude<.01f)dir=new Vector2(-f.fz,f.fx);
                p.origin=p.Point;p.push=dir*12;f.dash=44;f.combo=0;f.opening=0;
                float dot=Vector2.Dot(p.Forward,dir);
                f.evade=Mathf.Abs(dot)>.71f?(dot>0?"drive":"pull"):(dir.x*f.fz-dir.y*f.fx>0?"slipR":"slipL");
                p.Set("dash",10);return;
            }
            if(key=="grab"){f.combo=0;p.Set("grab",13);return;}
            if(key=="weapon" && f.focus<50)return;
            var move=key=="weapon" || ((key=="special" || options.mode=="bot" && key=="jab" && f.opening==0) && !air)?FieldRules.Get(WeaponArt.Keys[f.look%4]):FieldRules.Select(key,f.combo,air,f.look,f.opening>0);
            p.charged=key=="weapon" && f.focus==100;
            if(key=="weapon"){f.focus-=p.charged?100:50;p.push=Vector2.zero;}
            else if(f.combo>0)p.push=p.Forward*Mathf.Clamp(((p.Point-q.Point).magnitude-1.26f)*5,0,2.35f);
            if(air)p.airLock=1;
            p.activeLeft=move.active;f.combo=0;p.Set(move.key,move.contact);
        }
        Vector2 Limit(Vector2 p)=>options.mode=="bot"?new Vector2(Mathf.Clamp(p.x,-6.05f,6.05f),0):new Vector2(Mathf.Clamp(p.x,-6.05f,6.05f),Mathf.Clamp(p.y,-4.5f,4.5f));
        void Travel(Actor p,Hand hand){
            var f=p.f;
            if(f.action=="caught" || f.action=="hold")return;
            if(f.vy!=0 || f.y>0){f.vy-=25/60f;f.y=Mathf.Max(0,f.y+f.vy/60f);if(f.y==0)f.vy=0;}
            float speed=f.action=="idle"?6.6f:f.action=="stun"? .7f:f.action=="dash"?2.5f:4.35f;
            p.travel=Vector2.MoveTowards(p.travel,Vector2.ClampMagnitude(new Vector2(hand.x,options.mode=="bot"?0:hand.z),1)*speed,1.38f);
            f.mx=p.travel.x;f.mz=p.travel.y;
            if(f.action=="dash" && f.frames==1)p.push*=.28f;
            p.Point=Limit(p.Point+(p.travel+p.push)/60+p.Forward*ArenaRules.Step(f.action,f.frames));
            p.push*=.935f;
        }
        void Hit(Actor p,Actor q,string key){
            bool powered=p.charged && WeaponArt.IsWeapon(key);
            int damage=ArenaRules.Damage(key)+(powered?12:0)+(WeaponArt.IsWeapon(key)?Roster.RankBonus(p.f.look):0);
            q.f.hp=Mathf.Max(0,q.f.hp-damage);
            if(!WeaponArt.IsWeapon(key) || !powered)p.f.focus=Mathf.Min(100,p.f.focus+14);
            q.f.focus=Mathf.Min(100,q.f.focus+8);
            q.f.combo=0;q.input="";q.f.telegraph="";q.f.wait=0;q.jumpBuffer=0;
            q.f.lightHit=key=="jab" || key=="cross";q.f.reaction=key=="sweep"?"lowHit":q.f.lightHit?"headHit":"bodyHit";
            q.Set("stun",key=="throw" || key=="reverse"?19:FieldRules.Get(key).hitstun);
            freeze=q.f.lightHit?2:WeaponArt.IsWeapon(key)?5:3;
            q.push=(q.Point-p.Point).normalized*(q.f.lightHit?1:4.5f);q.travel=Vector2.zero;
            if(key=="jab" || key=="cross"){p.f.combo=key=="jab"?1:2;p.f.window=31;}
            if(key=="riposte")p.f.returns++;
            if(powered)freeze=12;
            Cue(p,powered?"surge":key);
        }
        bool InReach(Actor p,Actor q,Vector2 at){
            string id=p.f.action;Vector2 d=at-p.Point;
            return d.magnitude<=ArenaRules.Reach(id) && Vector2.Dot(d.normalized,p.Forward)>=.23f &&
                (id!="grab" || q.f.y<.18f) && (id=="airkick" || id=="airjab" || q.f.y-p.f.y<=.86f);
        }
        void Contact(Actor p,Actor q){
            string id=p.f.action;
            if(id=="hold"){
                if(q.f.action=="caught")Hit(p,q,"throw");
                p.Set("recover",22);p.f.trail=0;return;
            }
            if(!Attack(id))return;
            bool lands=InReach(p,q,q.Point);
            if(q.f.action=="dash" && q.f.frames>5 && id!="grab" && InReach(p,q,q.origin)){
                q.f.opening=27;q.f.slips++;q.push*=.31f;Cue(q,"slip");
            }
            var strike=FieldRules.Get(id);
            if(!lands && id!="grab" && q.f.action!="dash" && p.activeLeft>1){
                p.activeLeft--;p.f.frames=1;return;
            }
            p.Set("recover",id=="grab"?22:strike.recovery+Math.Max(0,p.activeLeft-1));
            p.f.lastHit=id;p.f.trail=7;
            if(!lands || q.f.action=="dash")return;
            if(q.f.action=="guard" && id!="grab"){
                if(q.f.frames>=11){Hit(q,p,"reverse");q.Set("reverse",15);}
                else {q.Set("guard",Math.Min(10,strike.blockstun));q.push=p.Forward*1.5f;freeze=2;Cue(q,"block");}
                return;
            }
            if(id=="grab"){p.Set("hold",27);q.Set("caught",27);q.input="";q.f.combo=0;Cue(p,id);return;}
            Hit(p,q,id);
        }
        static bool Due(Actor p){
            return (p.f.action=="hold" || Attack(p.f.action)) && --p.f.frames==0;
        }
        void Step(Command hand){
            tick++;
            if(phase=="results")return;
            if(phase!="fight"){
                if(--pause>0)return;
                if(phase=="countdown"){phase="fight";Cue(null,"fight");}
                else if(a.f.wins>=target || b.f.wins>=target)phase="results";
                else NewRound();
                return;
            }
            if(freeze>0){freeze--;return;}
            remaining--;
            if(b.f.bot)Bot();
            Hand other=b.f.bot?ai:hand.second;
            Prepare(a,b,hand);Prepare(b,a,other);Travel(a,hand);Travel(b,other);
            Vector2 v=b.Point-a.Point;float length=v.magnitude;
            if(length<.92f && Mathf.Abs(a.f.y-b.f.y)<1.05f){
                Vector2 offset=(length<.001f?Vector2.right:v.normalized)*((.92f-length)*.5f);
                a.Point=Limit(a.Point-offset);b.Point=Limit(b.Point+offset);
            }
            bool first=Due(a),second=Due(b);
            if(first && second && InReach(a,b,b.Point) && InReach(b,a,a.Point)){
                a.Set("stun",15);b.Set("stun",15);a.f.reaction=b.f.reaction="bodyHit";Cue(null,"clash");
            }else {if(first)Contact(a,b);if(second)Contact(b,a);}
            if(a.f.hp>0 && b.f.hp>0 && remaining>0)return;
            Actor victor=a.f.hp==b.f.hp?null:a.f.hp>b.f.hp?a:b;
            winner=victor==null?0:victor.f.id;
            if(victor!=null && ++victor.f.wins==target)victor.f.sets++;
            foreach(var p in new[]{a,b}){
                p.Set(p.f.hp==0?"down":"idle",0);p.f.mx=p.f.mz=p.f.y=p.f.vy=0;
            }
            phase="intermission";pause=winner==0?115:240;
            Cue(victor,Mathf.Min(a.f.hp,b.f.hp)==0?"ko":"time");
        }
    }
}
