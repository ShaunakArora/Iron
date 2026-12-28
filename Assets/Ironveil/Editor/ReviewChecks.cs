using UnityEditor;
using UnityEngine;
namespace Overlook {
    public static class ReviewChecks {
        [MenuItem("Ironveil/Test courier checkpoints")]
        public static void Run(){
            Vector3 gate=Vector3.zero;
            if(!RoofDuel.GateReached(new Vector3(-3,0,0),new Vector3(3,0,0),gate))throw new System.Exception("Fast crossing missed");
            if(RoofDuel.GateReached(new Vector3(-3,0,3),new Vector3(3,0,3),gate))throw new System.Exception("Distant crossing accepted");
            if(!RoofDuel.GateReached(new Vector3(0,0,2),new Vector3(0,0,2),gate))throw new System.Exception("Stationary player inside gate missed");
            if(RoofDuel.GateReached(new Vector3(0,0,3),new Vector3(0,0,3),gate))throw new System.Exception("Stationary player outside gate accepted");
            Debug.Log("Courier checkpoint: 4 tests passed. No scene or save changes.");
        }
    }
}
