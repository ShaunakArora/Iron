using UnityEngine;

namespace Overlook {
    public sealed partial class RoofDuel {
        readonly KeyBindings bindings=new KeyBindings();
        bool mouseCombat=true;
        int controlsTab,rebinding=-1,bindFrame;
        string bindStatus="";
        bool bindReset;
        bool Held(EdgeAction a)=>bindings.Held(a);
        bool Pressed(EdgeAction a)=>bindings.Pressed(a);
        float Axis(EdgeAction positive,EdgeAction negative)=>(Held(positive)?1:0)-(Held(negative)?1:0);
        bool BackPressed()=>KeyBindings.Read(KeyCode.Escape,true) || Pressed(EdgeAction.Pause);
        string Bind(EdgeAction a)=>bindings.Label(a);
        string ActionKey(EdgeAction a,bool second,bool phone,string touchName){
            return phone?touchName:Bind(second?(EdgeAction)((int)EdgeAction.P2Forward+(int)a):a);
        }
        void LoadBindings(){
            bindings.Load();mouseCombat=PlayerPrefs.GetInt("ote.mousecombat",1)==1;
        }
        void CaptureBinding(){
            if(page!=Page.Controls)return;
            if(rebinding<0){
                if(BackPressed())Switch(Page.Home);
                return;
            }
            if(Time.frameCount<=bindFrame)return;
            if(KeyBindings.Read(KeyCode.Escape,true)){
                rebinding=-1;bindStatus="Change cancelled";return;
            }
            var key=KeyBindings.Capture();if(key==KeyCode.None)return;
            bindStatus=bindings.Assign((EdgeAction)rebinding,key);bindings.Save();rebinding=-1;
        }
        void DrawBindingRow(float x,float y,float w,EdgeAction action){
            bool active=rebinding==(int)action;
            RectFill(x,y,w,35,Panel);
            Type(x+12,y,w-150,35,KeyBindings.Names[(int)action],16,Paper);
            if(Button(x+w-138,y+2,129,31,active?"Press key...":Bind(action),active)){
                rebinding=(int)action;bindFrame=Time.frameCount;bindReset=false;bindStatus="Esc cancels";GUIUtility.keyboardControl=0;
            }
        }
        void ControlsPanel(float x,float y){
            if(Button(x,y,229,46,"Player 1",controlsTab==0)){controlsTab=0;rebinding=-1;}
            if(Button(x+241,y,229,46,"Player 2",controlsTab==1)){controlsTab=1;rebinding=-1;}
            if(Button(x+482,y,229,46,"Combos",controlsTab==2)){controlsTab=2;rebinding=-1;}
            if(Button(x+723,y,229,46,"Touch and pads",controlsTab==3)){controlsTab=3;rebinding=-1;}
            if(controlsTab<=1){
                int first=controlsTab==0?0:(int)EdgeAction.P2Forward;
                int count=controlsTab==0?20:12;
                int rows=(count+1)/2;
                for(int i=0;i<count;i++){
                    int col=i/rows,row=i%rows;
                    EdgeAction action=controlsTab==0 && i==19?EdgeAction.Wind:controlsTab==0 && i==17?EdgeAction.Inventory:controlsTab==0 && i==18?EdgeAction.Weapon:controlsTab==1 && i==11?EdgeAction.P2Weapon:(EdgeAction)(first+i);
                    DrawBindingRow(x+col*489,y+55+row*35,472,action);
                }
                float by=y+443;
                if(controlsTab==0){
                    if(Button(x,by,282,42,mouseCombat?"Arena mouse attacks: on":"Arena mouse attacks: off")){
                        mouseCombat=!mouseCombat;PlayerPrefs.SetInt("ote.mousecombat",mouseCombat?1:0);PlayerPrefs.Save();
                    }
                }
                if(Button(x+294,by,230,42,bindReset?"Confirm reset":"Reset defaults")){
                    if(bindReset){bindings.Reset();bindings.Save();rebinding=-1;bindStatus="Default keys restored";bindReset=false;mouseCombat=true;PlayerPrefs.SetInt("ote.mousecombat",1);PlayerPrefs.Save();}
                    else bindReset=true;
                }
                if(bindReset && Button(x+535,by,115,42,"Cancel"))bindReset=false;
                Type(x,y+410,950,30,bindStatus==""?"Select a key to change it. Duplicate keys swap. Esc always goes back.":bindStatus,15,Blue);
            }else if(controlsTab==2){
                string f=Bind(EdgeAction.Punch),g=Bind(EdgeAction.Kick),j=Bind(EdgeAction.Jump);
                string[] moves={"Cross","Hook","Sweep","Power kick","Flying kick","Air punch","Return cross","Style (offline blade / online signature)","Weapon art   ·   50 focus","Reverse grab"};
                string[] sequence={f+" + "+f,f+" + "+f+" + "+f,f+" + "+g,f+" + "+f+" + "+g,j+" + "+g,j+" + "+f,
                    Bind(EdgeAction.Dodge)+" then "+f,Bind(EdgeAction.Style),Bind(EdgeAction.Weapon),Bind(EdgeAction.Guard)};
                for(int i=0;i<moves.Length;i++){
                    float a=x+(i%2)*489,b=y+65+(i/2)*72;
                    RectFill(a,b,472,62,Panel);Type(a+14,b+4,443,25,moves[i],18,Paper,true);
                    Type(a+14,b+30,443,28,sequence[i],17,Blue);
                }
                Type(x,y+425,950,30,"Training primary attack uses the blade. Offline Style also uses the blade. Weapon art costs 50 focus.",16,Grey);
                Type(x,y+458,950,29,"Patrols   •   "+Bind(EdgeAction.Grab)+" changes stance. Match the hint to break posture. Tap guard just before impact to deflect.",16,Grey);
            }else{
                Type(x,y+68,950,40,"Touch and gamepads",23,Paper,true);
                Paragraph(x,y+122,950,100,"Explore using the direction and turn buttons. In arena fights drag the left stick and tap the action buttons. In field fights use the direction pad and action buttons together.",19,Paper);
                Paragraph(x,y+232,950,80,"Local Versus supports two keyboard layouts or two gamepads. Stick to move, west to punch, north to kick, south to jump, east to throw. LB guard, RB dodge, LT signature, RT weapon.",18,Grey);
                if(Button(x,y+341,335,52,touch?"Touch controls enabled":"Keyboard controls enabled",touch)){
                    touch=!touch;PlayerPrefs.SetInt("ote.touch",touch?1:0);PlayerPrefs.Save();
                }
            }
        }
    }
}
