namespace Overlook {
    public static class Roster {
        public static readonly string[] Names={"Ronin","Ronin","Ronin","Ronin"};
        public static readonly string[] Disciplines={"Katana","Tanto","Kunai","Naginata"};
        public static readonly string[] VoiceKeys={"Tide","Ember","Rook","Vale"};
        public static readonly string[] Skins={"Katana","Tanto","Kunai","Naginata","Katana adept","Tanto adept","Kunai adept","Naginata adept","Katana master","Tanto master","Kunai master","Naginata master"};
        public static readonly string[] Styles={"KATANA CUT","TANTO LUNGE","KUNAI STRIKE","NAGINATA ARC"};
        public static int RankBonus(int id)=>id<0 || id>=12?0:2*(id/4);
        public static string Label(int id)=>Names[id%4]+" — "+Skins[id];
        public static string Resource(int id)=>"Ronin";
        public static bool Unlocked(int id,int completed){
            if(id<0 || id>=12)return false;
            if(id>=8)return completed>=4;
            if(id>=4)return completed>=id-3;
            return id<2 || completed>=id;
        }
        public static string Requirement(int id)=>"Chapter "+(id>=8?4:id>=4?id-3:id)+" or "+(5*(id>=8?4:id>=4?id-3:id))+" seals";
        public static int Next(int id,int completed){
            do{id=(id+1)%12;}while(!Unlocked(id,completed));
            return id;
        }
        public static readonly string[] Dialogue={
            "Huh. Nice try. Don't try again.","You left the edge wide open.",
            "That was your plan?","Come on, give me a real fight.",
            "Watch your feet, kid.","Same mistake. Twice.",
            "I saw that coming.","The blade remembers. So do I."};
    }
}
