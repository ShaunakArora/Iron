using UnityEngine;

namespace Overlook {
    public sealed partial class RoofDuel {
        const string SupplyKey="ote.supplies.";
        Vector3 TraderSite=Bank(-11,-13);
        readonly Vector3[] HerbSites={Bank(0,33),Bank(-32,35),Bank(82,-23)};
        static readonly string[] HerbNames={"Moon mint","Silver root","Redleaf"};
        static readonly string[] HerbPlaces={"Northern trail","West ridge","East ridge"};
        Transform supplyStage;
        readonly Transform[] herbModels=new Transform[3];
        Boxer trader;
        bool supplyShop,supplyQuest,supplyDone,remedyUsed;
        int herbBits,coins,remedies,supplyTracked=-1,nearSupply=-1,paidPatrols;
        int HerbCount=>((herbBits&1)!=0?1:0)+((herbBits&2)!=0?1:0)+((herbBits&4)!=0?1:0);
        bool HerbFound(int i)=>(herbBits&(1<<i))!=0;
        void BuildSupplies(){
            supplyStage=SkyDeck.Pivot(village,"Herb trader and gathering",Vector3.zero);
            trader=new Boxer(deck,supplyStage,1,0,true,false,"Yao"){Landscape=valley};
            trader.root.name="Apothecary Yao";
            trader.GroundLevel=Ground(TraderSite);
            trader.Set(new Fighter{x=TraderSite.x,z=TraderSite.z,fx=0,fz=1,action="idle"},true);
            trader.root.position=valley.At(TraderSite);
            for(int i=0;i<3;i++){
                var item=deck.Cast.herbs[i];HerbSites[i]=FlatPoint(item,HerbSites[i]);
                herbModels[i]=item;item.SetParent(supplyStage,true);
            }
            supplyStage.gameObject.SetActive(false);
        }
        void LoadSupplies(){
            herbBits=PlayerPrefs.GetInt(SupplyKey+"herbs")&7;
            coins=Mathf.Clamp(PlayerPrefs.GetInt(SupplyKey+"coins",6),0,9999);
            remedies=Mathf.Clamp(PlayerPrefs.GetInt(SupplyKey+"remedies",1),0,9);
            paidPatrols=PlayerPrefs.GetInt(SupplyKey+"paid")&7;
            supplyQuest=PlayerPrefs.GetInt(SupplyKey+"quest")==1;
            supplyDone=PlayerPrefs.GetInt(SupplyKey+"done")==1;
        }
        void SaveSupplies(){
            PlayerPrefs.SetInt(SupplyKey+"herbs",herbBits);PlayerPrefs.SetInt(SupplyKey+"coins",coins);
            PlayerPrefs.SetInt(SupplyKey+"remedies",remedies);PlayerPrefs.SetInt(SupplyKey+"paid",paidPatrols);
            PlayerPrefs.SetInt(SupplyKey+"quest",supplyQuest?1:0);PlayerPrefs.SetInt(SupplyKey+"done",supplyDone?1:0);PlayerPrefs.Save();
        }
        void EnterSupplies(){
            LoadSupplies();for(int i=0;i<3;i++)if(PatrolWon(i))PayPatrol(i);
            nearSupply=supplyTracked=-1;supplyShop=false;remedyUsed=false;
            if(supplyDone)Unlock(13);
            supplyStage.gameObject.SetActive(true);
            for(int i=0;i<3;i++)herbModels[i].gameObject.SetActive(!HerbFound(i));
        }
        void LeaveSupplies(){
            supplyShop=false;nearSupply=supplyTracked=-1;
            if(supplyStage)supplyStage.gameObject.SetActive(false);
        }
        void ReleaseSupplies(){if(trader!=null)trader.Release();}
        Vector3 SupplyPoint(int i)=>i==0?TraderSite:HerbSites[i-1];
        string SupplyName(int i)=>i==0?"Apothecary Yao":"Gather "+HerbNames[i-1];
        void SupplyTick(float dt){
            nearSupply=-1;
            if(!supplyStage || !supplyStage.gameObject.activeInHierarchy)return;
            float d=(walkPos-TraderSite).sqrMagnitude;
            bool show=d<35*35;
            if(trader.root.gameObject.activeSelf!=show)trader.root.gameObject.SetActive(show);
            if(show){
                var face=d>0.001f?(walkPos-TraderSite).normalized:Vector3.forward;
                trader.Set(new Fighter{x=TraderSite.x,z=TraderSite.z,fx=face.x,fz=face.z,action="idle"},false);
                trader.UpdatePose(dt,145,false,Vector3.zero,true);
            }
            if(FieldActive || racing || carrying || worldY>.05f)return;
            float best=2.45f*2.45f;
            for(int i=0;i<4;i++){
                if(i>0 && HerbFound(i-1))continue;
                float distance=(walkPos-SupplyPoint(i)).sqrMagnitude;
                if(distance<best){nearSupply=i;best=distance;}
            }
            if(nearSite>=0)nearSupply=-1;
        }
        void TrackSupply(int index){
            FollowSchool();
            if(index>0 && HerbFound(index-1))index=0;
            supplyTracked=index;guideAt=0;journal=false;SaveMissionSelection();
        }
        void InteractSupply(){
            if(nearSupply<0 || carrying || FieldActive || racing || worldY>.05f)return;
            if(nearSupply==0){
                worldVelocityReset();worldTouch=Vector2.zero;
                supplyShop=true;weatherPanel=false;noticeUntil=0;issue="";return;
            }
            int i=nearSupply-1;
            if(HerbFound(i))return;
            herbBits|=1<<i;herbModels[i].gameObject.SetActive(false);nearSupply=-1;
            if(supplyTracked==i+1){int next=0;while(next<3 && HerbFound(next))next++;supplyTracked=next==3?0:next+1;}
            guideAt=0;SaveSupplies();
            Notice(HerbNames[i]+" collected   ("+HerbCount+"/3)",3);
            if(bell)Ring(.14f);
        }
        void SupplyReward(){
            if(supplyDone || !supplyQuest || HerbCount!=3)return;
            supplyDone=true;coins=Mathf.Min(9999,coins+12);remedies=Mathf.Min(9,remedies+2);
            if(supplyTracked>=0)supplyTracked=-1;guideAt=0;SaveSupplies();Unlock(13);CompleteMission("Herb quest complete");
            Notice("Yao: These will help the village. Thank you.  +12 coins",5);if(bell)Ring(.38f);
        }
        void PayPatrol(int index){
            if((paidPatrols&(1<<index))!=0)return;
            paidPatrols|=1<<index;coins=Mathf.Min(9999,coins+5+index*2);SaveSupplies();
        }
        void UseRemedy(){
            if(!FieldActive || remedyUsed || remedies<=0 || fieldHP>=100)return;
            remedies--;remedyUsed=true;fieldHP=Mathf.Min(100,fieldHP+35);SaveSupplies();
            FieldCue("Recovered health");
        }
        void SupplyPanel(){
            float x=W*.5f-330,y=H*.5f-201;
            RectFill(0,0,W,H,Tint);
            RectFill(x,y,660,402,Ink);
            Type(x+24,y+12,466,50,"Apothecary Yao",27,Paper,true);
            if(Button(x+512,y+16,124,42,"Close")){supplyShop=false;return;}
            Type(x+24,y+74,612,36,coins+" coins   ·   "+remedies+" remedies",20,Lime,true);
            RectFill(x+24,y+124,612,82,Panel);
            Type(x+36,y+129,360,32,"Restorative remedy",20,Paper,true);
            Type(x+36,y+164,360,29,"Restore 35 HP once per field fight.",15,Grey);
            if(coins>=4 && remedies<9){
                if(Button(x+441,y+140,181,49,"Buy   ·   4 coins")){coins-=4;remedies++;SaveSupplies();}
            }else Center(x+420,y+140,208,49,remedies>=9?"Bag full":"Need 4 coins",16,Grey);
            Type(x+24,y+225,612,34,"Medicine for the valley",22,Paper,true);
            if(supplyDone)Type(x+24,y+281,612,38,"Completed",19,Blue,true);
            else if(!supplyQuest){
                Paragraph(x+24,y+259,612,49,"Yao needs three rare herbs for the village. Reward: 12 coins and two remedies.",17,Paper);
                if(Button(x+24,y+326,612,48,"Accept",true)){
                    supplyQuest=true;SaveSupplies();supplyShop=false;
                    int next=0;while(next<3 && HerbFound(next))next++;
                    TrackSupply(next==3?0:next+1);
                }
            }else{
                Type(x+24,y+265,612,38,HerbCount+"   ·   3 herbs gathered",19,Blue,true);
                if(HerbCount==3){
                    if(Button(x+24,y+326,612,48,"Deliver herbs",true)){SupplyReward();supplyShop=false;}
                }else if(Button(x+24,y+326,612,48,"Close"))supplyShop=false;
            }
        }
        void SupplyJournal(float x,float y){
            Type(x,y+80,435,38,"Supplies",23,Lime,true);
            Type(x,y+122,435,29,coins+" coins   ·   "+remedies+" remedies",18,Paper,true);
            Type(x,y+160,435,26,supplyDone?"Medicine for the valley   ·   Complete":"Medicine for the valley   ·   "+HerbCount+" of 3",16,Blue,true);
            for(int i=0;i<3;i++){
                float top=y+202+i*57;
                if(HerbFound(i)){RectFill(x,top,436,49,Panel);Type(x+13,top,405,49,HerbNames[i]+"   ·   Collected",17,Lime);}
                else if(Button(x,top,436,49,HerbNames[i]+"   ·   "+HerbPlaces[i],supplyTracked==i+1)){TrackSupply(i+1);return;}
            }
            if(Button(x,y+389,436,51,"Find Apothecary Yao",supplyTracked==0))TrackSupply(0);
        }
    }
}
