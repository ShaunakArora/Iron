using UnityEngine;
namespace Overlook {
    public sealed partial class RoofDuel {
        ValleyMesh valley;
        Transform court;
        Material oldSky,dawnSky;
        bool inTrial;
        bool lush;
        float tilt=13;
        float Ground(Vector3 p)=>valley.Ground(p.x,p.z);
        void BuildVillage(){
            ReadCoursePoints();
            village=SkyDeck.Pivot(transform,"Four Paths Valley",Vector3.zero);
            if(authoredLandscape){
                authoredLandscape.SetParent(village,false);authoredLandscape.gameObject.SetActive(true);
                PrepareWorldGeometry(authoredLandscape);Physics.SyncTransforms();
                var residents=deck.Cast.residents;
                TraderSite=FlatPoint(residents[5],TraderSite);
                for(int i=0;i<3;i++)PatrolHomes[i]=FlatPoint(residents[i+7],PatrolHomes[i]);
            }
            valley=new ValleyMesh(authoredLandscape,solid);
            lush=PlayerPrefs.GetInt("ote.grass",qualityMode==0?0:1)==1;
            valley.Detail(lush);
            var skyShader=Resources.Load<Shader>("EdgeHorizon");
            if(skyShader && skyShader.isSupported)dawnSky=new Material(skyShader);
            for(int i=0;i<4;i++){
                var s=ScrollSites[i];
                
                scrollMarkers.Add(scrollAnchors[i]);
            }
            mentor=new Boxer(deck,village,1,2,true,false,"Ren");
            mentor.Set(new Fighter{x=MasterSite.x,z=MasterSite.z,fx=0,fz=-1,action="idle"},true);
            mentor.GroundLevel=Ground(MasterSite);
            if(authoredHorse)StableSite=Bank(authoredHorse.position.x,authoredHorse.position.z);
            BuildSupplies();BuildHalls();BuildAnimals();BuildFerry();BuildPatrols();
            valley.Elevation=(x,z)=>IsHub(Bank(x,z))?valley.HubGround(x,z):ReachGround(x,z);
            court=authoredArena;
            court.gameObject.SetActive(false);
        }
        void Dawn(){
            oldSky=RenderSettings.skybox;
            if(dawnSky){SetPanoramas();RenderSettings.skybox=dawnSky;cam.clearFlags=CameraClearFlags.Skybox;}
            cam.farClipPlane=VisualTier==0?1800:4500;
            foreach(var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if(l.type==LightType.Directional){worldSun=l;break;}
            if(worldSun){
                worldSun.shadows=qualityMode==0?LightShadows.Hard:LightShadows.Soft;
                oldSunColor=worldSun.color;oldSunIntensity=worldSun.intensity;oldSunRotation=worldSun.transform.rotation;
                worldSun.color=SkyDeck.Hex("FFDBA2");worldSun.intensity=2.1f;
                worldSun.transform.rotation=Quaternion.LookRotation(new Vector3(.5f,-.43f,-.8f));
            }
            cam.backgroundColor=SkyDeck.Hex("EFDAC2");RenderSettings.fogColor=cam.backgroundColor;
            RenderSettings.fogStartDistance=14;RenderSettings.fogEndDistance=123;
        }
        void Dusk(){
            if(worldSun){worldSun.color=oldSunColor;worldSun.intensity=oldSunIntensity;worldSun.transform.rotation=oldSunRotation;}
            RenderSettings.skybox=oldSky;
            if(cam){
                cam.clearFlags=CameraClearFlags.SolidColor;cam.farClipPlane=140;
                cam.backgroundColor=SkyDeck.Hex("E7AC93");cam.fieldOfView=44;
            }
            RenderSettings.fogColor=SkyDeck.Hex("E1A18C");
            RenderSettings.fogStartDistance=18;RenderSettings.fogEndDistance=115;
        }
        void StartCourt(){
            if(inTrial || !village)return;
            inTrial=true;deck.Visible(false);village.gameObject.SetActive(true);
            ferryStage.gameObject.SetActive(false);if(hallStage)hallStage.gameObject.SetActive(false);if(horse!=null)horse.root.gameObject.SetActive(false);foreach(var animal in deer)if(animal!=null)animal.root.gameObject.SetActive(false);if(supplyStage)supplyStage.gameObject.SetActive(false);if(patrolStage)patrolStage.gameObject.SetActive(false);
            explorer.root.gameObject.SetActive(false);mentor.root.gameObject.SetActive(false);
            foreach(var m in scrollMarkers)m.gameObject.SetActive(false);
            village.localPosition=new Vector3(0,-13,17);
            court.gameObject.SetActive(true);Dawn();
        }
        void EndCourt(){
            if(!inTrial)return;inTrial=false;
            village.localPosition=Vector3.zero;village.gameObject.SetActive(false);
            mentor.root.gameObject.SetActive(true);
            court.gameObject.SetActive(false);deck.Visible(true);Dusk();
        }
        void WorldCamera(bool snap){
            if(!cam || explorer==null || !explorer.root)return;
            if(snap)ResetCinematicMotion();
            Vector3 dir=Quaternion.Euler(tilt,worldYaw,0)*Vector3.forward;
            Vector3 focus=explorer.root.position+Vector3.up*1.41f;
            float distance=mounted?5.9f:4.1f;
            if(FieldActive && !steadyView){
                Vector3 rival=valley.At(patrols[fieldEnemy].pos)+Vector3.up*1.2f;
                focus+=Vector3.ClampMagnitude((rival-focus)*.29f,1.05f);distance=4.9f;
            }
            int samples=Mathf.CeilToInt(distance/.19f);
            for(int j=1;j<=samples;j++){
                var p=focus-dir*(j*.19f);
                bool obstruction=p.y<Ground(p)+.26f || !VisibleClear(p,.18f,0f);
                
                if(obstruction){distance=Mathf.Max(.64f,(j-1)*.19f);break;}
            }
            Vector3 goal=focus-dir*distance;
            float t=snap || distance<3.9f?1:1-Mathf.Exp(-15*Time.deltaTime);
            cam.transform.position=Vector3.Lerp(cam.transform.position,goal,t);
            cam.transform.rotation=Quaternion.LookRotation(focus+dir*.45f-cam.transform.position);
        }
    }
}
