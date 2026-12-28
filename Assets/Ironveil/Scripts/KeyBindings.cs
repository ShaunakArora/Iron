using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Overlook {
    // The same saved bindings drive exploration, arena commands and both local players.
    public enum EdgeAction {
        Forward, Back, Left, Right, Punch, Kick, Grab, Guard, Dodge, Jump, Style,
        Interact, Map, OrbitLeft, OrbitRight, Pause, Remedy,
        P2Forward, P2Back, P2Left, P2Right, P2Punch, P2Kick, P2Grab, P2Guard, P2Dodge, P2Jump, P2Style, Inventory, Weapon, P2Weapon, Wind
    }
    public sealed class KeyBindings {
        public static readonly string[] Names={
            "Move forward","Move backward","Move left","Move right","Punch","Kick","Grab   ·   field stance","Guard   ·   counter",
            "Run   ·   dodge","Jump","Style / blade attack","Interact","Map   ·   journal","Orbit left","Orbit right",
            "Pause   ·   back","Use remedy",
            "Move forward","Move backward","Move left","Move right","Punch","Kick","Grab","Guard   ·   counter","Dodge","Jump","Style / blade attack","Inventory","Quests   ·   weapon art","Weapon art","Guiding wind"
        };
        static readonly KeyCode[] Defaults={
            KeyCode.W,KeyCode.S,KeyCode.A,KeyCode.D,KeyCode.F,KeyCode.G,KeyCode.H,KeyCode.R,KeyCode.LeftShift,KeyCode.Space,KeyCode.T,
            KeyCode.E,KeyCode.M,KeyCode.Z,KeyCode.C,KeyCode.Tab,KeyCode.B,
            KeyCode.UpArrow,KeyCode.DownArrow,KeyCode.LeftArrow,KeyCode.RightArrow,KeyCode.J,KeyCode.K,KeyCode.L,KeyCode.I,KeyCode.RightShift,KeyCode.O,KeyCode.U,KeyCode.V,KeyCode.Q,KeyCode.P,KeyCode.X
        };
        static readonly KeyCode[] Allowed=BuildAllowed();
        readonly KeyCode[] bindings=(KeyCode[])Defaults.Clone();
        const string Pref="ote.bindings.v1.";
        public int Count=>bindings.Length;
        public static bool Supported(KeyCode key)=>Array.IndexOf(Allowed,key)>=0;
        public KeyCode Get(EdgeAction action)=>bindings[(int)action];
        public static KeyCode Default(EdgeAction action)=>Defaults[(int)action];
        static KeyCode[] BuildAllowed(){
            var list=new List<KeyCode>();
            for(int n=(int)KeyCode.A;n<=(int)KeyCode.Z;n++)list.Add((KeyCode)n);
            for(int n=(int)KeyCode.Alpha0;n<=(int)KeyCode.Alpha9;n++)list.Add((KeyCode)n);
            list.AddRange(new[]{KeyCode.Space,KeyCode.Tab,KeyCode.LeftShift,KeyCode.RightShift,KeyCode.LeftControl,KeyCode.RightControl,
                KeyCode.UpArrow,KeyCode.DownArrow,KeyCode.LeftArrow,KeyCode.RightArrow,KeyCode.Return,KeyCode.Backspace,
                KeyCode.Comma,KeyCode.Period,KeyCode.Slash,KeyCode.Semicolon,KeyCode.Quote,KeyCode.LeftBracket,KeyCode.RightBracket,KeyCode.Minus,KeyCode.Equals});
            return list.ToArray();
        }
        // A duplicate swaps the old keys. Both P1 and P2 stay usable in Party.
        public string Assign(EdgeAction action,KeyCode key){
            if(!Supported(key))return "Choose a letter, number, arrow or supported editing key.";
            int index=(int)action,other=Array.IndexOf(bindings,key);
            if(other==index)return Names[index]+" unchanged";
            string result=Names[index]+" updated";
            if(other>=0){
                bindings[other]=bindings[index];
                result+=". "+(other>=(int)EdgeAction.P2Forward && other<(int)EdgeAction.Inventory || other==(int)EdgeAction.P2Weapon?"P2 ":"")+Names[other]+" swapped";
            }
            bindings[index]=key;return result;
        }
        public void Load(){
            var read=new KeyCode[bindings.Length];var unique=new HashSet<KeyCode>();
            for(int i=0;i<read.Length;i++){
                read[i]=(KeyCode)PlayerPrefs.GetInt(Pref+i,(int)Defaults[i]);
                if(!Supported(read[i]) || !unique.Add(read[i])){
                    // In v1.2 V may already be the player's custom key; keep all 28
                    // saved bindings and assign the appended action a free key.
                    if(i>=(int)EdgeAction.Inventory){
                        foreach(var candidate in Allowed)if(unique.Add(candidate)){read[i]=candidate;break;}
                    }else{Reset();return;}
                }
            }
            Array.Copy(read,bindings,read.Length);
        }
        public void Save(){
            for(int i=0;i<bindings.Length;i++)PlayerPrefs.SetInt(Pref+i,(int)bindings[i]);
            PlayerPrefs.Save();
        }
        public void Reset(){Array.Copy(Defaults,bindings,bindings.Length);}
        public static string Display(KeyCode key){
            string name=key.ToString();
            if(name.StartsWith("Alpha"))return name.Substring(5);
            switch(key){
                case KeyCode.LeftShift:return "L Shift"; case KeyCode.RightShift:return "R Shift";
                case KeyCode.LeftControl:return "L Ctrl";case KeyCode.RightControl:return "R Ctrl";
                case KeyCode.UpArrow:return "Up";case KeyCode.DownArrow:return "Down";
                case KeyCode.LeftArrow:return "Left";case KeyCode.RightArrow:return "Right";
                case KeyCode.Return:return "Enter";case KeyCode.Backspace:return "Backspace";
                case KeyCode.Comma:return ",";case KeyCode.Period:return ".";case KeyCode.Slash:return "/";
                case KeyCode.Semicolon:return ";";case KeyCode.Quote:return "'";case KeyCode.LeftBracket:return "[";
                case KeyCode.RightBracket:return "]";case KeyCode.Minus:return "-";case KeyCode.Equals:return "=";
                default:return name;
            }
        }
#if ENABLE_INPUT_SYSTEM
        static readonly Dictionary<KeyCode,Key> DeviceKeys=BuildDeviceKeys();
        static Dictionary<KeyCode,Key> BuildDeviceKeys(){
            var map=new Dictionary<KeyCode,Key>();
            foreach(var key in Allowed)map[key]=DeviceKey(key);
            map[KeyCode.Escape]=DeviceKey(KeyCode.Escape);
            return map;
        }
        static Key DeviceKey(KeyCode key){
            string name=key.ToString();
            if(name.StartsWith("Alpha"))name="Digit"+name.Substring(5);
            if(key==KeyCode.Return)name="Enter";
            if(key==KeyCode.Quote)name="Quote";
            if(key==KeyCode.BackQuote)name="Backquote";
            if(key==KeyCode.LeftControl)name="LeftCtrl";
            if(key==KeyCode.RightControl)name="RightCtrl";
            return Enum.TryParse<Key>(name,out var result)?result:Key.None;
        }
#endif
        public static bool Read(KeyCode key,bool down){
#if ENABLE_INPUT_SYSTEM
            var keyboard=Keyboard.current;
            if(keyboard==null || !DeviceKeys.TryGetValue(key,out var deviceKey) || deviceKey==Key.None)return false;
            var control=keyboard[deviceKey];
            return down?control.wasPressedThisFrame:control.isPressed;
#else
            return down?Input.GetKeyDown(key):Input.GetKey(key);
#endif
        }
        public bool Held(EdgeAction action)=>Read(Get(action),false);
        public bool Pressed(EdgeAction action)=>Read(Get(action),true);
        public string Label(EdgeAction action)=>Display(Get(action));
        public static KeyCode Capture(){
            foreach(var key in Allowed)if(Read(key,true))return key;
            return KeyCode.None;
        }
        public static bool BackendSupportsAll(){
#if ENABLE_INPUT_SYSTEM
            foreach(var key in Allowed)if(DeviceKey(key)==Key.None)return false;
#endif
            return true;
        }
        public bool Valid(){
            return bindings.Length==Names.Length && new HashSet<KeyCode>(bindings).Count==bindings.Length;
        }
    }
}
