using UnityEngine;
namespace Overlook {
    public sealed class WorldDoor : MonoBehaviour {
        public string displayName="Wayfarer's house";
        public Vector3 entranceOffset=new Vector3(0,0,-4.4f);
        public GameObject interior;
        public Vector3 Entrance=>transform.TransformPoint(entranceOffset);
        void OnDrawGizmosSelected(){Gizmos.color=Color.green;Gizmos.DrawWireSphere(Entrance,.45f);}
    }
}
