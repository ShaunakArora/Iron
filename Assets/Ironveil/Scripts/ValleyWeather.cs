using UnityEngine;
using UnityEngine.Rendering;
namespace Overlook {
    public sealed partial class RoofDuel {
        float valleyHour=17.1f, rainAmount, rainTarget;
        int weatherMode;
        bool weatherActive, weatherPanel;
        Color savedSkyAmbient,savedEquator,savedGround;
        AmbientMode savedAmbientMode;
        ParticleSystem valleyRain;
        Material rainMaterial;
        static readonly string[] WeatherNames={"Dynamic","Clear","Rain","Mist"};
        void StartValleyWeather(){
            valleyHour=Mathf.Repeat(PlayerPrefs.GetFloat("ote.valley.hour",17.1f),24);
            weatherMode=Mathf.Clamp(PlayerPrefs.GetInt("ote.valley.weather",0),0,3);
            savedSkyAmbient=RenderSettings.ambientSkyColor;savedEquator=RenderSettings.ambientEquatorColor;savedGround=RenderSettings.ambientGroundColor;savedAmbientMode=RenderSettings.ambientMode;
            weatherActive=true;weatherPanel=false;rainAmount=0;
            if(!valleyRain){
                var obj=new GameObject("Valley rain");obj.SetActive(false);obj.transform.SetParent(transform,false);
                valleyRain=obj.AddComponent<ParticleSystem>();var main=valleyRain.main;
                main.playOnAwake=false;main.loop=true;main.startLifetime=.78f;main.startSpeed=0;main.startSize=.045f;main.startColor=new Color(.72f,.83f,.94f,.65f);main.maxParticles=900;main.simulationSpace=ParticleSystemSimulationSpace.World;
                var shape=valleyRain.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(17,1,17);
                var velocity=valleyRain.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=new ParticleSystem.MinMaxCurve(1.6f);velocity.y=new ParticleSystem.MinMaxCurve(-13f);velocity.z=new ParticleSystem.MinMaxCurve(.6f);
                var renderer=obj.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Stretch;renderer.lengthScale=5;renderer.velocityScale=.12f;renderer.shadowCastingMode=ShadowCastingMode.Off;
                var shader=Resources.Load<Shader>("ValleyRain");if(shader && shader.isSupported){rainMaterial=new Material(shader);renderer.sharedMaterial=rainMaterial;}else renderer.enabled=false;
            }
            valleyRain.gameObject.SetActive(true);valleyRain.Play();StartCinematicWorld();ApplyValleyWeather(0);
        }
        void StopValleyWeather(){
            if(!weatherActive)return;StopCinematicWorld();weatherActive=false;weatherPanel=false;windEnd=0;Shader.SetGlobalVector("_TrailWind",Vector4.zero);if(wind)wind.Clear();
            PlayerPrefs.SetFloat("ote.valley.hour",valleyHour);PlayerPrefs.SetInt("ote.valley.weather",weatherMode);PlayerPrefs.Save();
            if(valleyRain){valleyRain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);valleyRain.gameObject.SetActive(false);}
            RenderSettings.ambientMode=savedAmbientMode;RenderSettings.ambientSkyColor=savedSkyAmbient;RenderSettings.ambientEquatorColor=savedEquator;RenderSettings.ambientGroundColor=savedGround;
            Shader.SetGlobalFloat("_ValleyWet",0);Shader.SetGlobalFloat("_ValleyWeatherEnabled",0);
        }
        void ApplyValleyWeather(float dt){
            if(!weatherActive || !cam)return;
            valleyHour=Mathf.Repeat(valleyHour+dt/60f,24f);
            float phase=(valleyHour-6)*Mathf.PI/12f;
            float daylight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.13f,.22f,Mathf.Sin(phase)));
            float twilight=Mathf.Clamp01(1-Mathf.Abs(Mathf.Sin(phase))*3);
            float pattern=Mathf.PerlinNoise(valleyHour*.32f,8.4f);
            rainTarget=weatherMode==2?1:weatherMode==0?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.53f,.72f,pattern)):0;
            rainAmount=Mathf.MoveTowards(rainAmount,rainTarget,dt*.23f);
            float mist=weatherMode==3?1:rainAmount*.72f;
            Vector3 direction=new Vector3(-Mathf.Cos(phase)*.8f,Mathf.Max(.12f,Mathf.Abs(Mathf.Sin(phase))),.35f).normalized;
            Color sky=Color.Lerp(new Color(.045f,.075f,.14f),new Color(.55f,.72f,.89f),daylight);
            sky=Color.Lerp(sky,new Color(.91f,.63f,.40f),twilight*daylight*.64f);
            sky=Color.Lerp(sky,new Color(.34f,.40f,.46f)*Mathf.Lerp(.3f,1,daylight),mist*.8f);
            if(worldSun){worldSun.transform.rotation=Quaternion.LookRotation(-direction);worldSun.color=Color.Lerp(new Color(.45f,.61f,1),Color.Lerp(Color.white,new Color(1,.72f,.43f),twilight),daylight);worldSun.intensity=Mathf.Lerp(.30f,2.25f,daylight)*(1-rainAmount*.65f);}
            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=sky*1.03f;RenderSettings.ambientEquatorColor=sky*.72f;RenderSettings.ambientGroundColor=sky*.47f;
            RenderSettings.fogColor=sky;RenderSettings.fogDensity=Mathf.Lerp(VisualTier==0?.0018f:.00075f,.008f,mist);
            cam.backgroundColor=sky;
            Shader.SetGlobalFloat("_ValleyWeatherEnabled",1);Shader.SetGlobalFloat("_ValleyWet",rainAmount);
            Shader.SetGlobalVector("_ValleySun",new Vector4(direction.x,direction.y,direction.z,daylight));Shader.SetGlobalColor("_ValleySky",sky);Shader.SetGlobalFloat("_ValleyMist",mist);
            if(valleyRain){valleyRain.transform.position=cam.transform.position+Vector3.up*9;var emission=valleyRain.emission;emission.rateOverTime=rainAmount*(Application.isMobilePlatform || Application.platform==RuntimePlatform.WebGLPlayer?220:650);}
        }
        string ValleyClock(){int h=(int)valleyHour;int m=(int)((valleyHour-h)*60);return h.ToString("00")+":"+m.ToString("00")+"   ·   "+(rainAmount>.3f?"RAIN":weatherMode==3?"MIST":valleyHour<6 || valleyHour>=19?"NIGHT":"CLEAR");}
        void WeatherHUD(){
            float x=W-246;
            if(Button(x+114,288,108,36,ValleyClock())){weatherPanel=true;worldVelocityReset();worldTouch=Vector2.zero;}
        }
        void WeatherPopup(){
            RectFill(0,0,W,H,Tint);
            float y=H*.5f-108;float a=W*.5f-216;
            RectFill(a,y,432,208,Ink);Type(a+16,y+7,278,30,"Weather",18,Paper,true);
            if(Button(a+320,y+5,96,32,"Close")){weatherPanel=false;return;}
            for(int i=0;i<4;i++)if(Button(a+16+(i%2)*199,y+44+(i/2)*45,190,40,WeatherNames[i],weatherMode==i))weatherMode=i;
            if(Button(a+16,y+144,125,45,"Golden hour")){valleyHour=17.1f;weatherMode=1;}
            if(Button(a+149,y+144,125,45,"Noon"))valleyHour=12;
            if(Button(a+282,y+144,125,45,"Night"))valleyHour=21;
        }
    }
}
