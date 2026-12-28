using UnityEngine;
namespace Overlook {
    // Snapshot-driven motions. The visual skeleton never writes to Fighter.
    public sealed class Boxer {
        readonly StreetRig rig;
        readonly WeaponArt art;
        readonly StrikeClips motion=new StrikeClips();
        public float? ViewerFrame;
        readonly PortraitRig portrait;
        string productionStrike;
        bool restartClip,victory;
        public void StopVictory(){victory=false;}
        public void DrawWeapon(bool drawn){if(art!=null)art.Drawn=drawn;}
        public float GroundLevel;
        public bool Cup;
        public Transform HipsBone=>b[0];
        public Transform HandBone=>b[9];
        public ValleyMesh Landscape;
        float stridePhase,turnLean,footBlend;
        readonly Vector3[] planted=new Vector3[2];
        readonly bool[] holding=new bool[2];
        // Analytic two-link solve in world space. Feet stay on the patch where the contact began.
        void Step(int index,float pace,float runWeight,float weight){
            int thigh=5+index*5;
            var leg=b[thigh];var shin=b[thigh+1];var foot=b[thigh+2];
            float f=Mathf.Repeat(stridePhase+.5f*index,1);
            float support=Mathf.Lerp(.56f,.36f,runWeight);
            float swing=Mathf.Clamp01((f-support)/(1-support));
            float side=index==0?-1:1;
            float step=pace*support*.5f;
            float z=f<support?step-pace*f:Mathf.Lerp(-step,step,Ease(swing));
            float rise=Mathf.Sin(swing*Mathf.PI)*Mathf.Lerp(.135f,.32f,runWeight)*Mathf.Clamp01(speed*4.3f);
            Vector3 spot=root.TransformPoint(side*.116f,0,z);
            if(f<support){
                if(!holding[index] || (planted[index]-spot).sqrMagnitude>.052f)planted[index]=spot;
                spot=planted[index];holding[index]=true;
            }else holding[index]=false;
            float height=Landscape.Ground(spot.x,spot.z);
            float dx=Landscape.Ground(spot.x+.09f,spot.z)-Landscape.Ground(spot.x-.09f,spot.z);
            float dz=Landscape.Ground(spot.x,spot.z+.09f)-Landscape.Ground(spot.x,spot.z-.09f);
            var up=new Vector3(-dx,.18f,-dz).normalized;
            var aim=Quaternion.LookRotation(Vector3.ProjectOnPlane(root.forward,up),up)*Quaternion.Euler(rise*74,0,0);
            spot.y=height+.125f+rise;
            float a=Vector3.Distance(leg.position,shin.position),c=Vector3.Distance(shin.position,foot.position);
            Vector3 dir=spot-leg.position;
            float d=Mathf.Clamp(dir.magnitude,.15f,a+c-.002f);dir.Normalize();
            var pole=Vector3.ProjectOnPlane(root.forward+side*.12f*root.right,dir).normalized;
            float span=(a*a+d*d-c*c)/(2*d);
            var joint=leg.position+dir*span+pole*Mathf.Sqrt(Mathf.Max(0,a*a-span*span));
            var end=leg.position+dir*d;
            leg.rotation=Quaternion.Slerp(leg.rotation,Quaternion.FromToRotation(shin.position-leg.position,joint-leg.position)*leg.rotation,weight);
            shin.rotation=Quaternion.Slerp(shin.rotation,Quaternion.FromToRotation(foot.position-shin.position,end-shin.position)*shin.rotation,weight);
            foot.rotation=Quaternion.Slerp(foot.rotation,aim,weight);
        }
        readonly Transform[] b;
        readonly float stance;
        public readonly Transform root;
        public Fighter state {get;private set;}
        public Vector3 Center=>b[0].position;
        Vector3 goal,preview;
        Quaternion look;
        float gait,speed,age,land,release,stagger,climb;
        bool slipped,resetPose=true;
        public readonly int Look;
        public Boxer(SkyDeck bank,Transform parent,int side,int outfit,bool villager=false,bool patrol=false,string identity=null){
            Look=outfit;
            stance=side==0?1:-1;
            goal=Vector3.left*stance*2.6f;
            root=SkyDeck.Pivot(parent,Roster.Label(outfit),goal);
            root.rotation=look=Quaternion.Euler(0,90*stance,0);
            rig=new StreetRig(root,bank,identity==null?Roster.Resource(outfit)+(patrol?"Patrol":villager?"Village":""):"NPC"+identity,identity);
            b=rig.bone;
            if(side!=0 && identity==null)rig.TintRival();
            if(identity==null && !villager && !patrol)art=new WeaponArt(bank,b[9],outfit%4);
            string actorKey=identity!=null?"NPC"+identity:Roster.Resource(outfit)+(patrol?"Patrol":villager?"Village":"");
            var prefab=Resources.Load<GameObject>("EdgeActors/"+actorKey);
            if(prefab){
                portrait=new PortraitRig(prefab,root,b);
                if(portrait.Valid)rig.Hide();
            }else if((identity==null || patrol || villager) && ProductionMotion.Shared && ProductionMotion.Shared.useImportedOnLegacyActors && ProductionMotion.Shared.humanoidDriver && ProductionMotion.Shared.controller){
                // Invisible artist-authored motion source; never display the robot as the fighter.
                portrait=new PortraitRig(ProductionMotion.Shared.humanoidDriver,root,b,true);
            }
        }
        public void Converse(float t){
            float beat=Mathf.Sin(t*3.7f);
            Bend(2,beat*4,Mathf.Sin(t*1.4f)*6,2,.68f);
            Bend(8,-26-10*beat,-12,14,.74f);
            Bend(9,-47-17*Mathf.Sin(t*2.7f),0,-9,.68f);
            rig.Speak(.26f+.21f*Mathf.Sin(t*19));portrait?.Set("talk",false,true);
        }
        public void Release(){art?.Release();rig.Release();}
        public void Retire(){
            Release();root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
        }
        public void Celebrate(float elapsed,float mouth){
            float t=Ease(elapsed/.36f);
            float pulse=Mathf.Sin(Mathf.Clamp01((elapsed-.44f)/1.28f)*Mathf.PI);
            float nod=Mathf.Sin(elapsed*6)*5;
            rig.Speak(mouth);victory=true;
            int style=Look%4;
            Bend(1,-3,style==1?-18:12,0,t);
            Bend(2,nod,style==1?18:-12,style==0?8:-3,t);
            for(int j=0;j<2;j++){
                int arm=3+j*5;
                float s=j*2-1;
                float pitch=3,bend=-16,roll=s*8,yaw=0;
                if(style==0 && j==1){pitch=-56-17*pulse;bend=-65+50*pulse;roll=21-16*pulse;yaw=-18;}
                if(style==1){pitch=-100-30*pulse;roll=s*51;bend=-51+20*pulse;}
                if(style==2 && j==0){pitch=-45;roll=21;bend=-99+19*pulse;yaw=31;}
                if(style==3){pitch=-20-22*pulse;roll=s*(49+27*pulse);bend=-48; yaw=-s*24;}
                Bend(arm,pitch,yaw,roll,t);Bend(arm+1,bend,0,0,t);
            }
            portrait?.Set("victory");
        }
        public void Set(Fighter f,bool snap){
            motion.Follow(f,state,snap);art?.Show(f);
            if(state!=null){
                if(state.y>.005f && f.y==0 && f.action!="hang")land=.15f;
                if(state.action=="hold" && f.action=="recover")release=.21f;
                if(f.action=="stun" && (state.action!="stun" || f.frames>state.frames))stagger=.24f;
                if(state.action=="hang" && f.action=="recover")climb=.21f;
                if(f.action=="fall" && state.action!="fall")slipped=state.action=="hang";
            }
            restartClip|=snap || (state!=null && state.action==f.action && state.frames<f.frames);
            if(snap || f.action!="idle")victory=false;
            if(f.action!="recover")productionStrike=ProductionMotion.Shared && ProductionMotion.Shared.Find(f.action)!=null?f.action:null;
            else if((snap || productionStrike==null) && f.trail>0)productionStrike=f.lastHit;
            state=f;goal=f.Pos;age=0;
            if(f.fx*f.fx+f.fz*f.fz>.01f)look=Quaternion.LookRotation(new Vector3(f.fx,0,f.fz));
            if(snap || f.action!="fall")rig.Recover();
            if(snap){
                rig.Speak(0);holding[0]=holding[1]=false;stridePhase=footBlend=turnLean=0;
                root.SetPositionAndRotation(goal,look);resetPose=true;
                gait=speed=release=stagger=climb=land=0;preview=Vector3.zero;slipped=false;

            }
        }
        public void RidePose(Vector3 at,Quaternion mountRotation,float dt){
            float a=1-Mathf.Exp(-dt*22);
            root.SetPositionAndRotation(at,mountRotation);
            b[0].localPosition=new Vector3(0,.96f,-.045f);
            Bend(0,0,0,0,a);Bend(1,9,0,0,a);Bend(2,-5,0,0,a);
            for(int i=0;i<2;i++){
                int arm=3+i*5;float side=i==0?-1:1;
                Bend(arm,-53,-side*14,side*14,a);Bend(arm+1,-61,0,0,a);
                Bend(arm+2,-44,side*10,side*34,a);Bend(arm+3,72,0,0,a);Bend(arm+4,-30,0,-side*16,a);
            }
            rig.Expression(dt,false,false);portrait?.Set("ride",false,true);
        }
        public void Surrender(float t){
            // A surrendered enemy yields on one knee, avoiding ungrounded physics on the valley mesh.
            t=Ease(t);
            b[0].localPosition=Vector3.Lerp(b[0].localPosition,new Vector3(0,.58f,.03f),t);
            Bend(0,0,0,0,t);Bend(1,31,0,0,t);Bend(2,16,0,0,t);
            for(int i=0;i<2;i++){
                int arm=3+i*5;float s=i==0?-1:1;
                Bend(arm,-32,s*13,s*16,t);Bend(arm+1,-67,0,0,t);
                Bend(arm+2,i==0?-72:-12,0,s*13,t);
                Bend(arm+3,i==0?111:118,0,0,t);
                Bend(arm+4,i==0?-37:-82,0,0,t);
            }
            portrait?.Set("surrender",false,true);
        }
        static float Ease(float x)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(x));
        void Bend(int i,float pitch,float yaw,float roll,float alpha){
            b[i].localRotation=Quaternion.Slerp(b[i].localRotation,Quaternion.Euler(pitch,yaw,roll),alpha);
        }
        public void UpdatePose(float dt,float radius,bool local,Vector3 intent,bool freeWalk=false,bool fieldFight=false,bool indoorWalk=false){
            string act=state?.action??"idle";
            float frames=state?.frames??0;
            bool hanging=act=="hang",down=act=="fall";
            rig.Expression(dt,!freeWalk && !victory,act=="stun" || down);
            if(down){

                var away=new Vector3(goal.x,0,goal.z).normalized;
                rig.Drop(away,slipped);rig.Follow();portrait?.Set("fall");return;
            }
            age=ViewerFrame.HasValue?0:Mathf.Min(.04f,age+dt);
            float altitude=state?.y??0;
            Vector3 plan=state==null?Vector3.zero:new Vector3(state.mx,0,state.mz);
            bool steering=act=="idle" || act=="recover" || act=="guard";
            Vector3 wish=local && steering ? intent*.15f:Vector3.zero;
            preview=Vector3.Lerp(preview,wish,1-Mathf.Exp(-36*dt));
            Vector3 target=goal;
            if(steering){
                target+=plan*age+preview;
                if(altitude<=0 && !fieldFight && !indoorWalk && !freeWalk)target=Vector3.ClampMagnitude(target,radius);
            }
            if(altitude>0)target.y=Mathf.Max(0,altitude+state.vy*age-12.5f*age*age);
            if(freeWalk || fieldFight || indoorWalk)target.y+=GroundLevel;
            if(hanging){
                var away=goal.normalized;
                target=away*(radius+.27f)-Vector3.up*1.955f;
                look=Quaternion.LookRotation(-away);
            }
            float a=resetPose?1:1-Mathf.Exp(-31*dt);
            speed=Mathf.Lerp(speed,Mathf.Clamp01(plan.magnitude/6.6f),a);
            root.position=ViewerFrame.HasValue?target:Vector3.Lerp(root.position,target,1-Mathf.Exp(-(local?43:32)*dt));
            root.rotation=Quaternion.Slerp(root.rotation,look,1-Mathf.Exp(-25*dt));
            float fast=Ease((plan.magnitude-2.32f)/3.2f);
            float pace=Mathf.Lerp(1.78f,3.17f,fast);
            if(freeWalk){
                stridePhase=Mathf.Repeat(stridePhase+dt*plan.magnitude/pace,1);
                gait=stridePhase*2*Mathf.PI;
                turnLean=Mathf.Lerp(turnLean,Mathf.Clamp(Vector3.SignedAngle(root.forward,look*Vector3.forward,Vector3.up),-16,16),1-Mathf.Exp(-9*dt));
            }else gait+=dt*(5+speed*10.2f);
            float cycle=Mathf.Sin(gait)*speed;
            Vector3 stride=Quaternion.Inverse(root.rotation)*plan/6.6f;
            float flight=Ease(altitude*2.4f);
            float tuck=flight*Mathf.Clamp01(.62f+(state?.vy??0)*.06f);
            bool hit=act=="stun",guard=act=="guard",caught=act=="caught",hold=act=="hold";
            string attack=act=="recover" && state!=null && state.trail>0?state.lastHit:act;
            bool hook=attack=="hook",low=attack=="sweep",back=attack=="backkick",upper=attack=="uppercut",kneeStrike=attack=="knee",side=attack=="sidekick";
            bool punch=attack=="riposte"||attack=="jab"||attack=="cross"||hook||upper||attack=="airjab";
            bool boot=attack=="kick"||low||attack=="finish"||attack=="airkick"||back||kneeStrike||side;
            float total=back?18:upper?12:kneeStrike?11:side?16:attack=="kick"?17:attack=="finish"||attack=="grab"?13:low?12:hook?10:attack=="airkick"?9:attack=="cross"||attack=="airjab"||attack=="riposte"?7:8;
            float phase=Mathf.Clamp01(1-(frames-age*60)/total);
            float extend=act=="recover"?Ease((state.trail-age*60)/4):Ease((phase-.12f)/.77f);
            float chamber=boot && act!="recover"?Mathf.Sin(phase*Mathf.PI):0;
            float jab=punch?extend:0,kick=boot?extend:0;
            float turn=attack=="cross"||attack=="riposte"?1:-1;
            float reach=hold?1:attack=="grab"?extend:0;
            float pull=hold?Mathf.Sin(Mathf.PI*(1-frames/27)):0;
            float push=Ease(release/.21f);
            float flinch=hit?Ease(stagger/.24f):0;
            float lift=Ease(climb/.21f);
            float reverse=act=="reverse"?Mathf.Clamp01(1-frames/15):0;
            float spin=back?(act=="recover"?180*extend:180*Ease(phase)):360*Ease(reverse);
            float lean=hanging?5:hit?-8-22*flinch:caught?22:act=="dash"?29:guard?16:
                7+stride.z*10+jab*7-kick*24-chamber*7+reach*11-pull*13+push*25+lift*27;
            float twist=stance*10*(1-jab)+turn*jab*(hook?56:36)+kick*28+pull*29-32*push+flinch*stance*20;
            float squat=(guard ? .09f:0)+land*.73f+(low ? .16f*kick:0)+.079f*pull+lift*.11f;
            float breathe=.009f*Mathf.Sin(Time.time*4+stance);
            float lunge= jab*(hook ? .26f:.19f)+kick*.18f+push*.21f+reach*.135f;
            float bob=.031f*Mathf.Cos(2*gait)*speed*(1-flight);
            float load=act!="recover" && (boot||punch)?Mathf.Sin(Mathf.PI*Ease(phase/.72f)):0;
            if(upper){squat+=load*.134f;twist+=load*24;lean+=load*9;}
            if(kneeStrike){lean+=kick*16;twist-=kick*40;}
            if(back){lean=7+kick*39;twist=kick*12;}
            if(attack=="airkick"){lean-=kick*12;twist-=kick*37;}
            if(hook){twist+=load*36;lean+=load*8;}
            int style=Look%4;
            if(!freeWalk && steering && !guard){
                lean+=(style==2?8:style==3?-4:0)*(1-extend);
                twist+=(style==1?-12:style==3?19:0)*(1-extend);
            }
            var hip=new Vector3(-kick*.077f,.93f+breathe+bob-squat,lunge);
            if(freeWalk)hip=new Vector3(-.036f*cycle,.9f+breathe-squat-.034f*Mathf.Cos(gait*2)*speed,.025f*speed);
            b[0].localPosition=Vector3.Lerp(b[0].localPosition,hip,a);
            Bend(0,0,spin,0,a);
            Bend(1,freeWalk?stride.z*16:lean,freeWalk?cycle*12:twist,freeWalk?-turnLean*.5f:-stride.x*9+kick*10-stance*flinch*12,a);
            Bend(2,freeWalk?-stride.z*11:-lean*.48f-flinch*17,freeWalk?turnLean*.72f-cycle*9:-twist*.77f,freeWalk?0:flinch*13,a);
            for(int i=0;i<2;i++){
                int arm=3+5*i;
                float s=2*i-1;
                float strike=(attack=="cross"||attack=="riposte"?i==0:i==1)?jab:0;
                float armX=-39-s*10+s*cycle*33+speed*17;
                float armY=-s*16,armZ=s*(8+flight*15+kick*28);
                float bend=-105+s*13+speed*30;
                if(freeWalk){armX=-s*Mathf.Cos(gait-.18f)*speed*51+fast*16-flight*38;armY=-s*fast*14;armZ=s*(7+flight*21);bend=-17-fast*57-flight*30;}
                else if(act=="idle"){
                    if(style==1){armX-=12;bend-=10;armZ-=s*5;}
                    if(style==2){armX-=23;bend+=37;armZ+=s*12;}
                    if(style==3){armX-=s*22;bend+=s*27;}
                }
                if(back){armX+=s*58*kick;armZ+=s*24*kick;}
                if(kneeStrike){armX-=kick*54;bend+=kick*51;}
                if(freeWalk && Cup && i==1){armX=-21;armZ=3;armY=-18;bend=-81;}
                if(guard){armX=-61;armZ=-s*9;bend=-108;}
                if(hit){armX=6+flinch*32;armZ=s*(32+flinch*22);bend=-51+flinch*18;}
                if(caught){armX=-69+s*12;armZ=s*18;bend=-55;}
                if(hanging){armX=-149;armZ=s*5;bend=-56;armY=0;}
                if(act=="reverse"){armX=-75;armZ=s*40;bend=-38;}
                if(reach+push>0){
                    float u=Mathf.Clamp01(reach+push);
                    armX=Mathf.Lerp(armX,-100+pull*19-push*9,u);
                    bend=Mathf.Lerp(bend,-8-pull*64,u);
                    armZ=Mathf.Lerp(armZ,-s*9,u);
                }
                if(punch){
                    armX=Mathf.Lerp(armX,upper?-143:hook?-98:-104,strike);
                    armY=Mathf.Lerp(armY,s*(hook?14:8),strike);
                    armZ=Mathf.Lerp(armZ,hook?s*54:0,strike);
                    bend=Mathf.Lerp(bend,upper?-84:hook?-61:-6,strike);
                }
                Bend(arm,armX,armY,armZ,a);
                Bend(arm+1,bend,0,0,a);
                float leg=i==1?kick:0;
                float run=cycle*s*stride.z;
                float knee=22+s*6+Mathf.Max(0,run)*44+squat*184+flight*32+tuck*(i==1?36:11);
                float thigh=-13-s*19*(1-speed)+run*39-squat*106-flight*22-tuck*(i==1?45:13);
                float spread=s*14+cycle*s*stride.x*32;
                if(freeWalk){thigh=run*40-flight*27;knee=8+Mathf.Max(0,run)*49+flight*42;spread=s*4;}
                if(hanging){thigh=-6+s*Mathf.Sin(Time.time*7)*16;knee=31;spread=s*7;}
                if(i==1 && boot){
                    thigh=Mathf.Lerp(thigh,back?84:kneeStrike?-103:low?-59:attack=="finish"?-119:-104,leg)-chamber*48*(1-leg);
                    knee=Mathf.Lerp(knee,kneeStrike?112:6,leg)+chamber*54*(1-leg);
                    spread=Mathf.Lerp(spread,side?55:low?28:5,leg);
                }
                Bend(arm+2,thigh,s*7,spread,a);
                Bend(arm+3,knee,0,0,a);
                Bend(arm+4,Mathf.Lerp(Mathf.Clamp(-thigh-knee,-30,22),-17,leg),0,-spread*.65f,a);
            }
            if(!freeWalk){
                if(ViewerFrame.HasValue && state!=null)
                    StrikeClips.Find(state.lastHit)?.Sample(b,ViewerFrame.Value,true);
                else motion.Apply(b,state,age);
            }
            // Ground the lowest sole using the actual pose, including knee flexion.
            if(freeWalk && Landscape!=null && !indoorWalk){
                footBlend=Mathf.MoveTowards(footBlend,altitude<=0?1:0,dt*13);
                if(speed<.046f || altitude>0)holding[0]=holding[1]=false;
                if(footBlend>0){
                    float stepSize=pace*Mathf.Clamp01(speed*4.3f);
                    Step(0,stepSize,fast,footBlend);Step(1,stepSize,fast,footBlend);
                }
            }else if(!hanging && altitude<=0){
                float bottom=10;
                for(int foot=7;foot<=12;foot+=5){
                    var t=b[foot];
                    float heel=t.TransformPoint(0,-.122f,-.081f).y;
                    float toe=t.TransformPoint(0,-.122f,.207f).y;
                    bottom=Mathf.Min(bottom,Mathf.Min(heel,toe));
                }
                b[0].position+=Vector3.up*Mathf.Clamp(root.position.y+.038f-bottom,-.16f,.15f);
            }
            if(portrait!=null && !victory){
                string key=act=="recover" && state!=null && state.trail>0?attack:act;
                if(key=="riposte")key="cross";
                if(key=="idle" || key=="recover")
                    key=altitude>0?"jump":plan.magnitude>3?"run":plan.magnitude>.25f?"walk":freeWalk?"stand":"idle";
                var catalog=ProductionMotion.Shared;
                string clipKey=ViewerFrame.HasValue?state?.lastHit:productionStrike;
                float normalized=catalog?catalog.SampleTime(clipKey,state,age,ViewerFrame):-1;
                if(normalized>=0)portrait.Set(clipKey,restartClip,false,normalized);
                else portrait.Set(key,restartClip,ViewerFrame.HasValue);
            }
            restartClip=false;resetPose=false;
            release=Mathf.Max(0,release-dt);stagger=Mathf.Max(0,stagger-dt);
            land=Mathf.Max(0,land-dt);climb=Mathf.Max(0,climb-dt);
        }
    }
}
