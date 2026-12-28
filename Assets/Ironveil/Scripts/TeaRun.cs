using UnityEngine;
namespace Overlook {
    public sealed partial class RoofDuel {
        bool carrying;
        float tea;
        Transform cup;
        void SetCup(bool on){
            carrying=on;tea=1;
            if(explorer!=null)explorer.Cup=on;
            if(!cup && on && teaBowl)cup=Instantiate(teaBowl,village,false).transform;
            if(cup)cup.gameObject.SetActive(on);
        }
        void LateUpdate(){
            if(shuttingDown || !inWorld || !carrying || !cup || explorer==null || !explorer.HandBone)return;
            cup.position=explorer.HandBone.TransformPoint(.012f,-.40f,.065f)+Vector3.up*.084f;
            cup.rotation=Quaternion.Euler(0,worldYaw,0);

        }
        void CheckCup(float dt,bool jump,Vector3 before){
            if(!carrying || journal)return;
            float loss=Mathf.Max(0,walkVelocity.magnitude-2.5f)*dt*.14f;
            if(jump && worldY<=0)loss+=.55f;
            if(before.sqrMagnitude>1 && walkVelocity.sqrMagnitude>1)
                loss+=Mathf.Max(0,Vector3.Angle(before,walkVelocity)-dt*75)*.0016f;
            tea-=loss;
            if(tea<=0){
                SetCup(false);teaRetry=true;worldNotice="The bowl is empty. Return to Ren to refill it.";noticeUntil=Time.unscaledTime+5;
            }
        }
        void CupOverlay(){
            if(!carrying)return;
            RectFill(24,194,480,9,Panel);RectFill(24,194,480*tea,9,Lime);
        }
    }
}
