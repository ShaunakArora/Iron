import unittest
from duel import Room, Player, HZ, RUN, RADIUS
import math

class Movement(unittest.TestCase):
    def setUp(self):
        self.room=Room('ABCDE',seed=9)
        self.a,self.b=Player(1,'A'),Player(2,'B')
        for p in (self.a,self.b):self.room.join(p)
        self.room.start()
        self.step(144)
        self.events=[]
    def step(self,count):
        for _ in range(count):
            last=self.room.event_no
            self.room.step()
            if self.room.event_no!=last and hasattr(self,'events'):self.events.append(self.room.event)
    def give(self,p,move='',**kw):p.accept(dict(move=move,**kw),self.room.tick)
    def near(self):self.a.x,self.b.x=-.84,.84
    def test_jump_steer_and_land(self):
        self.give(self.a,jump=True,x=1)
        self.step(15)
        self.assertGreater(self.a.y,1)
        self.give(self.a,z=1)
        self.step(11)
        self.assertGreater(self.a.z,.2)
        self.step(19)
        self.assertEqual(self.a.y,0)
        self.assertEqual(self.a.vy,0)
    def test_no_midair_double_jump(self):
        self.give(self.a,'jump')
        self.step(17)
        speed=self.a.vy
        self.give(self.a,'jump')
        self.step(1)
        self.assertLess(self.a.vy,speed)
        self.step(27)
        self.assertEqual(self.a.y,0)
    def test_aerial_kick(self):
        self.near()
        self.give(self.a,jump=True)
        self.step(12)
        self.give(self.a,'kick')
        self.step(10)
        self.assertIn('airkick',self.events)
        self.assertGreater(self.b.balance,0)
        self.assertTrue(self.a.air_used)
    def test_jump_and_jab_same_packet(self):
        self.near()
        self.give(self.a,'jab',jump=True)
        self.step(8)
        self.assertIn('airjab',self.events)
    def test_jump_escapes_grab(self):
        self.near()
        self.a.x=-.6
        self.give(self.a,jump=True)
        self.give(self.b,'grab')
        self.step(13)
        self.assertEqual(self.a.action,'idle')
        self.assertGreater(self.a.y,1)
        self.assertNotIn('grab',self.events)
    def test_jump_over_jab(self):
        self.near()
        self.give(self.a,jump=True)
        self.step(8)
        self.give(self.b,'jab')
        self.step(8)
        self.assertEqual(self.a.balance,0)
    def test_ledge_with_space(self):
        self.a.x=-RADIUS-.2
        self.step(1)
        self.give(self.a,jump=True)
        self.step(1)
        self.assertIn('save',self.events)
        self.assertEqual(self.a.y,0)
    def test_run_stops_near_edge(self):
        for _ in range(6):
            self.give(self.a,x=-1)
            self.step(15)
        self.assertTrue(self.a.rescue)
        self.assertAlmostEqual(self.a.distance,RADIUS-.08,places=4)
    def test_dash_can_fall(self):
        self.a.x=-RADIUS+.3
        self.give(self.a,'dash',x=-1)
        self.step(4)
        self.assertEqual(self.a.action,'hang')
    def test_steer_back_while_airborne(self):
        self.a.x=-RADIUS+.18
        self.give(self.a,jump=True,x=-1)
        self.step(6)
        self.assertGreater(self.a.distance,RADIUS)
        self.give(self.a,x=1)
        self.step(16)
        self.assertLess(self.a.distance,RADIUS)
        self.assertTrue(self.a.rescue)
    def test_movement_through_recovery(self):
        self.give(self.a,'kick',z=1)
        self.step(17)
        old=self.a.z
        self.give(self.a,z=1)
        self.step(5)
        self.assertEqual(self.a.action,'recover')
        self.assertGreater(self.a.z,old+.2)
    def test_turn_and_retarget(self):
        self.give(self.a,x=-1)
        self.step(6)
        self.assertLess(self.a.fx,0)
        self.give(self.a,'jab')
        self.step(1)
        self.assertGreater(self.a.fx,0)
    def test_normalized_diagonal(self):
        self.give(self.a,x=-1,z=1)
        self.step(11)
        self.assertAlmostEqual(math.hypot(self.a.mx,self.a.mz),RUN)
    def test_buffered_finishers(self):
        for gap in (6,10,15,20):
            for second,third,expected in (('jab','kick','finish'),('jab','jab','hook'),('kick',None,'sweep')):
                with self.subTest(gap=gap,finish=expected):
                    self.setUp()
                    self.near()
                    self.give(self.a,'jab')
                    self.step(gap)
                    self.give(self.a,second)
                    if third:
                        self.step(gap)
                        self.give(self.a,third)
                    self.step(45)
                    self.assertIn(expected,self.events)
                    self.assertEqual(self.a.combo,0)
    def test_expired_window(self):
        self.near()
        self.give(self.a,'jab')
        self.step(40)
        self.assertEqual(self.a.combo,0)
        self.assertEqual(self.a.window,0)
    def test_whiff_no_combo(self):
        self.give(self.a,'jab')
        self.step(9)
        self.assertEqual(self.a.combo,0)
        self.assertFalse(self.events)
    def test_client_cannot_send_specials(self):
        self.near()
        self.give(self.a,'finish',combo=2,y=100)
        self.step(15)
        self.assertEqual(self.a.action,'idle')
        self.assertEqual(self.a.y,0)
        self.assertEqual(self.b.balance,0)
    def test_bot_incoming_telegraph(self):
        r=Room('BOT',seed=2)
        r.join(Player(1,'A'))
        r.local('bot','easy')
        for _ in range(380):
            r.step()
            if r.players[-1].bot_commit:break
        self.assertTrue(r.players[-1].bot_commit)
        self.assertGreaterEqual(r.players[-1].bot_wait,13)
    def test_valid_difficulties(self):
        for choice in ('easy','normal','hard','bad-value'):
            r=Room('BOT')
            r.join(Player(1,'A'))
            r.local('bot',choice)
            self.assertEqual(r.state()['difficulty'],'easy' if choice=='bad-value' else choice)

if __name__=='__main__':unittest.main()
