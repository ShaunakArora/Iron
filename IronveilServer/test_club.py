import unittest,asyncio
from aiohttp.test_utils import TestClient,TestServer
from edge_server import Server,appearance
from duel import VICTORY, Room,Player
class Club(unittest.IsolatedAsyncioTestCase):
    async def asyncSetUp(self):
        self.server=Server()
        self.client=TestClient(TestServer(self.server.app()))
        await self.client.start_server()
    async def asyncTearDown(self):
        await self.client.close()
    async def link(self,mode,**attrs):
        s=await self.client.ws_connect('/ws')
        await s.send_json({'mode':mode,'v':7,'name':'K','room':'',**attrs})
        return s,await asyncio.wait_for(s.receive_json(),2)
    async def test_probe_is_private(self):
        a,lobby=await self.link('room')
        b,peer=await self.link('join',room=lobby['code'])
        await a.send_json({'probe':117})
        for _ in range(12):
            d=await asyncio.wait_for(a.receive_json(),2)
            if d['echo']==117:break
        self.assertEqual(d['echo'],117)
        self.assertEqual((await asyncio.wait_for(b.receive_json(),2))['echo'],0)
        await b.send_json({'probe':-77})
        self.assertEqual((await asyncio.wait_for(b.receive_json(),2))['echo'],0)
        await a.close()
        await b.close()

    async def test_join_after_disconnect(self):
        host,lobby=await self.link('room')
        peer,_=await self.link('join',room=lobby['code'])
        await host.close()
        await asyncio.sleep(.08)
        returning,d=await self.link('join',room=lobby['code'])
        self.assertEqual(d['phase'],'lobby')
        self.assertEqual(len(d['players']),2)
        await returning.close()
        await peer.close()

    async def test_story(self):
        for i,rival in enumerate(['Ember','Rook','Vale','Tide']):
            ws,d=await self.link('story',look=i,other=(i+1)%4,difficulty='easy')
            self.assertTrue(self.server.rooms[d['code']].story)
            self.assertEqual((d['players'][1]['name'],d['players'][0]['look'],d['target']),(rival,i,3))
            self.assertTrue(d['players'][1]['bot'])
            await ws.close()
    async def test_quick_pair_and_requeue(self):
        private,info=await self.link('room')
        one,a=await self.link('quick',look=7)
        two,b=await self.link('quick',look=9)
        self.assertNotEqual(info['code'],a['code'])
        self.assertEqual(a['code'],b['code'])
        self.assertEqual([p['look'] for p in b['players']],[7,9])
        self.assertEqual(b['phase'],'countdown')
        await one.close()
        await asyncio.sleep(.06)
        three,c=await self.link('quick',look=4)
        self.assertEqual(c['code'],b['code'])
        self.assertEqual(c['phase'],'countdown')
    async def test_private_only(self):
        one,a=await self.link('quick')
        two,b=await self.link('join',room=a['code'])
        self.assertIn('error',b)
        self.assertEqual(len(self.server.rooms[a['code']].players),1)
    async def test_party(self):
        ws,d=await self.link('party',look=3,other=10,guest='Adi')
        self.assertEqual(d['target'],1)
        self.assertEqual(d['kind'],'shared')
        self.assertEqual([p['look'] for p in d['players']],[3,10])
        self.assertEqual(d['players'][1]['name'],'Adi')
        r=self.server.rooms[d['code']]
        r.phase='fight'
        p=r.players[d['me']]
        p.hp=0
        r.step()
        self.assertEqual(r.winner,-1)
        self.assertEqual(r.pause,VICTORY)
        for _ in range(VICTORY):r.step()
        self.assertEqual(r.phase,'results')
        self.assertEqual(r.players[-1].sets,1)
    async def test_invalid(self):
        for value in [True,None,3.5,'1',[],{},-1,12,9000]:
            self.assertEqual(appearance(value),0)
        for i in range(12):self.assertEqual(appearance(i),i)
        ws,d=await self.link('party',look=202,other=-1)
        self.assertEqual([p['look'] for p in d['players']],[0,1])
    async def test_old_protocol(self):
        ws,d=await self.link('bot',v=4)
        self.assertIn('error',d)
    async def test_private_outfits_rematch(self):
        ws,d=await self.link('room',look=11)
        peer,e=await self.link('join',room=d['code'],look=6)
        r=self.server.rooms[d['code']]
        r.start()
        for i in range(3):
            r.resolve(r.players[e['me']],'center')
            for _ in range(VICTORY):r.step()
        self.assertEqual(r.phase,'results')
        r.request(e['me']);r.request(d['me'])
        self.assertEqual([p.look for p in r.players.values()],[11,6])
        self.assertEqual(r.phase,'countdown')
    async def test_party_draw(self):
        ws,d=await self.link('party')
        r=self.server.rooms[d['code']]
        r.resolve(None,'out')
        while r.phase=='intermission':r.step()
        self.assertEqual(r.phase,'countdown')
        self.assertEqual(r.round_no,2)
        self.assertEqual(sum(p.wins for p in r.players.values()),0)
