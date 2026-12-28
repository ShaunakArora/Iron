"""Ironveil - The Four Paths | Authoritative two-fighter simulation. One tick is 1/60 s."""
import math
import random
import re

HZ=60
VICTORY=240
CAST=("Tide","Ember","Rook","Vale")
STEP=1/HZ
RADIUS=6.4
DASH_TICKS=10
PRECISE=5             # the first five ticks of a dodge
OPENING=27            # one response, including buffered input
RULES=7
WEAPONS=('tidecut','emberrush','rookfall','valearc')
VITALITY=120
FOCUS_COST=50
POWER={'jab':7,'cross':9,'kick':14,'sweep':13,'finish':21,'hook':17,'knee':19,'uppercut':19,'backkick':20,'sidekick':17,'airkick':16,'airjab':9,'riposte':20,'throw':19,'reverse':13,'tidecut':27,'emberrush':24,'rookfall':32,'valearc':25}

# windup ticks, reach, launch speed, recovery ticks, temporary imbalance
MOVES={
    'tidecut':(16,2.78,9,25,18),'emberrush':(11,2.28,8,21,15),
    'rookfall':(23,2.62,11,30,22),'valearc':(14,2.94,8,25,17),
    'riposte':(7,2.52,16.8,19,19),
    'jab':(8,1.98,3.4,10,10), 'cross':(7,2.28,3.9,10,11),
    'hook':(10,2.57,17.8,18,17), 'finish':(13,2.73,22,22,21),
    'kick':(17,2.30,14.8,19,18), 'sweep':(12,2.49,16,17,17),
    'grab':(13,1.66,0,22,0),'airkick':(9,2.45,17,20,16),
    'airjab':(7,2.12,9.2,12,12),
    'backkick':(18,2.45,18.0,23,20), 'uppercut':(12,1.92,15.4,18,17),
    'knee':(11,1.58,16.5,19,18), 'sidekick':(16,2.65,16.0,22,18)
}
ACTIONS=('jab','kick','grab','guard','dash','jump','special','weapon')
SIGNATURES=('backkick','uppercut','knee','sidekick')
LIGHT=('jab','cross')
DIFFICULTIES=('easy','normal','hard')
BUFFER=14
CHAIN=31
RUN=6.6

def towards(x,z,tx,tz,limit):
    dx,dz=tx-x,tz-z
    factor=min(1,limit/max(.00001,math.hypot(dx,dz)))
    return x+dx*factor,z+dz*factor

def norm(x,z):
    d=math.hypot(x,z)
    return (x/d,z/d) if d>1e-6 else (0.,0.)

def value(n):
    return n if type(n) in (int,float) and abs(n)<=2 else 0.

class Player:
    def __init__(self,pid,name,bot=False):
        self.id=pid
        self.name=re.sub('[^A-Za-z0-9 _-]','',str(name))[:12].strip() or 'Player'
        self.look=0
        self.bot=bot
        self.wins=self.sets=self.slips=self.returns=0
        self.spawn(-1)
    def spawn(self,side):
        self.hp=VITALITY
        self.focus=25
        self.x,self.z=side*2.6,0.
        self.fx,self.fz=-side,0.
        self.u=self.v=self.ix=self.iz=0.
        self.queue=[]
        self.y=self.vy=self.mx=self.mz=0.
        self.combo=self.window=self.jump_cd=self.jump_buffer=self.trail=0
        self.last_hit=''
        self.air_used=False
        self.origin=(self.x,self.z)
        self.evade=self.reaction=''
        self.light_hit=False
        self.opening=0
        self.bot_ready=0
        self.bot_commit=''
        self.bot_think=0
        self.bot_save=False
        self.bot_react=0

        self.last=-100
        self.action='idle'
        self.frames=self.dash_cd=self.guard_cd=self.balance=self.quiet=0
        self.rescue=True
        self.bot_wait=0
    @property
    def distance(self):
        return math.hypot(self.x,self.z)
    def accept(self,cmd,tick):
        if not isinstance(cmd,dict):return
        x,z=value(cmd.get('x')),value(cmd.get('z'))
        length=max(1.,math.hypot(x,z))
        self.ix,self.iz=x/length,z/length
        action=cmd.get('move')
        if cmd.get('jump') is True or action=='jump':
            self.jump_buffer=tick+9
        if action in ACTIONS and action!='jump':
            if action in ('guard','dash') or (self.queue and self.queue[0][0] in ('guard','dash')):
                self.queue.clear()
            if len(self.queue)<2:
                # Fast two-button sequences survive attack windup.
                self.queue.append((action,tick+BUFFER+len(self.queue)*8))
        self.last=tick
    def clear_chain(self):
        self.combo=self.window=0
    def set(self,act,n):
        self.action,self.frames=act,n
        if act not in ('idle','dash'):self.opening=0
    def idle(self):
        self.set('idle',0)
    def launch(self,dx,dz,force,amount):
        self.reaction='bodyHit'
        self.light_hit=force<10
        self.clear_chain()
        self.queue.clear()
        self.bot_commit=''
        self.jump_buffer=0
        self.mx=self.mz=0.
        velocity=force*(1+self.balance*.007)
        self.u,self.v=dx*velocity,dz*velocity
        self.balance=min(100,self.balance+amount)
        self.quiet=0
        self.set('stun',15 if force<10 else 19)
    def view(self):
        return dict(hp=self.hp,focus=self.focus,id=self.id,look=self.look,name=self.name,bot=self.bot,wins=self.wins,sets=self.sets,
            x=round(self.x,3),z=round(self.z,3),fx=round(self.fx,3),fz=round(self.fz,3),
            action=self.action,frames=self.frames,dash=self.dash_cd,guard=self.guard_cd,
            balance=int(self.balance),rescue=self.rescue,y=round(self.y,3),vy=round(self.vy,2),
            mx=round(self.mx,2),mz=round(self.mz,2),combo=self.combo,window=self.window,
            lastHit=self.last_hit,trail=self.trail,telegraph=self.bot_commit,
            wait=self.bot_wait if self.bot_commit else 0,evade=self.evade,reaction=self.reaction,lightHit=self.light_hit,opening=self.opening,
            slips=self.slips,returns=self.returns)

class Room:
    def __init__(self,code,seconds=45,seed=None,vitality=False):
        self.vitality=vitality
        self.code=code
        self.players={}
        self.owner=0
        self.kind='room'
        self.target=3
        self.quick=False
        self.story=False
        self.coach=False
        self.difficulty='easy'
        self.phase='lobby'
        self.seconds=seconds
        self.rng=random.Random(seed)
        self.radius=RADIUS
        self.remaining=self.round_no=self.tick=self.winner=self.event_no=self.actor=0
        self.event=''
        self.pause=0
        self.ready=set()
    def join(self,p):
        if self.phase!='lobby' or len(self.players)>=2:raise ValueError('That rooftop is full.')
        self.players[p.id]=p
        if not self.owner:self.owner=p.id
        p.spawn(1 if len(self.players)==2 else -1)
    def leave(self,pid):
        self.players.pop(pid,None)
        self.ready.clear()
        if self.kind!='room':
            self.players.clear()
        self.owner=next(iter(self.players),0)
        self.phase='lobby'
        self.event=''
        self.winner=0
        for p in self.players.values():
            p.spawn(-1)
            p.wins=p.sets=p.slips=p.returns=0
    def local(self,mode,difficulty=None):
        if difficulty is not None:
            self.difficulty=difficulty if difficulty in DIFFICULTIES else 'easy'
        self.kind=mode
        self.join(Player(-1,'KITE' if mode=='bot' else 'Player 2',mode=='bot'))
        self.start()
    def request(self,pid):
        if self.phase=='lobby' and pid==self.owner and len(self.players)==2:
            self.start()
        elif self.phase=='results' and pid in self.players:
            self.ready.add(pid)
            if self.kind!='room' or len(self.ready)==2:self.start()
    def start(self):
        if len(self.players)!=2:return
        self.ready.clear()
        for p in self.players.values():p.wins=p.slips=p.returns=0
        self.round_no=0
        self.new_round()
    def new_round(self):
        self.round_no+=1
        self.radius=RADIUS
        self.winner=0
        self.phase='countdown'
        self.remaining=self.seconds*HZ
        self.pause=144
        self.event=''
        for p,side in zip(self.players.values(),(-1,1)):p.spawn(side)
    def event_at(self,kind,p):
        self.event_no+=1
        self.event=kind
        self.actor=p.id if p else 0
    def resolve(self,p,reason):
        self.winner=p.id if p else 0
        if p:p.wins+=1
        self.event_at(reason,p)
        self.pause=VICTORY if p else 115
        self.phase='intermission'
        if p and p.wins==self.target:
            p.sets+=1
    def damage(self,p,q,key):
        if not self.vitality:return
        q.hp=max(0,q.hp-POWER[key])
        if key not in WEAPONS:p.focus=min(100,p.focus+14)
        q.focus=min(100,q.focus+8)
        # Recoil leaves both players close enough to continue the exchange.
        q.u*=.29
        q.v*=.29
        q.balance=0
    def bot(self,p,q):
        # A bot commits before its attack. One roll per ledge or grab, no retries.
        level=DIFFICULTIES.index(self.difficulty)
        p.bot_think=max(0,p.bot_think-1)
        if p.action=='hang':
            if p.bot_save and p.frames<=24:
                p.accept(dict(move='dash'),self.tick)
                p.bot_save=False
            return
        if p.action=='caught':
            if p.bot_react and p.frames<=p.bot_react:
                p.accept(dict(move='guard'),self.tick)
                p.bot_react=0
            return
        if p.action=='stun':
            p.bot_commit=''
            p.bot_wait=0
            return
        if p.bot_commit:
            p.bot_wait-=1
            if p.bot_wait<=0:
                p.accept(dict(move=p.bot_commit),self.tick)
                p.bot_commit=''
                p.bot_ready=self.tick+(64 if self.coach else self.rng.randint(*((28,43),(15,25),(8,18))[level]))
            return
        if p.bot_think>0:return
        p.bot_think=self.rng.randint(*((6,10),(4,7),(3,5))[level])
        dx,dz=norm(q.x-p.x,q.z-p.z)
        d=math.hypot(q.x-p.x,q.z-p.z)
        style=p.look%4
        if self.coach:
            # The same input pipeline as a real fight. Give the trainee time to read a single kick.
            p.bot_think=4
            if p.action!='idle':return
            if q.action in ('hang','fall'):p.accept({},self.tick);return
            if d>1.62:
                p.accept(dict(x=.55*dx,z=.55*dz),self.tick)
            else:
                p.accept({},self.tick)
                if self.tick>=p.bot_ready:
                    p.bot_commit='kick'
                    p.bot_wait=33
            return
        # Tide circles, Ember closes with boxing combinations, Rook grapples, Vale fights at range.
        gap=(1.58,1.31,1.19,1.82)[style]
        drift=(.08,.17,.28)[level]*(1.3,1,.4,1.12)[style]*math.sin(self.tick*.04+style)
        walk=(.78,.91,.98)[level] if d>gap else (-.24 if style==3 and d<1.32 else -.02)
        x,z=dx*walk-dz*drift,dz*walk+dx*drift
        move=''
        rim=p.distance>self.radius-1.16
        if rim:x,z=norm(-p.x,-p.z)
        if p.action=='recover' and p.combo and level>0 and d<2.36 and not p.queue:
            if self.rng.random()<(.78 if style==1 else .35):
                move='jab' if p.combo==1 else self.rng.choice(['jab','kick'])
        elif p.action=='idle' and q.action not in ('hang','fall'):
            if p.opening and d<2.4 and level:
                move='jab'
            elif (level and q.action in MOVES and q.frames<=9 and d<2.15
                  and self.rng.random()<(0,.24,.33)[level]):
                if not rim and not p.dash_cd and style in (0,3):
                    # Choose the tangent that ends closer to the centre.
                    side=1 if p.x*(-dz)+p.z*dx<=0 else -1
                    x,z=-side*dz,side*dx
                    move='dash'
                elif not p.guard_cd:move='guard'
            elif self.tick>=p.bot_ready and d<(1.99,1.78,1.48,2.18)[style]:
                pool=(['jab','kick','special'],['jab','jab','kick','special'],
                      ['jab','grab','grab','special'],['kick','special','special','jab'])[style]
                pool=[a for a in pool if d<=MOVES[SIGNATURES[style] if a=='special' else a][1]-.02]
                if pool:
                    p.bot_commit=self.rng.choice(pool)
                    if self.vitality and p.focus>=FOCUS_COST and self.rng.random()<.35:p.bot_commit='weapon'
                    extra=((0,0,0,0),(0,3,4,0),(0,1,2,0))[level][style]
                    p.bot_wait=extra+self.rng.randint(*((15,18),(5,9),(4,7))[level])
                    x,z=(.19*dx,.19*dz) if d>1.65 else (0.,0.)
        p.accept(dict(x=x,z=z,move=move),self.tick)

    def process(self,p,q):
        p.opening=max(0,p.opening-1)
        if p.bot:self.bot(p,q)
        if self.tick-p.last>17:p.ix=p.iz=0.
        p.queue=[item for item in p.queue if item[1]>=self.tick]
        cmd=p.queue[0][0] if p.queue else ''
        p.guard_cd=max(0,p.guard_cd-1)
        p.dash_cd=max(0,p.dash_cd-1)
        p.jump_cd=max(0,p.jump_cd-1)
        p.window=max(0,p.window-1)
        p.trail=max(0,p.trail-1)
        if not p.window:p.combo=0
        p.quiet+=1
        if p.quiet>110:p.balance=max(0,p.balance-.18)
        act=p.action
        if act=='hang':
            if cmd=='dash' or p.jump_buffer>=self.tick:
                p.queue.clear()
                p.jump_buffer=0
                dx,dz=norm(-p.x,-p.z)
                p.x,p.z=dx*(1.7-self.radius),dz*(1.7-self.radius)
                p.u,p.v=dx*4,dz*4
                p.set('recover',9)
                self.event_at('save',p)
            elif p.frames<=1:p.set('fall',60)
            else:p.frames-=1
            return
        if act=='caught':
            if cmd=='guard' and p.guard_cd==0:
                p.queue.clear()
                p.guard_cd=65
                self.counter(p,q)
            return
        if act in ('hold','fall'):return
        if act in MOVES:
            # Maintain aim early while allowing a late sidestep.
            if p.frames>5:
                p.fx,p.fz=norm(q.x-p.x,q.z-p.z)
            return
        if act!='idle':
            p.frames-=1
            # Cancel a successful light strike into a follow-up after four ticks.
            link=act=='recover' and p.combo in (1,2) and p.frames<=6 and cmd in ('jab','kick')
            evade=act=='recover' and p.frames<=8 and (cmd=='dash' or p.jump_buffer>=self.tick)
            # Let a queued punch interrupt the end of a successful slip.
            reply=act=='dash' and p.opening and cmd=='jab' and p.frames<=6
            if p.frames<=0 or link or evade or reply:p.idle()
            else:return
        if p.y<=0 and p.jump_buffer>=self.tick and not p.jump_cd:
            p.opening=0
            p.vy=8.7
            p.jump_buffer=0
            p.jump_cd=17
            p.air_used=False
            p.clear_chain()
        air=p.y>0 or p.vy>0
        p.fx,p.fz=norm(q.x-p.x,q.z-p.z)
        if not cmd:
            # Free running away from striking range. Turn to the rival on attack.
            if math.hypot(q.x-p.x,q.z-p.z)>2.7 and math.hypot(p.ix,p.iz)>.12:
                p.fx,p.fz=norm(p.ix,p.iz)
            return
        if cmd=='weapon' and (not self.vitality or p.focus<FOCUS_COST or air):
            p.queue.pop(0)
            return
        if cmd=='guard' and (p.guard_cd or air):return
        if cmd=='dash' and (p.dash_cd or air):return
        if air and (cmd=='grab' or p.air_used):return
        p.queue.pop(0)
        if cmd=='guard':
            p.clear_chain()
            p.guard_cd=65
            p.set('guard',16)
        elif cmd=='dash':
            p.clear_chain()
            dx,dz=norm(p.ix,p.iz)
            if not dx and not dz:
                # Neutral dodge keeps facing the opponent and prefers the safer flank.
                sign=1 if -p.fz*p.x+p.fx*p.z<=0 else -1
                dx,dz=-p.fz*sign,p.fx*sign
            side=dx*p.fz-dz*p.fx
            along=dx*p.fx+dz*p.fz
            p.origin=(p.x,p.z)
            p.evade=('slipR' if side>0 else 'slipL') if abs(side)>=abs(along) else ('drive' if along>0 else 'pull')
            p.opening=0
            p.u,p.v=dx*12,dz*12
            p.mx=p.mz=0
            p.dash_cd=44
            p.set('dash',DASH_TICKS)
        elif cmd in ('jab','kick','grab','special','weapon'):
            if cmd=='weapon':
                p.focus-=FOCUS_COST
                p.clear_chain()
                cmd=WEAPONS[p.look%4]
                # Motion is decided here, never by a client's animation.
                p.u=p.v=0
            elif p.opening and cmd=='jab' and not air:
                p.clear_chain()
                cmd='riposte'
                # Brake the sideways slide. The return step is short and never teleports.
                p.u,p.v=p.fx*2.7,p.fz*2.7
            elif air:
                cmd='airkick' if cmd in ('kick','special') else 'airjab'
                p.air_used=True
                p.clear_chain()
            elif p.combo in (1,2) and cmd in ('jab','kick'):
                cmd={1:{'jab':'cross','kick':'sweep'},2:{'jab':'hook','kick':'finish'}}[p.combo][cmd]
                # Small step toward the opponent closes the gap made by the jab.
                reach_step=min(.47,max(0,math.hypot(p.x-q.x,p.z-q.z)-1.26))
                p.u+=p.fx*reach_step*5
                p.v+=p.fz*reach_step*5
            else:
                p.clear_chain()
                if cmd=='special':cmd=SIGNATURES[p.look%4]
            p.set(cmd,MOVES[cmd][0])

    def counter(self,p,q):
        dx,dz=norm(q.x-p.x,q.z-p.z)
        # Swap sides to put the attacker closer to the ledge behind the defender.
        p.x,q.x=q.x,p.x
        p.z,q.z=q.z,p.z
        p.u=p.v=0.
        p.fx,p.fz=-dx,-dz
        q.launch(-dx,-dz,18,20)
        p.mx=p.mz=0
        p.clear_chain()
        p.set('reverse',15)
        self.damage(p,q,'reverse')
        self.event_at('reverse',p)
    def advance_body(self,p):
        from root_motion import LUNGES
        if p.action in ('hold','caught','hang','fall'):return
        airborne=p.y>0 or p.vy>0
        if airborne:
            p.vy-=25*STEP
            p.y=max(0,p.y+p.vy*STEP)
            if p.y<=0:
                p.vy=0
                p.air_used=False
        # Move through windups, partial recovery and parries. Hit impulses are
        # separate from steering so direction changes never erase a launch.
        scale={'idle':1,'guard':.59,'recover':.74,'dash':.38,'reverse':.40,
               'stun':.12,'kick':.59,'grab':.59}.get(p.action,.77)
        if airborne and p.action!='stun':scale=max(.88,scale)
        speed=RUN*scale
        ax,az=p.ix*speed,p.iz*speed
        accel=42 if airborne else 83
        if not airborne and p.mx*ax+p.mz*az<=0:accel=119
        p.mx,p.mz=towards(p.mx,p.mz,ax,az,accel*STEP)
        if p.action=='dash' and p.frames==1:
            p.u*=.28
            p.v*=.28
        # Brake ordinary walking at the lip. Being hit, jumping and dodging
        # can still carry a fighter out, even with steering held inward.
        x,z=p.x+p.mx*STEP,p.z+p.mz*STEP
        if not airborne and p.action not in ('dash','stun') and p.distance<=self.radius and math.hypot(x,z)>self.radius-.08:
            cap=max(p.distance,self.radius-.08)
            length=max(cap,math.hypot(x,z))
            x,z=x*cap/length,z*cap/length
        if p.action in LUNGES:
            track=LUNGES[p.action]
            if 0<p.frames<=len(track):
                d=track[len(track)-p.frames]
                x+=p.fx*d;z+=p.fz*d
        p.x=x+p.u*STEP
        p.z=z+p.v*STEP
        p.u*=.935
        p.v*=.935
        if abs(p.u)<.04:p.u=0
        if abs(p.v)<.04:p.v=0

    def can_hit(self,p,q):
        return q.action not in ('hang','fall','dash') and self.in_range(p,q,q.x,q.z)

    def in_range(self,p,q,x,z):
        if p.action=='grab' and (q.y>.18 or p.y>.18):return False
        if p.action not in ('airkick','airjab') and q.y-p.y>.86:return False
        dx,dz=norm(x-p.x,z-p.z)
        return (math.hypot(x-p.x,z-p.z)<=MOVES[p.action][1]
                and p.fx*dx+p.fz*dz>=.23)

    def strike(self,p,q):
        move=p.action
        _,reach,force,recovery,impact=MOVES[move]
        dx,dz=norm(q.x-p.x,q.z-p.z)
        hit=self.can_hit(p,q)
        # Evaluate the attack against the pre-dodge spot on its actual contact tick.
        # A distant whiff, grab or early dodge cannot earn an opening.
        if (q.action=='dash' and q.frames>DASH_TICKS-PRECISE and move!='grab'
                and self.in_range(p,q,*q.origin)):
            q.opening=OPENING
            q.slips+=1
            q.u*=.31
            q.v*=.31
            self.event_at('slip',q)
        p.set('recover',recovery)
        p.last_hit=move
        p.trail=7
        if not hit:
            p.clear_chain()
            return
        if q.action=='guard':
            p.clear_chain()
            self.counter(q,p)
            return
        if move=='grab':
            p.set('hold',27)
            q.set('caught',27)
            q.clear_chain()
            p.u=p.v=q.u=q.v=p.mx=p.mz=q.mx=q.mz=0.
            if q.bot:
                q.bot_commit=''
                q.bot_react=11 if self.rng.random()<(0,.16,.39)[DIFFICULTIES.index(self.difficulty)] else 0
            self.event_at('grab',p)
        else:
            if move=='riposte':p.returns+=1
            q.launch(dx,dz,force,impact)
            self.damage(p,q,move)
            q.reaction='lowHit' if move=='sweep' else 'headHit' if move in ('jab','cross','hook','airjab','uppercut','finish','riposte') else 'bodyHit'
            if move in LIGHT:
                p.combo=1 if move=='jab' else 2
                p.window=CHAIN
                q.frames=15
            else:
                p.clear_chain()
                if move in ('finish','hook'):p.queue.clear()
            self.event_at(move,p)

    def edge(self,p):
        if self.vitality:
            if p.distance>self.radius-.35:
                nx,nz=norm(p.x,p.z)
                p.x,p.z=nx*(self.radius-.35),nz*(self.radius-.35)
                out=max(0,p.u*nx+p.v*nz)
                p.u-=nx*out;p.v-=nz*out
            return
        if p.action in ('fall','hang') or p.distance<=self.radius:return
        # Air control allows a short recovery arc, but no hovering off-stage.
        if p.y>.01 and p.distance<self.radius+1.45:return
        p.u=p.v=p.mx=p.mz=p.y=p.vy=0.
        p.clear_chain()
        p.queue.clear()
        p.jump_buffer=0
        p.bot_commit=''
        if p.rescue:
            p.rescue=False
            p.set('hang',72)
            if p.bot:
                p.bot_save=self.rng.random() < (.22,.68,.83)[DIFFICULTIES.index(self.difficulty)]
            self.event_at('ledge',p)
        else:p.set('fall',60)

    def step(self):
        self.tick+=1
        if self.phase in ('countdown','intermission'):
            self.pause-=1
            if self.pause<=0:
                if self.phase=='countdown':
                    self.phase='fight'
                    self.event_at('fight',None)
                elif any(p.wins>=self.target for p in self.players.values()):self.phase='results'
                else:self.new_round()
            return
        if self.phase!='fight':return
        self.remaining-=1
        self.radius=RADIUS if self.vitality else RADIUS-3.8*max(0,1-self.remaining/(min(15,self.seconds/2)*HZ))
        a,b=self.players.values()
        pairs=((a,b),(b,a))
        for p,q in pairs:self.process(p,q)
        for p,q in pairs:
            if p.action=='hold':
                p.frames-=1
                q.frames=p.frames
                if p.frames<=0:
                    dx,dz=norm(q.x-p.x,q.z-p.z)
                    q.launch(dx,dz,21,24)
                    self.damage(p,q,'throw')
                    p.set('recover',22)
                    self.event_at('throw',p)
        for p in (a,b):self.advance_body(p)
        if not any(p.action in ('hang','fall') for p in (a,b)):
            d=math.hypot(a.x-b.x,a.z-b.z)
            if d<.92 and abs(a.y-b.y)<1.05:
                dx,dz=norm(b.x-a.x,b.z-a.z) if d>.0001 else (1.,0.)
                for p,sign in ((a,-1),(b,1)):
                    p.x+=sign*dx*(.92-d)*.5
                    p.z+=sign*dz*(.92-d)*.5
        due=[]
        for p,q in pairs:
            if p.action in MOVES:
                p.frames-=1
                if not p.frames:due.append((p,q))
        if len(due)==2 and self.can_hit(a,b) and self.can_hit(b,a):
            for p,q in pairs:p.launch(*norm(p.x-q.x,p.z-q.z),8,5)
            self.event_at('clash',None)
        else:
            for p,q in sorted(due,key=lambda pair:not self.can_hit(*pair)):
                if p.action in MOVES:self.strike(p,q)
        for p in (a,b):self.edge(p)
        for p,q in pairs:
            if (p.action=='hold' and q.action!='caught') or (p.action=='caught' and q.action!='hold'):
                p.idle()
        if self.vitality:
            if min(a.hp,b.hp)<=0 or self.remaining<=0:
                victor=a if a.hp>b.hp else b if b.hp>a.hp else None
                for p in (a,b):
                    p.set('down' if p.hp<=0 else 'idle',0)
                    p.mx=p.mz=p.y=p.vy=0.
                self.resolve(victor,'ko' if min(a.hp,b.hp)<=0 else 'time')
            return
        fallen=[p for p in (a,b) if p.action=='fall']
        if fallen:
            self.resolve(None if len(fallen)==2 else b if a in fallen else a,'out')
        elif self.remaining<=0:
            gap=a.distance-b.distance
            self.resolve(None if abs(gap)<.05 else a if gap<0 else b,'center')
    def state(self):
        return dict(vitality=self.vitality,rules=RULES,coach=self.coach,code=self.code,target=self.target,kind=self.kind,quick=self.quick,difficulty=self.difficulty,phase=self.phase,owner=self.owner,
            tick=self.tick,round=self.round_no,pause=self.pause,winner=self.winner,
            left=round(self.remaining*STEP,2),radius=round(self.radius,3),
            serial=self.event_no,cue=self.event,actor=self.actor,ready=list(self.ready),
            players=[p.view() for p in self.players.values()])
