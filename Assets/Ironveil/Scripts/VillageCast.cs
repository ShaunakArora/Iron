using UnityEngine;
namespace Overlook {
    [DisallowMultipleComponent]
    public sealed class VillageCast : MonoBehaviour {
        public Transform[] residents, herbs, standards, riverLights;
        public Transform courseGate;
        [Header("Optional authored flight paths")]
        public Transform[] birds = new Transform[0];
        public Transform Resident(string key){
            foreach(var actor in residents)if(actor && actor.name==key)return actor;
            return null;
        }
        public bool Valid(){
            return Complete(residents,13) && Complete(herbs,3) && Complete(standards,3) &&
                Complete(riverLights,12) && courseGate;
        }
        static bool Complete(Transform[] list,int count){
            if(list==null || list.Length!=count)return false;
            foreach(var element in list)if(!element)return false;
            return true;
        }
    }
}
