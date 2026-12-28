using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace Overlook {
    public sealed partial class RoofDuel {
        Volume cinematicVolume;
        VolumeProfile cinematicProfile;
        MotionBlur cinematicBlur;
        ColorAdjustments cinematicGrade;
        Tonemapping cinematicTone;
        UniversalAdditionalCameraData cinematicCamera;
        bool formerPostProcessing, formerFog;
        FogMode formerFogMode;
        float formerFogDensity;
        Quaternion lastCinematicRotation;
        bool cinematicReady;
        int VisualTier => Application.isMobilePlatform || Application.platform==RuntimePlatform.WebGLPlayer?Mathf.Min(qualityMode,1):qualityMode;
        void StartCinematicWorld(){
            if(!cam)return;
            formerFog=RenderSettings.fog;formerFogMode=RenderSettings.fogMode;formerFogDensity=RenderSettings.fogDensity;
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
            cinematicCamera=cam.GetUniversalAdditionalCameraData();
            formerPostProcessing=cinematicCamera.renderPostProcessing;
            var obj=new GameObject("World color and camera finish");obj.transform.SetParent(transform,false);
            cinematicVolume=obj.AddComponent<Volume>();cinematicVolume.isGlobal=true;cinematicVolume.priority=75;
            cinematicProfile=ScriptableObject.CreateInstance<VolumeProfile>();
            cinematicVolume.sharedProfile=cinematicProfile;
            cinematicBlur=cinematicProfile.Add<MotionBlur>(false);
            cinematicBlur.intensity.Override(0);cinematicBlur.clamp.Override(.025f);cinematicBlur.active=false;
            cinematicGrade=cinematicProfile.Add<ColorAdjustments>(false);
            cinematicGrade.contrast.Override(6);cinematicGrade.saturation.Override(-7);cinematicGrade.postExposure.Override(.10f);
            cinematicGrade.colorFilter.Override(new Color(1,.965f,.91f));
            cinematicTone=cinematicProfile.Add<Tonemapping>(false);cinematicTone.mode.Override(TonemappingMode.Neutral);
            cinematicReady=false;lastCinematicRotation=cam.transform.rotation;
            UpdateCinematicTier();
        }
        void UpdateCinematicTier(){
            Shader.SetGlobalFloat("_IronveilVisualQuality",VisualTier);
            if(!cinematicVolume || !cinematicCamera)return;
            cinematicVolume.enabled=VisualTier>0;
            cinematicCamera.renderPostProcessing=VisualTier>0 || formerPostProcessing;
            cinematicBlur.active=false;
            cinematicTone.active=VisualTier==2;
        }
        void StopCinematicWorld(){
            if(cinematicCamera)cinematicCamera.renderPostProcessing=formerPostProcessing;
            if(cinematicVolume){cinematicVolume.enabled=false;Destroy(cinematicVolume.gameObject);}
            if(cinematicProfile){foreach(var c in cinematicProfile.components)if(c)Destroy(c);Destroy(cinematicProfile);}
            cinematicCamera=null;cinematicVolume=null;cinematicProfile=null;cinematicBlur=null;cinematicTone=null;cinematicGrade=null;
            RenderSettings.fog=formerFog;RenderSettings.fogMode=formerFogMode;RenderSettings.fogDensity=formerFogDensity;
            cinematicReady=false;
        }
        void ResetCinematicMotion(){
            cinematicReady=false;if(cinematicBlur){cinematicBlur.active=false;cinematicBlur.intensity.value=0;}
        }
        void CinematicLateTick(){
            if(!weatherActive || !cinematicVolume || !cam)return;
            bool playable=inWorld && indoor<0 && !questDrawer && !worldControls && !journal && !bagOpen && !weatherPanel && !supplyShop && ferryDialog<0 && !reachMap && !waitingPass && !fieldSuspended;
            float dt=Mathf.Max(.001f,Time.unscaledDeltaTime);
            float spin=cinematicReady?Quaternion.Angle(lastCinematicRotation,cam.transform.rotation)/dt:0;
            lastCinematicRotation=cam.transform.rotation;cinematicReady=true;
            float sprint=playable?Mathf.InverseLerp(mounted?7:3.1f,mounted?11:5.65f,walkVelocity.magnitude):0;
            bool effects=playable && VisualTier==2 && !steadyView;
            float target=effects?Mathf.Max(sprint*.15f,Mathf.InverseLerp(25,125,spin)*.20f):0;
            cinematicBlur.intensity.value=Mathf.Lerp(cinematicBlur.intensity.value,target,1-Mathf.Exp(-9*dt));
            cinematicBlur.active=effects && cinematicBlur.intensity.value>.008f;
            if(playable)cam.fieldOfView=Mathf.Lerp(cam.fieldOfView,55+(effects?sprint*3:0),1-Mathf.Exp(-5*dt));
        }
    }
}
