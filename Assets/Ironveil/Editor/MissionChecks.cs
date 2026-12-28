using UnityEditor;
using UnityEngine;

namespace Overlook {
    public static class MissionChecks {
        // Pure progression tests: safe in edit mode, no scene generation or save changes.
        [MenuItem("Ironveil/Test quest progression")]
        public static void Run(){
            int assertions=0;
            void Expect(int actual,int expected,string label){
                assertions++;
                if(actual!=expected)throw new System.InvalidOperationException(label+": expected "+expected+", got "+actual);
            }
            Expect(RoofDuel.SchoolStage(false,0,0),0,"Start at Ren");
            Expect(RoofDuel.SchoolStage(false,0,15),0,"Ren required even if explored first");
            for(int chapter=0;chapter<4;chapter++){
                int past=(1<<chapter)-1;
                Expect(RoofDuel.SchoolStage(true,chapter,past),1+chapter*2,"Find manuscript");
                Expect(RoofDuel.SchoolStage(true,chapter,past|(1<<chapter)),2+chapter*2,"Trial unlocked");
                Expect(RoofDuel.SchoolStage(true,chapter,15),2+chapter*2,"Future scrolls don't skip trials");
            }
            Expect(RoofDuel.SchoolStage(true,4,15),9,"Story complete");
            Expect(RoofDuel.WitnessStage(-1,0,0),3,"First witness");
            Expect(RoofDuel.WitnessStage(-1,8,0),2,"Second witness");
            Expect(RoofDuel.WitnessStage(-1,12,0),0,"Last witness");
            Expect(RoofDuel.WitnessStage(-1,13,0),4,"Bell unlocked");
            Expect(RoofDuel.WitnessStage(4,0,0),3,"Bell locked, guide to witness");
            Expect(RoofDuel.WitnessStage(2,4,0),3,"Completed witness does not trap route");
            Expect(RoofDuel.WitnessStage(1,13,0),1,"Explicit race selection");
            Expect(RoofDuel.WitnessStage(4,13,1),4,"Revisit solved bell");
            Debug.Log("Quest progression: "+assertions+" assertions passed. No saves modified.");
        }
    }
}
