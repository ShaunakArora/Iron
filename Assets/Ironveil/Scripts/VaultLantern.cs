using UnityEngine;
namespace Overlook {
    [DisallowMultipleComponent]
    public sealed class VaultLantern : MonoBehaviour {
        [Range(.4f,2)] public float triggerDistance=1.48f;
        [Range(4,15)] public float impulse=10;
        public bool Spent {get; private set;}
        public bool Near(Vector2 point){
            Vector3 p=transform.position;
            return !Spent && isActiveAndEnabled && (point-new Vector2(p.x,p.z)).sqrMagnitude<=triggerDistance*triggerDistance;
        }
        public void Use(){Spent=true;gameObject.SetActive(false);}
        public void Restore(){Spent=false;gameObject.SetActive(true);}
    }
}
