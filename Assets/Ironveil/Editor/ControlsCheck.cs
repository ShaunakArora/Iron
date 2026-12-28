using System;
using UnityEngine;
using UnityEditor;

namespace Overlook {
    public static class ControlsCheck {
        [MenuItem("Ironveil/5 - Check controls")]
        static void Check(){
            var keys=new KeyBindings();
            bool ok=keys.Valid() && keys.Count==Enum.GetValues(typeof(EdgeAction)).Length &&
                KeyBindings.BackendSupportsAll();
            // Fresh test instance only. Never overwrite the player's saved preferences.
            var punch=keys.Get(EdgeAction.Punch);
            var p2=keys.Get(EdgeAction.P2Punch);
            keys.Assign(EdgeAction.Punch,p2);
            ok &= keys.Get(EdgeAction.Punch)==p2 && keys.Get(EdgeAction.P2Punch)==punch && keys.Valid();
            keys.Assign(EdgeAction.Punch,KeyCode.Escape);
            ok &= keys.Get(EdgeAction.Punch)==p2;
            keys.Reset();
            for(int i=0;i<keys.Count;i++)
                ok &= keys.Get((EdgeAction)i)==KeyBindings.Default((EdgeAction)i);
            if(!ok)Debug.LogError("Control binding validation failed.");
            EditorUtility.DisplayDialog("Controls",ok?"Default keys, input mappings, duplicate-key swaps and reset passed.":"Check the Unity Console.","OK");
        }
    }
}
