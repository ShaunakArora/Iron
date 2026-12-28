import unittest,math
from duel import Room, Player, MOVES, POWER, WEAPONS, HZ
class Championship(unittest.TestCase):
    def arena(self):
        r=Room('NEW',seed=21,vitality=True)
        a,b=Player(1,'A'),Player(2,'B')
        r.join(a);r.join(b);r.start();r.phase='fight'
        a.x,b.x=-.66,.66
        return r,a,b
    def test_health_and_wall(self):
        r,a,b=self.arena()
        a.x=-15;a.u=-12
        for i in range(120):r.step()
        self.assertLess(a.distance,6.4);self.assertEqual(a.hp,120);self.assertEqual(r.phase,'fight')
        self.assertTrue(r.state()['vitality'])
    def test_time(self):
        r,a,b=self.arena()
        a.x=-5;a.hp=100;b.hp=90;r.remaining=1;r.step()
        self.assertEqual((r.winner,r.event),(1,'time'))
    def test_draw(self):
        r,a,b=self.arena();r.remaining=1;r.step()
        self.assertEqual((r.winner,a.wins,b.wins),(0,0,0))
    def test_all_weapons(self):
        for style,key in enumerate(WEAPONS):
            r,a,b=self.arena();a.look=style+4
            a.accept({'move':'weapon','focus':99,'damage':999},0);r.step()
            self.assertEqual((a.action,a.focus,b.hp),('idle',25,120))
            a.focus=50;a.accept({'move':'weapon'},1)
            for i in range(MOVES[key][0]-1):r.step()
            self.assertEqual((a.action,a.focus,b.hp),(key,0,120))
            r.step();self.assertEqual(b.hp,120-POWER[key]);self.assertEqual(b.focus,33)
            self.assertEqual(r.state()['players'][1]['hp'],b.hp)
    def test_ko_reset(self):
        r,a,b=self.arena();b.hp=7;a.accept({'move':'jab'},0)
        for i in range(8):r.step()
        self.assertEqual((r.phase,r.event,r.winner,b.action,a.focus),('intermission','ko',1,'down',39))
        for i in range(r.pause):r.step()
        self.assertEqual((r.phase,a.wins,a.hp,b.hp,a.focus),('countdown',1,120,120,25))
    def test_rematch(self):
        r,a,b=self.arena();a.wins=2;b.hp=1;a.accept({'move':'jab'},0)
        for i in range(248):r.step()
        self.assertEqual(r.phase,'results');r.request(1);self.assertEqual(r.phase,'results')
        r.request(2);self.assertEqual((r.phase,a.wins,b.hp),('countdown',0,120))
    def test_guard(self):
        r,a,b=self.arena();a.accept({'move':'jab'},0);b.accept({'move':'guard'},0)
        for i in range(8):r.step()
        self.assertEqual((a.hp,b.hp,r.event),(107,120,'reverse'))
    def test_combo(self):
        r,a,b=self.arena()
        for key in ['jab','jab','kick']:
            a.accept({'move':key,'x':.1},r.tick)
            for i in range(16):r.step()
        self.assertEqual(b.hp,120-7-9-21)
    def test_ai_match(self):
        for i in range(4):
            r,a,b=self.arena();a.bot=b.bot=True;a.look=i;b.look=(i+1)%4;r.difficulty='hard'
            for frame in range(60*340):
                r.step()
                self.assertTrue(0<=a.hp<=120 and 0<=b.hp<=120 and a.distance<=6.4 and b.distance<=6.4)
                if r.phase=='results':break
            self.assertEqual(r.phase,'results')
    def test_root_curves(self):
        from root_motion import LUNGES
        for style,key in enumerate(WEAPONS):
            r,a,b=self.arena();a.x=-2.3;b.x=2.3;a.look=style;a.focus=50
            a.accept({'move':'weapon'},0);start=a.x
            for step,delta in enumerate(LUNGES[key]):
                old=a.x;r.step()
                self.assertAlmostEqual(a.x-old,delta,places=5)
                self.assertEqual(b.hp,120)
            self.assertGreater(a.x-start,.3)
            self.assertEqual(a.focus,0)
    def test_timeout_tie_replays(self):
        r,a,b=self.arena();r.remaining=1;r.step()
        self.assertEqual(r.winner,0)
        for i in range(r.pause):r.step()
        self.assertEqual((a.wins,b.wins,r.phase),(0,0,'countdown'))
    def test_weapon_in_air(self):
        r,a,b=self.arena();a.focus=100;a.y=.5;a.vy=4;a.accept({'move':'weapon'},0)
        r.step();self.assertEqual(a.focus,100);self.assertNotIn(a.action,WEAPONS)
