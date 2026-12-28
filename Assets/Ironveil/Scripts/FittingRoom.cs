using UnityEngine;
namespace Overlook {
    // The private presentation set stays out of the network and valley scenes.
    public sealed partial class RoofDuel {
        Transform stage;
        Color savedBackdrop;
        Light keyLight;
        Quaternion stageOldAim;
        float stageOldPower;
        Color stageOldTint;
        void Stage(bool show){
            if(!show){
                if(!stage || !stage.gameObject.activeSelf)return;
                stage.gameObject.SetActive(false);deck.Visible(true);if(cam)cam.backgroundColor=savedBackdrop;
                if(keyLight){
                    keyLight.transform.rotation=stageOldAim;keyLight.color=stageOldTint;
                    keyLight.intensity=stageOldPower;keyLight=null;
                }
                return;
            }
            if(stage && stage.gameObject.activeSelf)return;
            if(!stage)stage=SkyDeck.Pivot(transform,"Wardrobe lights",Vector3.zero);
            savedBackdrop=cam.backgroundColor;cam.backgroundColor=SkyDeck.Hex("10171E");
            deck.Visible(false);stage.gameObject.SetActive(true);
            foreach(var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if(l.type==LightType.Directional){keyLight=l;break;}
            if(keyLight){
                stageOldAim=keyLight.transform.rotation;stageOldTint=keyLight.color;stageOldPower=keyLight.intensity;
                keyLight.color=SkyDeck.Hex("FFE4BC");keyLight.intensity=1.83f;
            }
        }
        void ReleaseStage(){
            if(keyLight){
                keyLight.transform.rotation=stageOldAim;keyLight.color=stageOldTint;keyLight.intensity=stageOldPower;
            }
        }
    }
}
