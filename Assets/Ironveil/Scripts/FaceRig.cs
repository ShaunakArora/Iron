using UnityEngine;
using System.IO;

namespace Overlook {
    // Each skull is independent from the outfit. Local vertices follow the head directly.
    sealed class FaceRig {
        readonly SkinnedMeshRenderer renderer;
        readonly float seed;
        float blinkAt,elapsed,jaw;
        public FaceRig(SkinnedMeshRenderer instance){
            renderer=instance;seed=Mathf.Abs(instance.transform.position.x)*.17f;blinkAt=1.4f+seed;
        }
        public void Draw(float dt,bool focused,bool hurt){
            if(!renderer.enabled || !renderer.sharedMesh || renderer.sharedMesh.blendShapeCount<3)return;
            elapsed+=dt;
            float age=elapsed-blinkAt;
            float lid=Mathf.Clamp01(1-Mathf.Abs(age-.09f)/.09f);
            if(age>.19f)blinkAt=elapsed+2.35f+1.8f*Mathf.PerlinNoise(elapsed,seed);
            renderer.SetBlendShapeWeight(1,hurt?85:lid*100);
            float desired=hurt?100:focused?62:13+12*Mathf.Sin(elapsed*2.2f+seed);
            renderer.SetBlendShapeWeight(2,Mathf.Lerp(renderer.GetBlendShapeWeight(2),desired,1-Mathf.Exp(-dt*14)));
            jaw=Mathf.MoveTowards(jaw,0,dt*4);
            renderer.SetBlendShapeWeight(0,(hurt ? .43f:jaw)*100);
        }
        public void Speak(float value){
            jaw=Mathf.Clamp01(value);
            if(renderer.enabled && renderer.sharedMesh && renderer.sharedMesh.blendShapeCount>=1)renderer.SetBlendShapeWeight(0,100*jaw);
        }
        public void Hide(){renderer.enabled=false;}
    }
}
