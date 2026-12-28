"""Fixed novice policy, uses only visible information. No reaction to incoming moves."""
import sys, random,math
sys.path.insert(0,sys.argv[1])
from duel import Room, Player, norm
def trials(level,n,rival):
    sets=rounds=total=saves=attempts=0
    for seed in range(n):
        r=Room('bot',seed=seed)
        p=Player(1,'Test')
        r.join(p)
        r.difficulty=level
        r.local('bot')
        q=r.players[-1]
        q.look=rival
        nxt=0
        rng=random.Random(501+seed)
        for t in range(18000):
            if r.phase=='fight' and t>=nxt:
                dx,dz=q.x-p.x,q.z-p.z
                d=math.hypot(dx,dz)
                x,z=norm(dx,dz) if d>1.45 else (0,0)
                move=''
                if p.action=='hang':
                    if rng.random()<.35:move='dash'
                elif d<2.06 and rng.random()<.56:move=rng.choice(('jab','kick','kick'))
                p.accept(dict(x=x,z=z,move=move),r.tick)
                nxt=t+rng.randrange(11,17)
            previo=r.event_no;prev=q.rescue
            r.step()
            attempts+=int(prev and not q.rescue)
            if previo!=r.event_no and r.event=='save' and r.actor==q.id:saves+=1
            if r.phase=='results':break
        assert r.phase=='results', (level,seed)
        sets+=int(p.wins==3)
        rounds+=p.wins;total+=p.wins+q.wins
    print(level,rival,sets,'wins of',n,'rounds',rounds,'of',total, 'bot saves',saves,'of',attempts)
for lv in sys.argv[3:]:
    for rival in range(4):trials(lv,int(sys.argv[2]),rival)
