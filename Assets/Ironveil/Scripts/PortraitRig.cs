using UnityEngine;
using System.Collections.Generic;
namespace Overlook {
    // An optional production Humanoid can replace each individual outfit.
    // Its controller can supply keyed clips. Unmapped states follow the game skeleton.
    sealed class PortraitRig {
        static readonly HumanBodyBones[] links={
            HumanBodyBones.Hips,HumanBodyBones.Spine,HumanBodyBones.Head,
            HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftUpperLeg,
            HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot,
            HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightUpperLeg,
            HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot
        };
        readonly GameObject model;
        readonly Animator animator;
        readonly Transform root;
        readonly bool motionOnly;
        readonly ProductionMotion catalog;
        readonly Transform[] source,dest=new Transform[13];
        readonly Quaternion[] rest=new Quaternion[13];
        readonly List<Transform> extras=new List<Transform>();
        readonly List<Quaternion> initial=new List<Quaternion>();
        readonly Vector3 initialHips;
        readonly Dictionary<string,int> clips=new Dictionary<string,int>();
        string last;
        public bool Valid{get;private set;}
        public PortraitRig(GameObject prefab,Transform owner,Transform[] original,bool driverOnly=false){
            root=owner;source=original;motionOnly=driverOnly;catalog=ProductionMotion.Shared;
            model=Object.Instantiate(prefab,root,false);
            model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.identity;
            animator=model.GetComponent<Animator>();
            if(!animator || !animator.avatar || !animator.avatar.isValid || !animator.isHuman){
                Reject("Use a valid Humanoid Animator on the prefab root.");return;
            }
            animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            if(catalog && catalog.controller && (motionOnly || !animator.runtimeAnimatorController))animator.runtimeAnimatorController=catalog.controller;
            if(motionOnly)foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))renderer.enabled=false;
            for(int i=0;i<links.Length;i++){
                dest[i]=animator.GetBoneTransform(links[i]);
                if(!dest[i]){Reject("Missing "+links[i]);return;}
            }
            // Normalize a neutral T pose into the down-arm bind pose of the game skeleton.
            for(int arm=3;arm<=8;arm+=5){
                Vector3 axis=dest[arm+1].position-dest[arm].position;
                Vector3 aim=source[arm+1].position-source[arm].position;
                dest[arm].rotation=Quaternion.FromToRotation(axis,aim)*dest[arm].rotation;
            }
            for(int i=0;i<13;i++)rest[i]=Quaternion.Inverse(source[i].rotation)*dest[i].rotation;
            initialHips=root.InverseTransformPoint(dest[0].position);
            foreach(var bone in model.GetComponentsInChildren<Transform>(true)){
                extras.Add(bone);initial.Add(bone.localRotation);
            }
            if(animator.runtimeAnimatorController && animator.layerCount>0){
                string prefix=animator.GetLayerName(0)+".";
                foreach(string s in new[]{"idle","stand","walk","run","jump","jab","cross","hook","kick","airkick","airjab","sweep","finish","grab","hold","reverse","backkick","uppercut","sidekick","knee","guard","dash","stun","hang","victory","palmstrike","wheelkick"}){
                    int hash=Animator.StringToHash(prefix+s);
                    if(animator.HasState(0,hash))clips[s]=hash;
                }
            }
            animator.enabled=false;
            Valid=true;
        }
        void Reject(string reason){
            Debug.LogWarning(model.name+"   ·   "+reason);model.SetActive(false);Object.Destroy(model);
        }
        public void Set(string key,bool restart=false,bool followBones=false,float normalized=-1){
            if(!Valid)return;
            if(normalized>=0 && clips.TryGetValue(key,out int timed)){
                animator.enabled=true;animator.speed=0;
                animator.Play(timed,0,normalized);animator.Update(0);
                if(motionOnly){
                    for(int i=0;i<13;i++)source[i].rotation=dest[i].rotation*Quaternion.Inverse(rest[i]);
                }
                last=key;return;
            }
            if(motionOnly){animator.enabled=false;last=key;return;}
            animator.speed=1;
            if(!followBones && clips.TryGetValue(key,out int id)){
                if(key!=last || restart || !animator.enabled){
                    bool fade=animator.enabled;animator.enabled=true;
                    if(fade)animator.CrossFadeInFixedTime(id,.07f,0,0);
                    else animator.Play(id,0,0);
                }
            }else{
                if(animator.enabled){
                    animator.enabled=false;
                    for(int i=0;i<extras.Count;i++)extras[i].localRotation=initial[i];
                }
                var shift=root.InverseTransformPoint(source[0].position)-new Vector3(0,.963f,0);
                dest[0].position=root.TransformPoint(initialHips+shift);
                for(int i=0;i<13;i++)dest[i].rotation=source[i].rotation*rest[i];
            }
            last=key;
        }
    }
}
