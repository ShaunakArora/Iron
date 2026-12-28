using UnityEngine;

namespace Overlook {
    public sealed partial class RoofDuel {
        const int PotterSite=0,RunnerSite=1,BoatSite=2,KeeperSite=3,BellSite=4;
        const int Testimonies=(1<<PotterSite)|(1<<BoatSite)|(1<<KeeperSite);
        const string FerryKey="ote.reed.";
        static readonly string[] ResidentNames={"Hui","Jun","Bo","Mei"};
        static readonly string[] Trades={"KILN WORKER","COURIER","BOATMAN","REGISTER KEEPER"};
        static readonly string[] Icons={"Reed","Oar","Flame"};
        static readonly Vector3 BellPlace=new Vector3(54,0,29);

        static readonly Vector3[] Stops={new Vector3(0,0,-17),new Vector3(51,0,-10),new Vector3(54,0,25)};
        static readonly string[] StopLabels={"School gate","Market","Ferry bell"};
        static Vector3 Bank(float x,float z)=>new Vector3(x,0,z);
        sealed class Resident {
            public Boxer body;
            public Vector3 pos,facing=Vector3.back;
            public Vector3[] path;
            public int step;
            public float rest;
            public bool visible;
            public Resident(int id,Transform root,SkyDeck deck,ValleyMesh mesh,params Vector3[] loop){
                path=loop;path[0]=FlatPoint(deck.Cast.residents[id+1],path[0]);pos=path[0];step=1;rest=id*.77f;
                body=new Boxer(deck,root,1,id,true,false,ResidentNames[id]){Landscape=mesh};body.root.name=ResidentNames[id];
                body.root.gameObject.SetActive(false);
            }
            public void Animate(Vector3 player,float dt,ValleyMesh mesh,bool talking=false,float hour=12){
                float dist=(pos-player).sqrMagnitude;
                bool show=dist<38*38;
                if(!show && visible)body.root.gameObject.SetActive(false);
                Vector3 motion=Vector3.zero;
                if(talking || dist<3.7f*3.7f){
                    if(dist>.01f)facing=(player-pos).normalized;
                }else if(hour<6 || hour>=20){
                    // After dusk return along the same verified loop instead of teleporting.
                    if(step==0 && (pos-path[0]).sqrMagnitude<.01f)rest=1;
                    else rest=Mathf.Min(rest,.2f);
                    if((pos-path[0]).sqrMagnitude>.01f){
                        Vector3 old=pos;pos=Vector3.MoveTowards(pos,path[step],dt*.83f);
                        motion=(pos-old)/Mathf.Max(.001f,dt);if(motion.sqrMagnitude>.001f)facing=motion.normalized;
                        if((pos-path[step]).sqrMagnitude<.001f)step=(step+1)%path.Length;
                    }
                }
                else if(rest>0)rest-=dt;
                else{
                    Vector3 old=pos;
                    pos=Vector3.MoveTowards(pos,path[step],dt*(hour>=12 && hour<14? .68f:1.16f));
                    motion=(pos-old)/Mathf.Max(.0001f,dt);
                    if(motion.sqrMagnitude>.001f)facing=motion.normalized;
                    if((pos-path[step]).sqrMagnitude<.0001f){
                        step=(step+1)%path.Length;rest=(hour>=12 && hour<14?7f:2.75f)+step*.47f;
                    }
                }
                if(show){
                    if(!visible)body.root.gameObject.SetActive(true);
                    body.Set(new Fighter{action="idle",x=pos.x,z=pos.z,fx=facing.x,fz=facing.z,mx=motion.x,mz=motion.z},!visible || talking);
                    body.GroundLevel=mesh.Ground(pos.x,pos.z);
                    if(!visible || talking)body.root.position=mesh.At(pos);
                    body.UpdatePose(dt,145,false,Vector3.zero,true);
                }
                visible=show;
            }
        }
        Transform ferryStage,lanterns,gateMarker,token;
        Resident[] people;
        AudioSource bankAudio;
        int ferryDialog=-1,witnesses,recordChoice,knownStops,pinSite=-1;
        bool autoRun,followFerry,wearSeal,chooseRecord,riverSound;
        string response="",puzzleFeedback="";
        readonly int[] keysEntered={-1,-1,-1};
        int keyCount;
        void BuildFerry(){
            ferryPaths=new FerryPaths(solid,MasterSite);
            ferryStage=SkyDeck.Pivot(village,"Reed Ferry",Vector3.zero);
            people=new[]{
                new Resident(0,ferryStage,deck,valley,Bank(68,26),Bank(65,26),Bank(65,23),Bank(69,23),Bank(69,26)),
                new Resident(1,ferryStage,deck,valley,Bank(5,-12),Bank(7,-12),Bank(7,-15),Bank(6,-15),Bank(6,-12)),
                new Resident(2,ferryStage,deck,valley,Bank(48,8),Bank(48,15),Bank(50,15),Bank(50,8)),
                new Resident(3,ferryStage,deck,valley,Bank(57,-8),Bank(62,-8),Bank(62,-11),Bank(57,-11))
            };
            lanterns=SkyDeck.Pivot(ferryStage,"The twelve households",Vector3.zero);
            foreach(var t in deck.Cast.riverLights)t.SetParent(lanterns,true);
            gateMarker=deck.Cast.courseGate;gateMarker.SetParent(ferryStage,true);
            gateMarker.gameObject.SetActive(false);
            bankAudio=ferryStage.gameObject.AddComponent<AudioSource>();
            bankAudio.playOnAwake=false;bankAudio.loop=true;bankAudio.spatialBlend=0;
            bankAudio.clip=Resources.Load<AudioClip>("ReedBank");
        }
        void EnterFerry(){
            witnesses=PlayerPrefs.GetInt(FerryKey+"voices",0)&Testimonies;
            recordChoice=Mathf.Clamp(PlayerPrefs.GetInt(FerryKey+"record",0),0,2);
            knownStops=PlayerPrefs.GetInt(FerryKey+"stops",1)|1;
            wearSeal=PlayerPrefs.GetInt(FerryKey+"wear",1)==1;
            riverSound=PlayerPrefs.GetInt(FerryKey+"water",1)==1;
            courseBest=PlayerPrefs.GetFloat(FerryKey+"time",0);
            followFerry=PlayerPrefs.GetInt(FerryKey+"track",0)==1;
            ferryStage.gameObject.SetActive(true);ferryDialog=-1;nearSite=-1;
            racing=false;gateMarker.gameObject.SetActive(false);
            if(bankAudio.clip && riverSound){bankAudio.volume=0;bankAudio.Play();}
            guideAt=0;ApplySeal();
        }
        void LeaveFerry(){
            ferryDialog=-1;racing=false;autoRun=false;pinSite=-1;
            if(gateMarker)gateMarker.gameObject.SetActive(false);
            if(bankAudio)bankAudio.Stop();
            if(token){Destroy(token.gameObject);token=null;}
        }
        void ReleaseFerry(){
            if(people!=null)foreach(var p in people)p.body.Release();
        }
        void ApplySeal(){
            lanterns.gameObject.SetActive(recordChoice!=0);
            if(recordChoice==0)return;
            if(!riverSeal)return;
            if(!token)token=Instantiate(riverSeal,explorer.HipsBone,false).transform;
            token.gameObject.SetActive(wearSeal);
        }
        void StoreFerry(){
            PlayerPrefs.SetInt(FerryKey+"voices",witnesses);
            PlayerPrefs.SetInt(FerryKey+"record",recordChoice);
            PlayerPrefs.SetInt(FerryKey+"stops",knownStops);
            PlayerPrefs.SetInt(FerryKey+"wear",wearSeal?1:0);
            PlayerPrefs.SetInt(FerryKey+"water",riverSound?1:0);
            PlayerPrefs.SetInt(FerryKey+"track",followFerry?1:0);
            PlayerPrefs.Save();
        }
        void FerryTick(float dt){
            valley.Near(walkPos);
            if(riverSound && bankAudio)bankAudio.volume=Mathf.MoveTowards(bankAudio.volume,
                Mathf.Lerp(1,.21f,Mathf.Clamp01(Mathf.Abs(walkPos.x-37)/37)),dt);
            for(int i=0;i<people.Length;i++)people[i].Animate(walkPos,dt,valley,false,valleyHour);
            if(recordChoice!=0)for(int i=0;i<lanterns.childCount;i++){
                float phase=Time.time*1.46f+i*1.5f;
                lanterns.GetChild(i).localPosition=new Vector3(44.65f+.44f*Mathf.Sin(.46f*phase),-.90f+.043f*Mathf.Sin(phase),-8+i*2.78f);
            }
            for(int i=1;i<Stops.Length;i++){
                if((knownStops&(1<<i))!=0 || (walkPos-Stops[i]).sqrMagnitude>36)continue;
                knownStops|=1<<i;StoreFerry();
                if(!racing)Notice(StopLabels[i]+" discovered. Travel here from the map.",3.5f);
            }
            if(racing){nearSite=-1;CourseTick();return;}
            if(walkPos.x>28 && walkPos.x<46){nearSite=-1;return;}
            for(int i=0;i<=BellSite;i++)if((walkPos-SitePoint(i)).sqrMagnitude<2.94f*2.94f){nearSite=9+i;break;}
        }
        void Notice(string text,float duration){
            issue="";worldNotice=text;noticeUntil=Time.unscaledTime+duration;
        }
        Vector3 SitePoint(int id)=>id==BellSite?BellPlace:people[id].pos;
        string FerryLabel(int id)=>id==BellSite?"Examine the ferry bell":id==RunnerSite?"Jun   ·   Courier run":"Talk to "+ResidentNames[id];
        int WitnessCount=>((witnesses&1)>0?1:0)+((witnesses&4)>0?1:0)+((witnesses&8)>0?1:0);
        string Tale(int id){
            if(recordChoice!=0 && id!=RunnerSite){
                if(id==PotterSite)return recordChoice==1?"I wrote Shen on the first bowl out of the kiln. My grandmother would have wanted to hold it.":"Every bowl leaves here with a reed and an oar under the glaze. A potter knows where to look.";
                if(id==KeeperSite)return recordChoice==1?"A girl came in to copy Shen’s name. She asked for a second sheet to take home.":"A potter brought in a bowl with the guild mark. She traced the two signs side by side until she could copy them from memory.";
                if(id==BoatSite)return recordChoice==1?"I kept the last light beside the jetty until sunrise. Now I know whose name to say when I let it go.":"At sunrise we set the last light loose. One of the children asked who rowed the boat. I said, our neighbours.";
                return recordChoice==1?"The register names Shen, the potter who rowed the last boat. Twelve lamps float by the quay.":"The register carries the mark of the potters’ guild. Twelve lamps float by the quay.";
            }
            switch(id){
                case PotterSite:return "My family fired the bell tiles. We painted the FLAME last, after the OAR. Beneath this one, see the thumbprint? Our oldest bowl bears the same mark.";
                case BoatSite:return "My grandfather taught me to start a crossing with a REED in the water. If it drifts toward the kiln, it’s safe to row. The REED comes first.";
                case KeeperSite:return "Twelve families crossed during the flood. This register names only eleven. The potter who rowed the last boat scratched out her name. The OAR belongs between the REED and the FLAME.";
                case RunnerSite:return "I carry letters between the school and the kilns. Race my route across both bridges. Pass every gold gate in order, then come back to this road. Your best time stays on this device.";
                default:return witnesses==Testimonies?"The bronze plate has three loose tiles. Press them in the order you learned on the river.":"A thumbprint seals the bell. Collect the accounts of Mei, Bo and Hui to open the plate.";
            }
        }
        void OpenFerry(int id){
            if(worldY>.05f){Notice("Land before interacting.",2);return;}
            ferryDialog=id;response=Tale(id);keyCount=0;puzzleFeedback="";
            chooseRecord=false;worldVelocityReset();noticeUntil=0;issue="";worldTouch=Vector2.zero;
            if(id<4){
                people[id].Animate(walkPos,.016f,valley,true);
                explorer.root.gameObject.SetActive(false);
            }
            if(id==pinSite && id!=RunnerSite && id!=BellSite){
                pinSite=-1;
                if(recordChoice!=0)followFerry=false;
                StoreFerry();
            }
            if(id!=RunnerSite && recordChoice==0){
                if(id<BellSite)witnesses|=1<<id;
                StoreFerry();
            }
        }
        void DismissFerry(){
            explorer.root.gameObject.SetActive(true);ferryDialog=-1;WorldCamera(true);
        }
        void ChooseTile(int tile){
            if(keyCount>2 || chooseRecord || recordChoice!=0)return;
            for(int k=0;k<keyCount;k++)if(keysEntered[k]==tile)return;
            puzzleFeedback="";keysEntered[keyCount++]=tile;
            if(keyCount<3)return;
            if(keysEntered[0]==0 && keysEntered[1]==1 && keysEntered[2]==2){
                chooseRecord=true;Ring(.52f);
                response="Shen signed the underside. She hid her name to protect the families she ferried. Honour her by name or keep her secret with the guild mark. This choice is permanent on this device.";
            }else{
                puzzleFeedback="The latch slipped. Bo placed the reed first. Try again.";keyCount=0;
            }
        }
        void Inscribe(int choice){
            if(!chooseRecord || recordChoice!=0)return;
            recordChoice=choice;if(followFerry){followFerry=false;pinSite=-1;}StoreFerry();Unlock(10);
            ApplySeal();DismissFerry();Ring(.65f);CompleteMission("The twelfth name complete");
            Notice((choice==1?"Shen’s name returns to the register. Amber seal earned.":"The guild mark protects Shen’s name. Jade seal earned.")+" Twelve lights now float along the east bank. Toggle your seal on the map.",10);
        }
        void TalkCamera(float dt){
            if(!cam || ferryDialog<0 || ferryDialog>=4)return;
            Vector3 focus=people[ferryDialog].body.root.position+Vector3.up*1.44f;
            Vector3 direction=people[ferryDialog].facing;
            Vector3 across=Vector3.Cross(Vector3.up,direction);
            Vector3 goal=focus+direction*1.38f+across*.43f+Vector3.up*.21f;
            foreach(var box in solid){
                if(box.Contains(new Vector2(goal.x,goal.z))){
                    goal=focus+direction*.99f+Vector3.up*.17f;break;
                }
            }
            float t=1-Mathf.Exp(-10*dt);
            cam.transform.position=Vector3.Lerp(cam.transform.position,goal,t);
            var aim=Quaternion.LookRotation(focus-Vector3.up*.06f-cam.transform.position);
            cam.transform.rotation=Quaternion.Slerp(cam.transform.rotation,aim,t);
        }
    }
}
