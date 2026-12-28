using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Overlook {
    public sealed partial class RoofDuel {
        float lastFieldTouch=-10;
        Rect RemedyRect()=>new Rect(W*.5f-102,H-74,204,46);
        Rect FieldMoveRect(int i){
            return i==0?new Rect(86,H-170,68,58):new Rect(16+70*(i-1),H-107,68,58);
        }
        Rect FieldActionRect(int i){
            return new Rect(W-284+(i%3)*90,i<3?H-218:H-148,84,i<3?62:70);
        }
        void FieldTouchPoint(Vector2 pixel,bool begin,ref Vector2 motion,ref bool jump){
            Vector2 pos=ToHUD(pixel);
            if(FieldMoveRect(0).Contains(pos))motion.y+=1;
            if(FieldMoveRect(1).Contains(pos))motion.x-=1;
            if(FieldMoveRect(2).Contains(pos))motion.y-=1;
            if(FieldMoveRect(3).Contains(pos))motion.x+=1;
            if(FieldActionRect(1).Contains(pos))fieldTouchGuard=true;
            if(!begin)return;
            if(RemedyRect().Contains(pos))UseRemedy();
            if(FieldActionRect(0).Contains(pos))fieldDashPressed=true;
            if(FieldActionRect(1).Contains(pos))fieldGuardPressed=true;
            if(FieldActionRect(2).Contains(pos))jump=true;
            if(FieldActionRect(3).Contains(pos))QueueField("jab");
            if(FieldActionRect(4).Contains(pos))QueueField("kick");
            if(FieldActionRect(5).Contains(pos))QueueField("special");
        }
        void FieldTouch(ref Vector3 target,ref bool jump){
            fieldTouching=false;fieldTouchGuard=false;
            Vector2 motion=Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            if(Touchscreen.current!=null)foreach(var finger in Touchscreen.current.touches){
                if(!finger.press.isPressed)continue;
                fieldTouching=true;FieldTouchPoint(finger.position.ReadValue(),finger.press.wasPressedThisFrame,ref motion,ref jump);
            }
#else
            foreach(Touch finger in Input.touches){
                if(finger.phase==TouchPhase.Ended || finger.phase==TouchPhase.Canceled)continue;
                fieldTouching=true;FieldTouchPoint(finger.position,finger.phase==TouchPhase.Began,ref motion,ref jump);
            }
#endif
            if(fieldTouching){lastFieldTouch=Time.unscaledTime;target=Quaternion.Euler(0,worldYaw,0)*new Vector3(motion.x,0,motion.y).normalized*3.6f;}
        }
        void FieldTouchButtons(){
            bool direct=fieldTouching || Time.unscaledTime-lastFieldTouch<.18f;
            string[] move={"UP","LEFT","DOWN","RIGHT"};
            for(int i=0;i<4;i++){
                var r=FieldMoveRect(i);
                if(direct){
                    RectFill(r.x,r.y,r.width,r.height,Panel);Center(r.x,r.y,r.width,r.height,move[i],16,Paper);
                }else if(GUI.RepeatButton(r,move[i])){
                    if(i==0)worldTouch.y=1;if(i==1)worldTouch.x=-1;if(i==2)worldTouch.y=-1;if(i==3)worldTouch.x=1;
                }
            }
            string[] actions={"Dodge","Guard","Jump","Punch","Kick","Style"};
            for(int i=0;i<6;i++){
                var r=FieldActionRect(i);
                if(direct){
                    RectFill(r.x,r.y,r.width,r.height,i==3?Lime:Panel);
                    Center(r.x,r.y,r.width,r.height,actions[i],16,i==3?Ink:Paper);
                }else if(Button(r.x,r.y,r.width,r.height,actions[i],i==3)){
                    if(i==0)fieldDashPressed=true;if(i==1)fieldGuardPressed=true;if(i==2)worldJump=true;
                    if(i==3)QueueField("jab");if(i==4)QueueField("kick");if(i==5)QueueField("special");
                }
            }
        }
    }
}
