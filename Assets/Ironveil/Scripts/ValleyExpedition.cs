using UnityEngine;
namespace Overlook {
    public sealed partial class RoofDuel {
        [Header("Four Paths world")]
        public Transform authoredLandscape,authoredCity,authoredArena;
        public Transform[] authoredHalls=new Transform[3], expeditionMarkers=new Transform[4];
        public Transform playerArrival,mentorAnchor;
        public Transform[] scrollAnchors=new Transform[4],trialAnchors=new Transform[4];
        public bool startInValley;
        static Vector3 FlatPoint(Transform point,Vector3 fallback)=>point?Bank(point.position.x,point.position.z):fallback;
        void ReadCoursePoints(){
            walkPos=FlatPoint(playerArrival,walkPos);MasterSite=FlatPoint(mentorAnchor,MasterSite);
            for(int i=0;i<4;i++){
                if(scrollAnchors!=null && i<scrollAnchors.Length)ScrollSites[i]=FlatPoint(scrollAnchors[i],ScrollSites[i]);
                if(trialAnchors!=null && i<trialAnchors.Length)TrialSites[i]=FlatPoint(trialAnchors[i],TrialSites[i]);
            }
        }
        public Texture2D valleyChart;
        static readonly string[] RidgeNames={"Ash Gate","Drum Peak","Last Beacon","Silk Rest"};
        static readonly string[] RidgeStories={
            "Beneath the ash, a potter scratched twelve tally marks. The river school was counting passengers before it ever counted victories.",
            "A hollow drum holds a strip of linen. Every student signed the promise to carry one neighbour down the hill.",
            "A signal mirror catches the sun. Lin used the light to draw guards uphill while the boat crossed underneath.",
            "A child's embroidered sash wraps the final post. Someone sewed the missing student's name into the hem."
        };
        static readonly Vector3[] RidgeDefaults={Bank(-126,-61),Bank(-109,83),Bank(146,80),Bank(144,-60)};
        public Vector3 RidgePoint(int i){
            if(expeditionMarkers!=null && i<expeditionMarkers.Length && expeditionMarkers[i]){
                var p=expeditionMarkers[i].position;return Bank(p.x,p.z);
            }
            return RidgeDefaults[i];
        }
        public string RidgeName(int i)=>RidgeNames[i];
        int ridgeMask;
        bool VisitedRidge(int i)=>(ridgeMask&(1<<i))!=0;
        void ExpeditionTick(){
            if(racing || carrying || FieldActive || indoor>=0)return;
            for(int i=0;i<4;i++){
                if((RidgePoint(i)-walkPos).sqrMagnitude>16)continue;
                if(journeyTarget==i+4){journeyTarget=-1;guideAt=0;}
                if(VisitedRidge(i))continue;
                ridgeMask|=1<<i;
                PlayerPrefs.SetInt(JourneyKey+"ridge",ridgeMask);
                int award=ridgeMask==15?18:8;
                coins=Mathf.Min(9999,coins+award);SaveSupplies();
                Notice(RidgeNames[i]+"   ·   +"+award+" coins\n"+RidgeStories[i],8);Ring(.55f);
            }
        }
    }
}
