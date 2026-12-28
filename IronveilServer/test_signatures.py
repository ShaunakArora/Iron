import unittest
from duel import Room,Player,MOVES,SIGNATURES

class Signatures(unittest.TestCase):
    def make(self,look=0):
        r=Room('ABCDE',seed=5);a=Player(1,'A');b=Player(2,'B');a.look=look
        r.join(a);r.join(b);r.start()
        for _ in range(144):r.step()
        a.x,b.x=-.65,.65
        return r,a,b
    def test_each_style_and_skin(self):
        for look in range(12):
            with self.subTest(look=look):
                r,a,b=self.make(look);a.accept({'move':'special'},r.tick)
                for _ in range(MOVES[SIGNATURES[look%4]][0]+1):r.step()
                self.assertEqual(r.event,SIGNATURES[look%4]);self.assertGreater(b.balance,0)
    def test_whiff(self):
        r,a,b=self.make(0);a.x,b.x=-3,3
        a.accept({'move':'special'},r.tick)
        for _ in range(20):r.step()
        self.assertEqual(b.balance,0)
    def test_air_style_uses_flying_kick(self):
        r,a,b=self.make(1);a.accept({'jump':True,'move':'special'},r.tick)
        for _ in range(11):r.step()
        self.assertEqual(r.event,'airkick');self.assertTrue(a.air_used)
    def test_reversal_still_works(self):
        r,a,b=self.make(2);a.accept({'move':'special'},r.tick)
        for _ in range(5):r.step()
        b.accept({'move':'guard'},r.tick)
        for _ in range(8):r.step()
        self.assertEqual(r.event,'reverse');self.assertGreater(a.balance,0)
