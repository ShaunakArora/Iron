using System;

namespace Overlook {
    // Local campaign timing only. The multiplayer server still owns every duel.
    public static class FieldRules {
        [Serializable] public struct Strike {
            public string key;
            public int damage,startup,active,recovery,hitstun,blockstun;
            public float reach;
            public int versusDamage;
            public float versusReach;
            public int contact=>startup;
            public int length=>startup+active+recovery;
        }
        static StrikeBook loaded;
        public static Strike[] Arsenal {
            get {
                if(!loaded){
                    var book=UnityEngine.Resources.Load<StrikeBook>("StrikeBook");
                    if(!book)throw new InvalidOperationException("Restore Resources/StrikeBook.asset.");
                    if(!book.Check(out string error))throw new InvalidOperationException(error);
                    loaded=book;
                }
                return loaded.moves;
            }
        }
        static readonly string[] Signatures={"backkick","uppercut","knee","sidekick"};
        public static Strike Get(string key){
            foreach(var strike in Arsenal)if(strike.key==key)return strike;
            return Arsenal[0];
        }
        public static Strike Select(string input,int combo,bool air,int look,bool counter){
            if(counter && input=="jab" && !air)return Get("riposte");
            if(input=="jab")return Get(air?"airjab":combo>=2?"hook":combo==1?"cross":"jab");
            if(input=="kick")return Get(air?"airkick":combo>=2?"finish":combo==1?"sweep":"kick");
            if(input=="special")return Get(air?"airkick":Signatures[look%4]);
            return Get("jab");
        }
        public static int Damage(int baseDamage,bool guarded,bool dodged){
            return dodged?0:guarded?Math.Max(1,baseDamage/5):baseDamage;
        }
        public static int EnemyHealth(int index)=>58+index*18;
        public static int EnemyDamage(int index,bool heavy)=> (heavy?14:8)+index*3;
        public static float TellTime(int index)=>Math.Max(.60f,.72f-index*.06f);
        public static int WinMask(int before,int index)=>before|(1<<index);
    }
}
