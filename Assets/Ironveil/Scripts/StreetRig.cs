using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace Overlook {
    // The source generator and the runtime share this rest skeleton.
    // Positive Z is forward. Left/right here refer to the sign of local X.
    public sealed class StreetRig {
        static readonly int[] Parent={-1,0,1,1,3,0,5,6,1,8,0,10,11};
        static readonly string[] Names={"Hips","Spine","Head","Arm -","Forearm -","Thigh -","Calf -","Shoe -",
            "Arm +","Forearm +","Thigh +","Calf +","Shoe +"};
        public readonly Transform[] bone=new Transform[13];
        readonly Material cloth;
        readonly SkinnedMeshRenderer skin;
        readonly FaceRig head;
        public void Speak(float opening)=>head?.Speak(opening);
        public void Hide(){head?.Hide();skin.enabled=false;}
        Vector3 previousPosition,drag;
        bool secondary;
        public void Expression(float dt,bool alert,bool hurt){
            head?.Draw(dt,alert,hurt);
            if(!secondary || !skin.enabled || dt<=0)return;
            Vector3 hip=bone[0].position,delta=hip-previousPosition;previousPosition=hip;
            Vector3 flow=delta.sqrMagnitude>.8f?Vector3.zero:Vector3.ClampMagnitude(-delta/dt,7);
            drag=Vector3.Lerp(drag,flow,1-Mathf.Exp(-10*dt));
            cloth.SetVector("_Drape",new Vector4(drag.x,drag.y,drag.z,Time.time));
        }
        public StreetRig(Transform root,SkyDeck bank,string label,string identity=null){
            var prefab=bank.ModelFor(label);
            Transform author=identity==null?null:bank.Cast.Resident(label);
            if(author || prefab){
                var model=author?author.gameObject:Object.Instantiate(prefab,root,false);
                if(author){author.SetParent(root,false);author.localPosition=Vector3.zero;author.localRotation=Quaternion.identity;model.SetActive(true);}
                var body=model.GetComponent<SkinnedMeshRenderer>();
                var face=body && body.bones.Length==13 && body.bones[2]?
                    body.bones[2].GetComponentInChildren<SkinnedMeshRenderer>(true):null;
                if(body && body.bones.Length==13 && body.sharedMesh && body.sharedMaterial){
                    skin=body;skin.bones.CopyTo(bone,0);
                    head=face && face.sharedMesh?new FaceRig(face):null;
                    // Per-instance shader state, no writes to prefab materials.
                    var old=skin.sharedMaterials;cloth=new Material(old[0]);
                    for(int k=0;k<old.Length;k++)if(old[k]==skin.sharedMaterial)old[k]=cloth;
                    skin.sharedMaterials=old;
                    secondary=cloth.HasProperty("_Drape");previousPosition=bone[0].position;
                    return;
                }
            }
            throw new InvalidDataException("Repair the skinned cast binding for "+label);
        }
        public void TintRival(){if(cloth.HasProperty("_BaseColor"))cloth.SetColor("_BaseColor",new Color(.64f,.73f,.86f,1));}
        public void Release(){Recover();Object.Destroy(cloth);}

        // Simulate only after an authoritative ring-out. Each rigid body starts
        // in the final animated pose. Keep the network root outside PhysX.
        GameObject doll;
        readonly Rigidbody[] bodies=new Rigidbody[13];
        static readonly Vector3[] Ends={new Vector3(0,.15f,0),new Vector3(0,.5f,0),new Vector3(0,.25f,.02f),
            new Vector3(-.059f,-.325f,.015f),new Vector3(-.029f,-.355f,.045f),
            new Vector3(-.009f,-.42f,.015f),new Vector3(-.002f,-.405f,-.015f),new Vector3(0,-.066f,.16f)};
        static readonly float[] Width={.13f,.14f,.092f,.078f,.056f,.095f,.072f,.06f};
        static readonly float[] Mass={12,23,5,3,2,8,4,1};
        public void Drop(Vector3 away,bool slipped){
            if(doll)return;
            doll=new GameObject("Edge knockout");
            var cols=new Collider[13];
            for(int i=0;i<13;i++){
                int k=i<8?i:i-5;
                Transform part=SkyDeck.Pivot(doll.transform,Names[i],Vector3.zero);
                part.SetPositionAndRotation(bone[i].position,bone[i].rotation);
                Vector3 tip=Ends[k];
                if(i>=8)tip.x=-tip.x;
                var cap=part.gameObject.AddComponent<CapsuleCollider>();
                cap.direction=k==7?2:1;cap.center=tip*.5f;cap.radius=Width[k];cap.height=Mathf.Max(tip.magnitude,2*cap.radius);
                cols[i]=cap;
                for(int q=0;q<i;q++)Physics.IgnoreCollision(cols[q],cap);
                var rb=part.gameObject.AddComponent<Rigidbody>();
                bodies[i]=rb;rb.mass=Mass[k];rb.solverIterations=10;
                rb.interpolation=RigidbodyInterpolation.Interpolate;
                if(i>0){
                    var link=part.gameObject.AddComponent<CharacterJoint>();
                    link.connectedBody=bodies[Parent[i]];
                    link.enableProjection=true;
                    bool hinge=k==4 || k==6;
                    link.axis=Vector3.right;link.swingAxis=Vector3.forward;
                    link.lowTwistLimit=Limit(k==4?-55:k==6?-28:-24);
                    link.highTwistLimit=Limit(k==4?85:k==6?78:26);
                    link.swing1Limit=Limit(hinge?10:k==3?70:32);
                    link.swing2Limit=Limit(hinge?10:k==3?66:28);
                }
                Vector3 angular=Vector3.Cross(Vector3.up,away)*(slipped?1.35f:4f)+away*1.1f;
                rb.linearVelocity=away*(slipped?1.25f:3.6f)+Vector3.up*(slipped ? .3f:2.5f)
                    +Vector3.Cross(angular,rb.worldCenterOfMass-bone[0].position);
                rb.angularVelocity=angular;
            }
        }
        static SoftJointLimit Limit(float a)=>new SoftJointLimit{limit=a};
        public void Follow(){
            if(!doll)return;
            bone[0].position=bodies[0].transform.position;
            for(int i=0;i<bone.Length;i++)bone[i].rotation=bodies[i].transform.rotation;
        }
        public void Recover(){
            if(!doll)return;
            doll.SetActive(false);Object.Destroy(doll);doll=null;
            foreach(var t in bone)if(t)t.localRotation=Quaternion.identity;
            if(bone[0])bone[0].localPosition=new Vector3(0,.963f,0);
        }
    }
}
