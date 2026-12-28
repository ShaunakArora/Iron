using UnityEngine;
namespace Overlook {
    [DisallowMultipleComponent]
    public sealed class SceneBarrier:MonoBehaviour {
        public Vector2 halfExtents=new Vector2(.55f,.55f);
        public Rect BoundsXZ {
            get {
                var r=transform.TransformVector(Vector3.right*halfExtents.x);
                var f=transform.TransformVector(Vector3.forward*halfExtents.y);
                float x=Mathf.Abs(r.x)+Mathf.Abs(f.x),z=Mathf.Abs(r.z)+Mathf.Abs(f.z);
                return new Rect(transform.position.x-x,transform.position.z-z,x*2,z*2);
            }
        }
        void OnDrawGizmosSelected(){
            var rect=BoundsXZ;Gizmos.color=new Color(.3f,.94f,.8f);
            Gizmos.DrawWireCube(new Vector3(rect.center.x,transform.position.y+.75f,rect.center.y),new Vector3(rect.width,1.5f,rect.height));
        }
    }
}
