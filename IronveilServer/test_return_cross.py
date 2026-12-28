"""Regression checks for v0.9. Run with python -m unittest discover."""
import unittest
import asyncio
import math
from aiohttp.test_utils import TestClient,TestServer
from duel import Player, Room, OPENING, DASH_TICKS, MOVES, PRECISE, RULES, HZ, SIGNATURES
from edge_server import Server

class ReturnCross(unittest.TestCase):
    def start(self,gap=1.25,side=False):
        self.r=Room('DUEL',seed=71)
        a,b=Player(12,'A'),Player(13,'B')
        self.r.join(a);self.r.join(b);self.r.start()
        self.step(144)
        a.x,b.x=-gap/2,gap/2
        self.a,self.b=(b,a) if side else (a,b)
    def step(self,n):
        for _ in range(n):self.r.step()
    def send(self,p,move,**fields):
        p.accept(dict(move=move,**fields),self.r.tick)
    def avoid(self,lead=3,gap=1.25,side=False,move='kick'):
        self.start(gap,side)
        self.send(self.a,move);self.step(MOVES[move][0]-lead)
        self.send(self.b,'dash');self.step(lead)
    def test_all_ten_dodge_ticks_on_both_sides(self):
        for side in (False,True):
            for lead in range(1,DASH_TICKS+1):
                with self.subTest(lead=lead,side=side):
                    self.avoid(lead,side=side)
                    self.assertEqual(self.b.balance,0)
                    self.assertEqual(self.b.opening,OPENING if lead<=PRECISE else 0)
                    self.assertEqual(self.b.slips,1 if lead<=PRECISE else 0)
                    self.assertEqual(self.a.action,'recover')
    def test_last_second_grab_is_only_evaded(self):
        self.avoid(move='grab')
        self.assertEqual(self.b.opening,0)
        self.assertEqual(self.b.balance,0)
    def test_far_miss_gives_no_bonus(self):
        self.avoid(gap=4)
        self.assertEqual(self.b.slips,0)
        self.assertEqual((self.r.event,self.r.event_no),('fight',1))
    def test_check_original_range_when_moving_away(self):
        self.start(2.02)
        self.send(self.a,'kick');self.step(13)
        self.send(self.b,'dash',x=1);self.step(4)
        self.assertGreater(self.b.x-self.a.x,MOVES['kick'][1])
        self.assertEqual(self.b.opening,OPENING)
    def test_no_forged_cross_or_stats(self):
        self.start()
        self.send(self.b,'riposte',opening=27,returns=9,slips=9,evade='slipL')
        self.step(1)
        self.assertEqual((self.b.action,self.b.opening,self.b.slips,self.b.returns),('idle',0,0,0))
    def test_buffered_jab_converts_once(self):
        for side in (False,True):
            self.avoid(1,side=side)
            self.send(self.b,'jab');self.step(4)
            self.assertEqual(self.b.action,'riposte')
            self.assertEqual(self.b.opening,0)
            self.step(6)
            self.assertEqual(self.r.event,'riposte')
            self.assertEqual(self.r.actor,self.b.id)
            self.assertEqual(self.b.returns,1)
            self.assertEqual(self.a.reaction,'headHit')
            self.assertEqual(self.b.combo,0)
            self.step(24)
            self.send(self.b,'jab');self.step(1)
            self.assertEqual(self.b.action,'jab')
    def test_plain_kick_spends_window(self):
        self.avoid();self.step(10)
        self.send(self.b,'kick');self.step(1)
        self.assertEqual((self.b.opening,self.b.action),(0,'kick'))
    def test_opening_expires(self):
        self.avoid();self.step(OPENING-1)
        self.assertEqual(self.b.opening,1)
        self.send(self.b,'jab');self.step(1)
        self.assertEqual(self.b.action,'jab')
    def test_late_cross_can_be_countered(self):
        self.avoid(4);self.step(18)
        self.send(self.b,'jab');self.step(2)
        self.send(self.a,'guard');self.step(5)
        self.assertEqual(self.r.event,'reverse')
        self.assertEqual(self.b.returns,0)
        self.assertEqual(self.b.action,'stun')
    def test_stats_persist_only_through_rounds(self):
        self.avoid()
        self.r.new_round()
        self.assertEqual((self.b.opening,self.b.slips),(0,1))
        self.r.start()
        self.assertEqual(self.b.slips,0)
    def test_origin_not_eligible_behind_attacker(self):
        self.start()
        self.a.fx=-1;self.a.set('kick',1)
        self.send(self.b,'dash');self.step(1)
        self.assertEqual(self.b.slips,0)
    def test_lost_opening_on_ledge(self):
        self.avoid();self.b.x=7;self.step(1)
        self.assertEqual((self.b.action,self.b.opening),('hang',0))
    def test_neutral_moves_inward_on_flank(self):
        self.start()
        self.a.z=self.b.z=4
        self.send(self.b,'dash');self.step(3)
        self.assertLess(self.b.z,4)
    def test_four_motion_labels(self):
        for x,z,key in ((1,0,'drive'),(-1,0,'pull'),(0,1,'slipL'),(0,-1,'slipR')):
            self.start()
            self.send(self.a,'dash',x=x,z=z);self.step(1)
            self.assertEqual(self.a.view()['evade'],key)
    def test_reaction_timing(self):
        for m,tag,ticks in [('jab','headHit',15),('kick','bodyHit',19),('sweep','lowHit',19)]:
            self.start()
            self.a.set(m,1);self.step(1)
            self.assertEqual((self.b.view()['reaction'],self.b.frames),(tag,ticks))
            self.assertEqual(self.b.view()['lightHit'],ticks==15)
    def test_coach_from_spawn(self):
        r=Room('LEARN',seed=21);p=Player(1,'K')
        r.join(p);r.coach=True;r.local('bot')
        bot=r.players[-1]
        warnings=[];inputs=0
        for _ in range(540):
            if bot.bot_commit:warnings.append(bot.bot_commit)
            if bot.action=='kick' and bot.frames==4:
                p.accept(dict(move='dash'),r.tick);inputs+=1
            if p.opening>0:p.accept(dict(move='jab'),r.tick)
            r.step()
            if p.returns:break
        self.assertEqual(set(warnings),{'kick'})
        self.assertEqual((inputs,p.slips,p.returns),(1,1,1))
    def test_rivals_commit_to_different_move_pools(self):
        pools=[]
        for i in range(4):
            sample=set()
            for seed in range(56):
                r=Room('AI',seed=seed)
                p=Player(1,'YOU');r.join(p);r.local('bot')
                bot=r.players[-1];bot.look=i
                p.x,bot.x=-.62,.62
                r.bot(bot,p);sample.add(bot.bot_commit)
                self.assertGreaterEqual(bot.bot_wait,15)
            pools.append(sample)
        self.assertIn('grab',pools[2]);self.assertNotIn('grab',pools[0])
        for i,pool in enumerate(pools):
            self.assertIn('special',pool)
            self.assertIn(SIGNATURES[i],MOVES)
    def test_no_numerical_errors_in_shrinking_ring(self):
        for i in range(4):
            r=Room('HARD',seconds=15,seed=i)
            a=Player(1,'A',True);a.look=i;r.join(a);r.local('bot','hard')
            b=r.players[-1];b.look=(i+1)%4
            for k in range(HZ*180):
                r.step()
                for p in (a,b):
                    self.assertTrue(math.isfinite(p.distance))
                    self.assertLessEqual(p.returns,p.slips)
                    self.assertIn(p.opening,range(OPENING+1))
                if r.phase=='results':break
            self.assertEqual(r.phase,'results')

class Rules(unittest.IsolatedAsyncioTestCase):
    async def asyncSetUp(self):
        self.server=Server()
        self.client=TestClient(TestServer(self.server.app()))
        await self.client.start_server()
    async def asyncTearDown(self):await self.client.close()
    async def link(self,**attrs):
        ws=await self.client.ws_connect('/ws')
        await ws.send_json({'mode':'bot','v':RULES,'difficulty':'hard','coach':True,'other':3,**attrs})
        return ws,await asyncio.wait_for(ws.receive_json(),2)
    async def test_old_client_explains_upgrade(self):
        ws,msg=await self.link(v=5)
        self.assertIn('v1.9',msg['error'])
    async def test_coach_on_wire(self):
        ws,msg=await self.link()
        self.assertEqual((msg['rules'],msg['coach'],msg['difficulty']),(7,True,'easy'))
        self.assertEqual(msg['players'][1]['name'],'Vale')
        self.assertTrue({'evade','slips','returns','opening','reaction','wait'}<=msg['players'][0].keys())
    async def test_coach_cannot_modify_competitive_rooms(self):
        for mode in ('story','party','quick','room','shared'):
            ws,msg=await self.link(mode=mode)
            self.assertFalse(msg['coach'])
            await ws.close()
    async def test_health(self):
        msg=await (await self.client.get('/health')).json()
        self.assertEqual((msg['version'],msg['rules']),('1.9',7))
