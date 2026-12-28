using UnityEngine;
namespace Overlook {
    public sealed partial class RoofDuel {
        static readonly Vector3[] Gates={
            Bank(19,-10),Bank(37,-10),Bank(51,-10),Bank(51,3),Bank(49,17),
            Bank(49,25),Bank(37,25),Bank(26,25),Bank(13,25),Bank(9,8),Bank(6,-10)
        };
        bool racing;
        Vector3 coursePrevious;
        int checkpoint;
        float courseBest,courseStart;
        static string Seconds(float t)=>t>0?t.ToString("0.00")+" s":"--";
        void BeginCourse(){
            if(carrying || racing || mounted)return;
            explorer.root.gameObject.SetActive(true);
            racing=true;checkpoint=0;ferryDialog=-1;noticeUntil=0;
            if(pinSite==RunnerSite){pinSite=-1;followFerry=false;StoreFerry();}
            // All runs start at the same location regardless of Jun's walk cycle.
            PlacePlayer(Bank(6,-10),90);
            courseStart=Time.unscaledTime+2.5f;
            coursePrevious=walkPos;guideAt=0;ShowGate();
        }
        void ShowGate(){
            Vector3 approach=Gates[checkpoint]-(checkpoint>0?Gates[checkpoint-1]:Gates[Gates.Length-1]);
            gateMarker.SetPositionAndRotation(valley.At(Gates[checkpoint]),Quaternion.LookRotation(approach));
            gateMarker.gameObject.SetActive(true);
        }
        void CourseTick(){
            float t=Time.unscaledTime-courseStart;
            Vector3 from=coursePrevious;coursePrevious=walkPos;
            if(t<0 || !GateReached(from,walkPos,Gates[checkpoint]))return;
            guideAt=0;
            if(++checkpoint<Gates.Length){
                if(bell)speaker.PlayOneShot(bell,.14f);
                ShowGate();return;
            }
            racing=false;gateMarker.gameObject.SetActive(false);
            bool best=courseBest<=0 || t<courseBest;
            if(best){courseBest=t;PlayerPrefs.SetFloat(FerryKey+"time",t);PlayerPrefs.Save();}
            Unlock(11);Ring(.45f);CompleteMission("Courier challenge complete");
            Notice((best?"Personal best!   ":"Delivered!   ")+Seconds(t)+"   ·   Best   "+Seconds(courseBest)+
                "\nTalk to Jun near the school gate to race again.",9);
        }
        public static bool GateReached(Vector3 from,Vector3 to,Vector3 gate){
            from.y=to.y=gate.y=0;var d=to-from;
            float t=d.sqrMagnitude<.0001f?0:Mathf.Clamp01(Vector3.Dot(gate-from,d)/d.sqrMagnitude);
            return (from+d*t-gate).sqrMagnitude<=2.1f*2.1f;
        }
        void CancelCourse(){
            racing=false;guideAt=0;gateMarker.gameObject.SetActive(false);
            Notice("Run ended. Your previous best is safe.",3);
        }
        void PlacePlayer(Vector3 at,float yaw){
            worldVelocityReset();worldTouch=Vector2.zero;nearSite=nearSupply=nearHall=-1;
            walkPos=at;worldYaw=yaw;tilt=12;guideAt=0;
            var forward=Quaternion.Euler(0,yaw,0)*Vector3.forward;
            explorer.Set(new Fighter{x=at.x,z=at.z,fx=forward.x,fz=forward.z,action="idle"},true);
            explorer.GroundLevel=Ground(at);explorer.root.position=valley.At(at);
            explorer.UpdatePose(.016f,145,false,Vector3.zero,true);WorldCamera(true);
        }
        void Travel(int slot){
            if(FieldActive || carrying || racing || mounted || (knownStops&(1<<slot))==0)return;
            journal=false;noticeUntil=0;
            PlacePlayer(Stops[slot],slot==1?90:0);
        }
        public static int WitnessStage(int pin,int known,int record){
            if(pin>=0 && (pin==RunnerSite || record!=0 || (pin==BellSite?known==Testimonies:(known&(1<<pin))==0)))return pin;
            if((known&8)==0)return KeeperSite;
            if((known&4)==0)return BoatSite;
            return (known&1)==0?PotterSite:BellSite;
        }
        int NextWitness()=>WitnessStage(pinSite,witnesses,recordChoice);
        FerryPaths ferryPaths;
        readonly System.Collections.Generic.List<Vector3> trailDots=new System.Collections.Generic.List<Vector3>(120);
        Vector3 lastEnd,guide;
        float guideAt;
        void RefreshGuide(){
            var mission=CurrentMission();
            Vector3 finish=mission.point;
            if(!mission.route){trailDots.Clear();guide=walkPos;guideAt=0;return;}
            if(Time.unscaledTime<guideAt && (lastEnd-finish).sqrMagnitude<.81f)return;
            if((walkPos-finish).sqrMagnitude<4){guide=finish;trailDots.Clear();guideAt=0;return;}
            lastEnd=finish;guideAt=Time.unscaledTime+.15f;
            guide=ferryPaths.Trace(walkPos,finish,trailDots);
        }
    }
}
