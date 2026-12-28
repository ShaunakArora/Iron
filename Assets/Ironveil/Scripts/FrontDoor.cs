using UnityEngine;
namespace Overlook {
    public sealed partial class RoofDuel {
        Texture2D fade;
        int qualityMode;
        static readonly string[] Presets={"Mobile High","Mobile Ultra","PC Cinematic"};
        void ApplyGraphics(int index){
            qualityMode=Mathf.Clamp(index,0,2);
            bool low=qualityMode==0;
            Application.targetFrameRate=low?30:60;
            QualitySettings.lodBias=low? .85f:qualityMode==1?1.35f:2.1f;
            QualitySettings.shadowDistance=low?24:qualityMode==1?48:86;
            QualitySettings.anisotropicFiltering=low?AnisotropicFiltering.Enable:AnisotropicFiltering.ForceEnable;
            cam.allowHDR=!low;cam.allowMSAA=!low;
            if(worldSun)worldSun.shadows=low?LightShadows.Hard:LightShadows.Soft;
            if(valley!=null){lush=!low;valley.Detail(lush);}
        }
        void TitleBackdrop(bool dim){
            if(titleArt){
                var safe=Viewport;
                GUI.DrawTexture(new Rect(-safe.x/Scale,(safe.yMax-Screen.height)/Scale,Screen.width/Scale,Screen.height/Scale),titleArt,ScaleMode.ScaleAndCrop);
            }
            else RectFill(0,0,W,H,Ink);
            if(dim)RectFill(0,0,W,H,new Color(.012f,.024f,.028f,.78f));
            else if(W/H<1.5f)Fade(0,0,W*.9f,H);
        }
        void Fade(float x,float y,float w,float h){
            if(!fade){
                fade=new Texture2D(128,1,TextureFormat.RGBA32,false);
                fade.wrapMode=TextureWrapMode.Clamp;
                for(int i=0;i<128;i++)fade.SetPixel(i,0,new Color(.025f,.044f,.045f,.95f*(1-Mathf.SmoothStep(0,1,i/127f))));
                fade.Apply();
            }
            GUI.DrawTexture(new Rect(x,y,w,h),fade);
        }
        void Diamond(float x,float y,float edge,Color c){
            var old=GUI.matrix;GUIUtility.RotateAroundPivot(45,new Vector2(x,y));
            RectFill(x-edge*.5f,y-edge*.5f,edge,edge,c);GUI.matrix=old;
        }
        bool MenuLink(float x,float y,float w,string text,bool first){
            var r=new Rect(x-10,y,w,54);
            bool hot=r.Contains(Event.current.mousePosition);
            if(hot || first){
                Fade(x-16,y,w,54);
                RectFill(x+26,y+52,w*.67f,1,new Color(.88f,.73f,.49f,hot? .8f:.32f));
                Diamond(x+6,y+28,hot?12:8,Lime);
                Diamond(x+6,y+28,4,Ink);
            }
            Type(x+(hot?39:29),y-1,w-42,54,text,hot?34:31,hot || first?Lime:Paper,true);
            return GUI.Button(r,GUIContent.none,GUIStyle.none);
        }
        void FrontDoor(float x,float y){
            TitleBackdrop(false);
            if(quitConfirm || quitWeb){QuitPanel();return;}
            float l=Mathf.Max(56,W*.077f),t=(H-610)*.5f;
            Type(l+5,t+32,530,29,"T H E    F O U R    P A T H S",16,Lime,true);
            Type(l-1,t+52,620,107,"IRONVEIL",85,Paper,true);
            RectFill(l+4,t+168,307,1,Lime);Diamond(l+320,t+168,6,Lime);
            if(MenuLink(l,t+199,370,"Story",true)){Switch(Page.Story);return;}
            if(MenuLink(l,t+258,370,"Local versus",false)){Switch(Page.Party);return;}
            if(MenuLink(l,t+317,370,"Multiplayer",false)){Switch(Page.Online);return;}
            if(MenuLink(l,t+376,370,"Training",false)){Switch(Page.Practice);return;}
            if(MenuLink(l,t+435,370,"Ronin loadout",false)){Switch(Page.Locker);return;}
            if(MenuLink(l,t+491,370,"Quit",false)){quitConfirm=true;return;}
            RectFill(l,t+548,425,1,new Color(.87f,.76f,.59f,.45f));
            if(Button(l,t+559,151,45,"Achievements")){Switch(Page.Awards);return;}
            if(Button(l+160,t+559,124,45,"Controls")){Switch(Page.Controls);return;}
            if(Button(l+293,t+559,132,45,"Settings")){Switch(Page.Settings);return;}
            if(Button(l+434,t+559,124,45,"Credits")){creditsScroll=Vector2.zero;Switch(Page.Credits);return;}
        }
    }
}
