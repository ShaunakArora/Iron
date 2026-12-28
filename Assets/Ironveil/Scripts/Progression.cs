using UnityEngine;
namespace Overlook {
    public sealed partial class RoofDuel {
        enum Page { Home, Story, Online, Party, Locker, Awards, Practice, Settings, Controls, Credits }
        Page page;
        string mode="";
        int cleared,previousClears,chapter,equipped,browse,badges;
        int UnlockProgress=>Mathf.Max(cleared,previousClears);
        bool voiceOn,firstClear;
        string awarded="";
        static readonly string[] Chapters={"The first path","Across the sea","The broken school","The final manuscript"};
        static readonly int[] Heroes={0,0,0,0}, Rivals={1,2,3,0};
        static readonly string[] Before={"Ronin returns to the valley where his grandfather trained.","Ronin follows the second scroll across the valley.","Ronin discovers the truth about the patron.","Ronin brings the final manuscript to the hall."};
        static readonly string[] After={
            "The defeated guardian bows. He admits the league bought the first manuscript and hid the other pages. Master Ren asks you to search the riverside pavilion.",
            "The second guardian reveals that his teacher protected the school from the league. The third manuscript is hidden at the mountain shrine.",
            "The third guardian reveals the league's final secret: it wants to sell the school's legacy as a private fighting brand. Find the last scroll in the hall of lanterns.",
            "Ronin reads the deed aloud. The descendants of the ferry passengers stop the auction. At dawn Ronin and the villagers reopen the school. The first lesson begins with a cup of water."
        };
        static readonly string[] Prize={"First discipline rank","Second discipline rank","Third discipline rank","Master discipline ranks"};
        static readonly string[] Bio={"Ronin uses the katana for measured cuts and counterstrikes.","Ronin uses the tanto to close distance quickly.","Ronin uses the kunai for compact strikes.","Ronin uses the naginata to control longer distances."};
        static readonly string[] Badge={"First bell","Short circuit","Witness","Daybreak","Untouched","Second wind","Against the odds","Rivals","Keeper of the Four Paths","Steady hands","The twelfth name","Two bridges","Reed guardian","Valley herbalist","The sealed letter","Beyond the ridge","Student of Cloud Gate"};
        static readonly string[] Goals={"Complete chapter 1","Complete chapter 2","Complete chapter 3","Finish the story","Win a solo or online match 3-0","Time a perfect dodge","Win a solo match on Hard","Win an online match","Discover all four manuscripts","Carry Lin’s cup to the riverside pavilion","Restore the ferry record at the bell","Finish Jun’s courier route","Defeat all three Black Reed patrols","Deliver the three rare herbs to Yao","Deliver Nan’s sealed letter","Discover the hidden hermitage","Learn a temple technique"};
        readonly string[] friends={"Player 1","Player 2","Player 3","Player 4"};
        readonly int[] costumes={0,1,0,1},scores=new int[4];
        int count=2,left,right=1;
        bool tournament,finished;
        AudioSource lineSource;
        readonly AudioClip[] lines=new AudioClip[8];
        readonly byte[][] envelopes=new byte[8][];
        int speakerIndex=-1,clipIndex;
        string caption="";
        float lineTime;
        bool spoken;
        void LoadProfile(){
            LoadBindings();
            steadyView=PlayerPrefs.GetInt("ote.steady",0)==1;
            previousClears=Mathf.Clamp(PlayerPrefs.GetInt("ote.chapters"),0,4);
            cleared=Mathf.Clamp(PlayerPrefs.GetInt("ote.legacy.cleared"),0,4);
            chapter=Mathf.Min(cleared,3);
            badges=PlayerPrefs.GetInt("ote.badges");
            equipped=PlayerPrefs.GetInt("ote.outfit");
            if(!Roster.Unlocked(equipped,UnlockProgress))equipped=0;
            browse=costumes[0]=equipped;
            costumes[1]=(equipped%4==1?0:1);
            voiceOn=PlayerPrefs.GetInt("ote.voice",1)==1;
            lineSource=gameObject.AddComponent<AudioSource>();
            lineSource.playOnAwake=false;
            for(int i=0;i<8;i++){
                string key="Win"+Roster.VoiceKeys[0]+i%2;
                lines[i]=Resources.Load<AudioClip>(key);
                var lip=Resources.Load<TextAsset>(key+"Jaw");
                envelopes[i]=lip?lip.bytes:new byte[0];
            }
        }
        void SaveProfile(){
            PlayerPrefs.SetInt("ote.outfit",equipped);
            PlayerPrefs.SetInt("ote.chapters",Mathf.Max(cleared,previousClears));
            PlayerPrefs.SetInt("ote.legacy.cleared",cleared);
            PlayerPrefs.SetInt("ote.badges",badges);
            PlayerPrefs.SetInt("ote.voice",voiceOn?1:0);
            PlayerPrefs.Save();
        }
        void Unlock(int i){
            if((badges & (1<<i))!=0)return;
            badges|=1<<i;
            awarded+=(awarded==""?"":"   ·   ")+Badge[i];
            SaveProfile();
        }
        void Dress(int slot,int look){
            if(look<0 || look>=12 || avatars[slot].Look==look)return;
            avatars[slot].Retire();
            avatars[slot]=new Boxer(deck,transform,slot,look);
        }
        Hello BuildHello(string kind){
            mode=kind;
            var h=new Hello{mode=kind,difficulty=Levels[difficultyIndex],name=alias,room=kind=="join"?room.Trim():"",
                look=equipped,other=(equipped+1)%4,guest="Player 2"};
            if((kind=="join" || kind=="room" || kind=="quick") && h.difficulty=="champion")h.difficulty="hard";
            if(kind=="bot"){
                h.name="Ronin";h.other=rivalPick;h.coach=coachWanted;
            }
            if(kind=="story"){
                h.look=equipped;
                h.other=Rivals[chapter];h.name=Roster.Names[h.look%4];
            }
            if(kind=="party" || kind=="shared"){
                h.name=friends[left];h.guest=friends[right];
                h.look=costumes[left];h.other=costumes[right];
            }
            return h;
        }
        void StartParty(){
            for(int i=0;i<count;i++){
                friends[i]=friends[i].Trim();
                if(friends[i]=="")friends[i]="Player "+(i+1);
                scores[i]=0;
            }
            left=0;right=1;tournament=true;finished=false;
        }
        void AdvanceParty(){
            if(++right>=count){left++;right=left+1;}
            finished=right>=count;
        }
        string PartyLeaders(){
            int best=-1;string leaders="";
            for(int i=0;i<count;i++){
                if(scores[i]>best){best=scores[i];leaders=friends[i];}
                else if(scores[i]==best)leaders+=" + "+friends[i];
            }
            return leaders;
        }
        void EndMatch(Snapshot f){
            if(mode=="party"){
                scores[f.players[0].id==f.winner?left:right]++;
                AdvanceParty();return;
            }
            bool won=f.me==f.winner;
            firstClear=false;
            if(!won || mode=="shared" || f.coach)return;
            if(mode=="story"){
                firstClear=chapter==cleared;
                if(firstClear){cleared=chapter+1;pendingTrialVictory=true;SaveProfile();}
                Unlock(chapter);
            }
            if(f.target==3 && f.players[1-Mine].wins==0)Unlock(4);
            if(f.kind=="bot" && (f.difficulty=="hard" || f.difficulty=="champion"))Unlock(6);
            if(f.kind=="room")Unlock(7);
        }
        void OnPhase(Snapshot f){
            foreach(var a in avatars)a.StopVictory();
            speakerIndex=-1;caption="";lineSource.Stop();
            if(f.phase=="countdown" && f.round==1)awarded="";
            if(f.phase=="results")EndMatch(f);
            if(f.phase!="intermission" || f.winner==0)return;
            speakerIndex=f.players[0].id==f.winner?0:1;
            Fighter p=f.players[speakerIndex];
            clipIndex=p.wins==2?1:0;
            spoken=false;lineTime=Time.time+.77f;
        }
        void Celebrate(){
            if(speakerIndex<0)return;
            float elapsed=Time.time-lineTime;
            if(state==null && page==Page.Locker && elapsed>3.2f){
                StopPreview();ShowModel();return;
            }
            if(elapsed>=0 && !spoken){
                spoken=true;
                caption=Roster.Names[clipIndex/2]+"   ·   "+Roster.Dialogue[clipIndex];
                if(voiceOn && lines[clipIndex])lineSource.PlayOneShot(lines[clipIndex],.92f);
            }
            var env=envelopes[clipIndex];
            int sample=Mathf.FloorToInt(elapsed*30);
            float open=sample<0 || sample>=env.Length?0:env[sample]/255f;
            avatars[speakerIndex].Celebrate(elapsed+.34f,open);
        }
        void StopPreview(){
            speakerIndex=-1;lineSource.Stop();caption="";
        }
        void ShowModel(){
            playing=held=false;
            StopPreview();
            Dress(0,browse);avatars[0].DrawWeapon(false);avatars[0].ViewerFrame=null;
            avatars[0].Set(new Fighter{action="idle",x=0,z=0,fx=page==Page.Home?-.32f:0,fz=-1},true);
            avatars[1].root.gameObject.SetActive(false);
        }
        void Switch(Page dest){
            if(dest!=Page.Story)ExitWorld();
            Stage(dest==Page.Locker);ResetAtelier();avatars[0].ViewerFrame=null;
            StopPreview();issue="";rebinding=-1;bindReset=false;page=dest;
            if(Event.current!=null)GUI.FocusControl(null);
            if(dest==Page.Locker || dest==Page.Home){browse=equipped;ShowModel();}
            else {
                avatars[1].root.gameObject.SetActive(true);
                avatars[0].Set(new Fighter{action="idle",x=-2.6f,fx=1},true);
            }
        }
    }
}
