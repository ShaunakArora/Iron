"""Run with python -m unittest -v in the EdgeServer folder."""
import asyncio
import math
import unittest
from aiohttp.test_utils import TestClient,TestServer
from duel import Room,Player,RADIUS,HZ,RUN
from edge_server import Server

class Combat(unittest.TestCase):
    def setUp(self):
        self.r=Room('ABCDE',seed=42)
        self.a=Player(1,'A')
        self.b=Player(2,'B')
        self.r.join(self.a)
        self.r.join(self.b)
        self.r.request(1)
        self.frames(144)
        self.a.x,self.b.x=-.65,.65
    def frames(self,n):
        for _ in range(n):self.r.step()
    def play(self,p,move,**kw):
        p.accept(dict(move=move,**kw),self.r.tick)
    def test_start(self):
        self.assertEqual(self.r.phase,'fight')
        self.assertEqual(self.r.round_no,1)
    def test_jab(self):
        self.play(self.a,'jab')
        self.frames(7)
        self.assertEqual(self.b.balance,0)
        self.frames(1)
        self.assertEqual(self.b.balance,10)
        self.assertGreater(self.b.u,3)
    def test_kick(self):
        self.play(self.a,'kick')
        self.frames(26)
        self.assertGreater(self.b.balance,10)
        self.assertGreater(self.b.x,1.1)
    def test_early_jab_interrupts_kick(self):
        self.play(self.a,'jab')
        self.play(self.b,'kick')
        self.frames(27)
        self.assertEqual(self.a.balance,0)
        self.assertGreater(self.b.balance,0)
    def test_clash(self):
        self.play(self.a,'jab')
        self.play(self.b,'jab')
        self.frames(10)
        self.assertEqual(self.r.event,'clash')
        self.assertEqual(self.a.balance,self.b.balance)
        self.assertAlmostEqual(self.a.u,-self.b.u)
    def test_throw(self):
        self.play(self.a,'grab')
        self.frames(13)
        self.assertEqual(self.b.action,'caught')
        self.frames(27)
        self.assertEqual(self.r.event,'throw')
        self.assertAlmostEqual(self.b.x,.65+21/HZ)
        self.assertAlmostEqual(self.b.u,21*.935)
    def test_reverse_throw(self):
        self.play(self.a,'grab')
        self.frames(20)
        self.play(self.b,'guard')
        self.r.step()
        self.assertEqual(self.r.event,'reverse')
        self.assertGreater(self.a.x,self.b.x)
        self.assertGreater(self.a.u,0)
        self.assertEqual(self.b.action,'reverse')
        self.assertGreater(self.b.guard_cd,60)
    def test_counter(self):
        self.play(self.a,'kick')
        self.frames(10)
        self.play(self.b,'guard')
        self.frames(7)
        self.assertEqual(self.r.event,'reverse')
        self.assertEqual(self.b.balance,0)
    def test_dodge(self):
        self.play(self.a,'kick')
        self.frames(13)
        self.play(self.b,'dash',z=1)
        self.frames(5)
        self.assertEqual(self.b.balance,0)
        self.assertGreater(self.b.dash_cd,0)
    def test_no_remote_grabs(self):
        self.b.x=4
        self.play(self.a,'grab')
        self.frames(16)
        self.assertEqual(self.b.action,'idle')
    def test_ledge_save(self):
        self.b.x=6.6
        self.r.step()
        self.assertFalse(self.b.rescue)
        self.play(self.b,'dash')
        self.r.step()
        self.assertEqual(self.r.event,'save')
        self.assertLess(self.b.distance,5)
        self.b.x=7
        self.r.step()
        self.assertEqual(self.a.wins,1)
    def test_missed_save(self):
        self.a.x=-7
        self.frames(74)
        self.assertEqual(self.r.winner,2)
        self.assertEqual(self.r.phase,'intermission')
    def test_double_out(self):
        self.a.x=-7
        self.b.x=7
        self.frames(74)
        self.assertEqual(self.r.winner,0)
        self.assertEqual(self.a.wins+self.b.wins,0)
    def test_timeout(self):
        self.b.x=1.4
        self.r.remaining=1
        self.r.step()
        self.assertLess(self.r.radius,RADIUS)
        self.assertEqual((self.r.winner,self.r.event),(1,'center'))
    def test_replay_and_series(self):
        for i in range(3):
            self.b.x=7
            self.b.rescue=False
            self.frames(241)
            if i<2:self.frames(144)
        self.assertEqual(self.r.phase,'results')
        self.assertEqual(self.a.sets,1)
        self.r.request(2)
        self.assertEqual(self.r.phase,'results')
        self.r.request(1)
        self.assertEqual((self.a.sets,self.a.wins,self.r.phase),(1,0,'countdown'))
    def test_invalid_inputs(self):
        self.a.accept(dict(move='win',wins=3,x=float('nan'),z=1e20),self.r.tick)
        self.r.step()
        self.assertEqual(self.a.wins,0)
        self.assertEqual(self.a.x,-.65)
        self.a.accept(dict(x=1,z=1),self.r.tick)
        self.frames(30)
        self.assertLess(math.hypot(self.a.x+.65,self.a.z),RUN*18/HZ)
        self.assertEqual((self.a.mx,self.a.mz),(0.,0.))
    def test_bot_soak(self):
        for seed in range(8):
            r=Room('X',seed=seed)
            r.join(Player(1,'A',True))
            r.local('bot')
            for _ in range(60*240):
                r.step()
                if r.phase=='results':break
            self.assertEqual(r.phase,'results')
            self.assertEqual(max(p.wins for p in r.players.values()),3)

class Integration(unittest.IsolatedAsyncioTestCase):
    async def asyncSetUp(self):
        self.server=Server()
        self.client=TestClient(TestServer(self.server.app()))
        await self.client.start_server()
    async def asyncTearDown(self):
        await self.client.close()
    async def join(self,room='',mode='room',version=7):
        ws=await self.client.ws_connect('/ws')
        await ws.send_json(dict(v=version,name='Guest',room=room,mode=mode))
        return ws,await asyncio.wait_for(ws.receive_json(),2)
    async def test_private_match(self):
        a,d=await self.join()
        b,e=await self.join(d['code'])
        self.assertNotEqual(e['me'],d['me'])
        self.assertEqual(len(e['players']),2)
        other,msg=await self.join(d['code'])
        self.assertIn('error',msg)
        await other.close()
        r=self.server.rooms[d['code']]
        await b.send_json({'start':True})
        await asyncio.sleep(.06)
        self.assertEqual(r.phase,'lobby')
        await a.send_json({'start':True})
        await asyncio.sleep(.09)
        self.assertEqual(r.phase,'countdown')
        await a.close()
        await asyncio.sleep(.08)
        self.assertEqual(r.owner,e['me'])
        self.assertEqual(r.phase,'lobby')
        await b.close()
        await asyncio.sleep(.08)
        self.assertNotIn(r.code,self.server.rooms)
    async def test_shared(self):
        ws,d=await self.join(mode='shared')
        r=self.server.rooms[d['code']]
        self.assertEqual(len(d['players']),2)
        self.assertFalse(r.players[-1].bot)
        r.pause=1
        await asyncio.sleep(.06)
        await ws.send_json(dict(x=1,second={'x':-1}))
        await asyncio.sleep(.12)
        self.assertGreater(r.players[d['me']].x,-2.6)
        self.assertLess(r.players[-1].x,2.6)
        await ws.close()
        await asyncio.sleep(.08)
        self.assertEqual(len(self.server.rooms),0)
    async def test_bot(self):
        ws,d=await self.join(mode='bot')
        self.assertTrue(d['players'][1]['bot'])
        self.assertEqual(d['phase'],'countdown')
        await ws.close()
    async def test_wrong_version(self):
        ws,msg=await self.join(version=1)
        self.assertIn('error',msg)
        await ws.close()
    async def test_missing_room(self):
        ws,msg=await self.join('XXXXX')
        self.assertIn('error',msg)
        await ws.close()
    async def test_health(self):
        ans=await self.client.get('/health')
        self.assertEqual((await ans.json())['game'],'Ironveil - The Four Paths')

if __name__=='__main__':unittest.main()
