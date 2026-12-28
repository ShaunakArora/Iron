using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Overlook {
    // Articulated mesh parts made from the animal source file; no colliders or rigid bodies.
    public sealed class ValleyAnimal {
        public readonly Transform root;
        readonly Transform[] joints;

        float cycle,graze,paceBlend;
        Animator importedAnimator;
        string importedState;
        public void AttachExternal(string asset){
            var prefab=Resources.Load<GameObject>("EdgeAnimals/"+asset);
            if(!prefab)return;
            var original=root.GetComponentsInChildren<Renderer>(true);
            var visual=Object.Instantiate(prefab,root,false);
            visual.transform.localPosition=Vector3.zero;visual.transform.localRotation=Quaternion.identity;
            var a=visual.GetComponent<Animator>();
            if(!a || !a.runtimeAnimatorController || a.layerCount==0){visual.SetActive(false);Object.Destroy(visual);return;}
            a.applyRootMotion=false;
            string prefix=a.GetLayerName(0)+".";
            if(!a.HasState(0,Animator.StringToHash(prefix+"idle")) || !a.HasState(0,Animator.StringToHash(prefix+"walk")) || !a.HasState(0,Animator.StringToHash(prefix+"run"))){
                Debug.LogWarning(asset+" needs idle, walk and run states. Using the original animal.");visual.SetActive(false);Object.Destroy(visual);return;
            }
            foreach(var r in original)r.enabled=false;
            importedAnimator=a;
        }

        public ValleyAnimal(Transform existing){
            root=existing;
            var body=existing.GetComponent<SkinnedMeshRenderer>();
            if(!body || body.bones.Length!=12)throw new InvalidDataException("Expected a twelve-joint animal rig.");
            joints=body.bones;
        }
        public Vector3 SaddlePoint=>root.TransformPoint(new Vector3(0,.64f+joints[0].localPosition.y,.12f));
        public void Pose(float dt,float speed,bool grazing){
            if(root.name=="Horse"){
                paceBlend=Mathf.Lerp(paceBlend,speed,1-Mathf.Exp(-7*dt));
                float pace=paceBlend,amp=Mathf.Clamp01(pace/.85f);
                float trot=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.3f,5.5f,pace));
                float gallop=Mathf.SmoothStep(0,1,Mathf.InverseLerp(6.0f,10.5f,pace));
                cycle=Mathf.Repeat(cycle+dt*Mathf.Lerp(5.0f,13f,Mathf.Clamp01(pace/14f))*amp,Mathf.PI*2);
                float bounce=(.015f+.055f*gallop)*amp;
                joints[0].localPosition=Vector3.up*(bounce*(1-Mathf.Cos(cycle*(gallop>.55f?1:2)))*.5f);
                joints[0].localRotation=Quaternion.Euler(Mathf.Sin(cycle)*gallop*4.5f,0,Mathf.Sin(cycle)*1.1f*amp);
                joints[1].localRotation=Quaternion.Euler(Mathf.Sin(cycle+.55f)*(3+7*gallop)*amp,0,0);
                joints[2].localRotation=Quaternion.Euler(-Mathf.Sin(cycle+.55f)*4*amp,Mathf.Sin(Time.time*.7f)*2,0);
                for(int i=0;i<4;i++){
                    float walk=i==0?0:i==1?Mathf.PI:i==2?Mathf.PI*.5f:Mathf.PI*1.5f;
                    float diagonal=i==0 || i==3?0:Mathf.PI;
                    float run=i==0?.15f:i==1?.72f:i==2?3.0f:3.65f;
                    // Circular phase blend avoids the discontinuity at 2 pi.
                    Vector2 phase=Vector2.Lerp(new Vector2(Mathf.Cos(walk),Mathf.Sin(walk)),new Vector2(Mathf.Cos(diagonal),Mathf.Sin(diagonal)),trot);
                    phase=Vector2.Lerp(phase,new Vector2(Mathf.Cos(run),Mathf.Sin(run)),gallop);
                    float a=cycle+Mathf.Atan2(phase.y,phase.x);
                    float lift=Mathf.Pow(Mathf.Max(0,-Mathf.Cos(a)),1.5f);
                    joints[3+i*2].localRotation=Quaternion.Euler(Mathf.Sin(a)*Mathf.Lerp(16,37,trot)*amp+(i<2?-9:8)*lift*gallop*amp,0,0);
                    joints[4+i*2].localRotation=Quaternion.Euler(lift*(i<2?Mathf.Lerp(30,58,gallop):-Mathf.Lerp(21,42,gallop))*amp,0,0);
                }
                joints[11].localRotation=Quaternion.Euler(-5*gallop,Mathf.Sin(cycle*.6f)*9*amp+Mathf.Sin(Time.time)*4,0);
                return;
            }
            if(importedAnimator){
                string prefix=importedAnimator.GetLayerName(0)+".";
                string next=speed>5.5f?"run":speed>.25f?"walk":grazing && importedAnimator.HasState(0,Animator.StringToHash(prefix+"graze"))?"graze":"idle";
                if(next!=importedState){importedAnimator.CrossFadeInFixedTime(Animator.StringToHash(prefix+next),.15f,0);importedState=next;}
                return;
            }

            float f=Mathf.Clamp01(speed/6);cycle+=dt*Mathf.Max(.88f,Mathf.Sqrt(speed)*5.7f);
            graze=Mathf.MoveTowards(graze,grazing?1:0,dt*.77f);
            joints[0].localPosition=Vector3.up*(Mathf.Sin(cycle*2)*.042f*f);
            joints[0].localRotation=Quaternion.Euler(Mathf.Sin(cycle*2)*2.3f*f,0,Mathf.Sin(cycle)*1.8f*f);
            joints[1].localRotation=Quaternion.Euler(graze*(67+Mathf.Sin(Time.time*1.1f)*6)+Mathf.Sin(cycle)*6*f,0,0);
            joints[2].localRotation=Quaternion.Euler(graze*23-Mathf.Sin(cycle)*4*f,Mathf.Sin(Time.time*.9f)*4,0);
            for(int leg=0;leg<4;leg++){
                float a=cycle+(leg==1 || leg==2?Mathf.PI:0);
                joints[3+leg*2].localRotation=Quaternion.Euler((Mathf.Sin(a)*26-Mathf.Max(0,-Mathf.Cos(a))*(leg<2?17:-14))*f,0,0);
                joints[4+leg*2].localRotation=Quaternion.Euler(Mathf.Max(0,-Mathf.Cos(a))*(leg<2?47:-33)*f,0,0);
            }
            joints[11].localRotation=Quaternion.Euler(-Mathf.Abs(Mathf.Sin(cycle))*13*f,Mathf.Sin(Time.time*2.1f)*18,Mathf.Sin(cycle)*5);
        }

    }
    public sealed partial class RoofDuel {
        Vector3 StableSite=Bank(0,-24);
        readonly Vector3[] DeerSites={Bank(-17,9),Bank(82,40)};
        ValleyAnimal horse;
        readonly ValleyAnimal[] deer=new ValleyAnimal[2];
        Vector3 horsePos,horseFacing=Vector3.forward;
        readonly Vector3[] deerPos=new Vector3[2],deerHeading=new Vector3[2];
        bool mounted;
        public Transform authoredHorse;
        public Transform[] authoredDeer=new Transform[2];
        public Vector3 AnimalStart(int index)=>index==0?StableSite:DeerSites[index-1];
        ValleyAnimal LoadAnimal(Transform t,string asset){
            if(!t)throw new InvalidDataException("Missing authored rig for "+asset);
            t.SetParent(village,true);var result=new ValleyAnimal(t);
            if(asset!="ValleyHorse")result.AttachExternal(asset);return result;
        }
        void BuildAnimals(){
            horse=LoadAnimal(authoredHorse,"ValleyHorse");
            var horseBody=horse.root.gameObject.GetComponent<CapsuleCollider>();if(!horseBody)horseBody=horse.root.gameObject.AddComponent<CapsuleCollider>();
            horseBody.direction=2;horseBody.center=new Vector3(0,1.02f,0);horseBody.radius=.48f;horseBody.height=2.25f;
            for(int i=0;i<deer.Length;i++){
                var t=authoredDeer!=null && authoredDeer.Length>i?authoredDeer[i]:null;
                if(t)DeerSites[i]=Bank(t.position.x,t.position.z);
                deer[i]=LoadAnimal(t,"ValleyDeer");
            }
        }
        void EnterAnimals(){
            mounted=false;horsePos=StableSite;horseFacing=Vector3.forward;horse.root.gameObject.SetActive(true);
            horse.root.position=valley.At(horsePos);horse.root.rotation=Quaternion.identity;
            for(int i=0;i<deer.Length;i++){deerPos[i]=DeerSites[i];deerHeading[i]=Vector3.forward;deer[i].root.position=valley.At(deerPos[i]);}
        }
        void LeaveAnimals(){mounted=false;}

        bool HorseClear(Vector3 p){
            if(!IsHub(p) && !HighPassClear(p))return false;
            if(IsHub(p) && p.x>27.65f && p.x<46.35f && FerryPaths.Crossing(p.z)>1.30f && Ground(p)<.3f)return false;
            // A mount must have walkable support under its whole body, not just its pivot.
            Vector3 forward=horseFacing.sqrMagnitude>.01f?horseFacing.normalized:Vector3.forward;
            Vector3 right=Vector3.Cross(Vector3.up,forward);
            float center=Ground(p);
            if(Mathf.Abs(Ground(p+forward*.9f)-center)>.55f || Mathf.Abs(Ground(p-forward*.9f)-center)>.55f ||
               Mathf.Abs(Ground(p+right*.5f)-center)>.38f || Mathf.Abs(Ground(p-right*.5f)-center)>.38f)return false;
            return GroundClear(p,.62f,2.1f) && GroundClear(p+forward*.68f,.48f,1.7f) && GroundClear(p-forward*.68f,.48f,1.7f);
        }
        void Mount(){
            if(mounted){Dismount();return;}
            if(!HorseClear(horsePos) || racing || carrying || FieldActive || indoor>=0)return;
            worldVelocityReset();walkPos=horsePos;mounted=true;if(journeyTarget==3){journeyTarget=-1;guideAt=0;}fieldCelebrating=false;explorer.StopVictory();worldYaw=Mathf.Atan2(horseFacing.x,horseFacing.z)*Mathf.Rad2Deg;
            worldNotice="";noticeUntil=0;
        }
        void Dismount(){
            if(!mounted)return;
            worldVelocityReset();horsePos=walkPos;
            Vector3 right=Vector3.Cross(Vector3.up,horseFacing);
            Vector3 at=horsePos+right*1.45f;
            if(!TerrainClear(at))at=horsePos-right*1.45f;
            if(!TerrainClear(at))at=horsePos-horseFacing*1.75f;
            if(!TerrainClear(at)){Notice("Move the horse to level, open ground before dismounting.",3);return;}
            mounted=false;walkPos=at;
            explorer.Set(new Fighter{x=walkPos.x,z=walkPos.z,fx=horseFacing.x,fz=horseFacing.z,action="idle"},true);
            explorer.root.position=valley.At(walkPos);
        }
        void AnimalTick(float dt){
            if(mounted){
                horsePos=walkPos;
                if(walkVelocity.sqrMagnitude>.03f)horseFacing=Vector3.Slerp(horseFacing,walkVelocity.normalized,Mathf.Clamp01(dt*8));
            }
            horse.root.gameObject.SetActive((horsePos-walkPos).sqrMagnitude<75*75 || mounted);
            var basePoint=valley.At(horsePos)+Vector3.up*(mounted?worldY:0);
            horse.root.position=basePoint;
            float fore=Ground(horsePos+horseFacing*.9f),aft=Ground(horsePos-horseFacing*.9f);
            float grade=Mathf.Clamp((fore-aft)/1.8f,-.29f,.29f);
            var slope=horseFacing+Vector3.up*grade;
            horse.root.rotation=Quaternion.Slerp(horse.root.rotation,Quaternion.LookRotation(slope),1-Mathf.Exp(-10*dt));
            horse.Pose(dt,mounted?walkVelocity.magnitude:0,false);
            if(mounted)explorer.RidePose(horse.SaddlePoint,horse.root.rotation,dt);
            if(expedition)return;
            for(int i=0;i<deer.Length;i++){
                Vector3 from=deerPos[i],to=(from-walkPos);bool near=to.sqrMagnitude<49;
                float a=Time.time*.23f+i*3.14f;
                Vector3 aim=near?(to.sqrMagnitude>.001f?to.normalized:deerHeading[i]):(DeerSites[i]+new Vector3(Mathf.Sin(a)*1.35f,0,Mathf.Cos(a)*1.35f)-from).normalized;
                Vector3 step=from+aim*dt*(near?3.0f:.55f);
                if((step-DeerSites[i]).sqrMagnitude<16 && TerrainClear(step))deerPos[i]=step;
                Vector3 delta=deerPos[i]-from;float speed=delta.magnitude/Mathf.Max(dt,.001f);
                if(speed>.01f)deerHeading[i]=Vector3.Slerp(deerHeading[i],aim,Mathf.Clamp01(dt*4));
                deer[i].root.gameObject.SetActive((deerPos[i]-walkPos).sqrMagnitude<55*55);
                deer[i].root.position=valley.At(deerPos[i]);if(deerHeading[i].sqrMagnitude>.001f)deer[i].root.rotation=Quaternion.LookRotation(deerHeading[i]);deer[i].Pose(dt,speed,!near && Mathf.Sin(a*2)>.10f);
            }
        }
    }
}
