using UnityEngine;

namespace Overlook {
    public sealed partial class RoofDuel {
        void PatrolJournal(float x,float y){
            Type(x,y+80,435,38,"THE BLACK REED",23,Lime,true);
            Paragraph(x,y+121,432,77,
                !patrolQuest?"Recover the deed from the three patrols.":
                patrolBits==7?"The stolen deed is safe. The Reed guardian crest is yours.":"Recover all three documents.",17,Paper);
            for(int i=0;i<3;i++){
                float top=y+204+i*58;
                if(PatrolWon(i)){
                    RectFill(x,top,436,50,Panel);
                    Type(x+13,top,403,50,PatrolPlaces[i]+"   ·   CLEARED",17,Lime,true);
                }else if(Button(x,top,436,50,PatrolPlaces[i]+"   ·   "+(i==0?"Scout":i==1?"Enforcer":"Captain"),trackedPatrol==i)){
                    TrackPatrol(i);return;
                }
            }
            if(patrolBits==7){
                if(Button(x,y+386,436,48,wearReed?"Hide guardian crest":"Wear guardian crest",wearReed)){
                    wearReed=!wearReed;StorePatrol();ApplyReedMedal();
                }
                if(Button(x,y+443,436,45,"Replay patrols")){
                    // Completion award and crest stay earned. Only the three local encounters reset.
                    ReplayPatrols();
                }
            }else{
                Type(x,y+385,432,27,"PROGRESS   ·   "+PatrolCount+" OF 3",16,Lime,true);
                
                if(Button(x,y+473,436,44,"Return to school route")){
                    FollowSchool();journal=false;SaveMissionSelection();
                }
            }
        }
        void ReplayPatrols(){
            patrolBits=0;StorePatrol();
            for(int i=0;i<3;i++){
                ResetOpponent(i);
                patrols[i].body.root.gameObject.SetActive(false);
                patrols[i].flag.gameObject.SetActive(false);
            }
            TrackPatrol(0);
        }
        void FieldBar(float x,float y,float w,int hp,int max,Color ink){
            RectFill(x,y,w,11,Panel);
            RectFill(x,y,w*Mathf.Clamp01((float)hp/max),11,ink);
        }
        void FieldHUD(){
            var rival=patrols[fieldEnemy];
            float bx=W-420;
            RectFill(24,22,396,105,Ink);RectFill(24,22,4,105,Blue);
            Type(39,27,365,33,Roster.Names[equipped%4].ToUpperInvariant()+"   ·   "+fieldHP+" HP",22,Paper,true);
            FieldBar(40,73,360,fieldHP,100,Blue);
            Type(40,89,360,29,fieldCombo==0?"":fieldCombo+" HIT CHAIN",15,Blue,true);
            RectFill(bx,22,396,105,Ink);RectFill(bx+392,22,4,105,Red);
            Type(bx+15,27,365,33,PatrolNames[fieldEnemy].ToUpperInvariant(),21,Paper,true);
            FieldBar(bx+15,73,360,rival.health,FieldRules.EnemyHealth(fieldEnemy),Red);
            Type(bx+15,89,360,29,rival.health+" HP   ·   "+PatrolPlaces[fieldEnemy],15,Red,true);
            int answer=BreakForm(rival);
            if(Button(24,133,272,44,(touch?"":Bind(EdgeAction.Grab)+"   ·   ")+"Stance   "+FormName[fieldForm],answer==fieldForm))CycleForm();
            FieldBar(bx+15,136,360,rival.posture,100,Lime);
            Type(bx+15,149,360,25,"Break posture with "+FormName[answer],16,answer==fieldForm?Lime:Paper,true);
            if(rival.tell>0){
                RectFill(W*.5f-153,144,306,67,Ink);
                Center(W*.5f-148,148,296,36,"INCOMING STRIKE",21,Lime);
                FieldBar(W*.5f-136,192,272,Mathf.RoundToInt(rival.tell*100),Mathf.RoundToInt(FieldRules.TellTime(fieldEnemy)*100),Lime);
            }else if(fieldSuspended){
                RectFill(W*.5f-153,145,306,44,Ink);Center(W*.5f-148,147,296,40,"Focus the game to resume",18,Paper);
            }else if(fieldCounter>0 && Time.unscaledTime<fieldTextUntil-.68f){
                RectFill(W*.5f-153,145,306,44,Ink);Center(W*.5f-148,147,296,40,fieldText,18,Lime);
            }else if(fieldCounter>0){
                RectFill(W*.5f-153,145,306,44,Ink);Center(W*.5f-148,147,296,40,"Counter   ·   "+(touch?"Punch":Bind(EdgeAction.Punch)),18,Blue);
            }else if(Time.unscaledTime<fieldTextUntil){
                RectFill(W*.5f-153,145,306,44,Ink);Center(W*.5f-148,147,296,40,fieldText,18,Paper);
            }
            if(Button(W*.5f-103,28,206,43,"Main menu")){Switch(Page.Home);return;}
            if(touch){
                FieldTouchButtons();
            }
            string title=WeaponArt.Title(WeaponArt.Keys[equipped%4]);
            if(fieldFocus>=50){
                if(Button(W-284,H-282,264,48,(touch?"":Bind(EdgeAction.Weapon)+"   ·   ")+title+"   "+fieldFocus,true))QueueField("weapon");
            }else Center(W-284,H-282,264,48,title+"    "+fieldFocus+"   ·   50",16,Paper);
            if(!remedyUsed && remedies>0 && fieldHP<100){
                string text=touch?"Remedy ("+remedies+")":Bind(EdgeAction.Remedy)+"   ·   Remedy ("+remedies+")";
                var rect=RemedyRect();
                if(Button(rect.x,rect.y,rect.width,rect.height,text))UseRemedy();
            }
        }
    }
}
