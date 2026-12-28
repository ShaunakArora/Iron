namespace Overlook {
    public static class ArenaRules {
        public static int Damage(string id){
            if(id=="throw")return 19;
            if(id=="reverse")return 13;
            var m=FieldRules.Get(id);return m.key==id?m.versusDamage:0;
        }
        public static float Reach(string id){
            if(id=="grab")return 1.66f;
            var m=FieldRules.Get(id);return m.key==id?m.versusReach:0;
        }
        static readonly float[] tidecut={0.0f,0.0f,0.0f,0.0f,0.0f,0.0f,0.0f,0.0f,0.0f,0.0f,0.0f,0.1105f,0.1154805f,0.1007383f,0.0712539f,0.0270273f};
        static readonly float[] emberrush={0.0f,0.0f,0.0f,0.0f,0.0f,0.0f,0.0736667f,0.1473333f,0.1473333f,0.1133333f,0.0453333f};
        static readonly float[] rookfall={0.0f,0.0f,0.0f,0.0f,0.0f,0.0f,0.0f,0.0f,0.0f,0.0f,0.0f,0.0f,0.0f,0.0037188f,0.0472813f,0.0536563f,0.0568437f,0.0568438f,0.0536562f,0.0472812f,0.0377187f,0.0249688f,0.0090312f};
        static readonly float[] valearc={0.0f,0.0f,0.0f,0.0f,0.0f,0.0f,0.0f,0.0f,0.0f,0.1316385f,0.144723f,0.132828f,0.0971429f,0.0376676f};
        public static float Step(string id,int remaining){
            float[] values;
            switch(id){
                case "tidecut":values=tidecut;break;
                case "emberrush":values=emberrush;break;
                case "rookfall":values=rookfall;break;
                case "valearc":values=valearc;break;
                default:return 0;
            }
            return remaining<1 || remaining>values.Length?0:values[values.Length-remaining];
        }
    }
}
