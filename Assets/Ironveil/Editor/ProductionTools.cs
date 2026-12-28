using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Overlook {
    public static class ProductionTools {
        const string Root="Assets/Ironveil/";
        const string Main=Root+"World/MainMenu.unity";
        const string Valley=Root+"World/FourPathsValley.unity";
        [MenuItem("Ironveil/Open Main Menu")]
        public static void OpenMain()=>Open(Main);
        [MenuItem("Ironveil/Open Blade Terrace (training)")]
        public static void OpenTraining()=>Open(Root+"World/Stages/BladeTerrace.unity");
        static void Open(string scene){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(scene);
        }
        [MenuItem("Ironveil/Open shared world prefab")]
        static void World(){
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"World/World.prefab");
            if(asset)AssetDatabase.OpenAsset(asset);
        }
        [MenuItem("Ironveil/Select combat motion catalog")]
        static void Motions(){
            Selection.activeObject=AssetDatabase.LoadAssetAtPath<ProductionMotion>(Root+"Resources/CombatMotion.asset");
            EditorGUIUtility.PingObject(Selection.activeObject);
        }
        [MenuItem("Ironveil/Production preflight")]
        static void Check(){
            var notes=new List<string>();
            var manifest=System.IO.File.ReadAllText("Packages/manifest.json");
            if(manifest.Contains("com.unity."+"toonshader"))notes.Add("Remove the incompatible imported shader and its installer before continuing.");
            var motions=ProductionMotion.Shared;
            if(!motions || !motions.controller || !motions.humanoidDriver)notes.Add("Missing imported animation driver or controller.");
            else {
                var animator=motions.humanoidDriver.GetComponent<Animator>();
                if(!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)notes.Add("The imported driver needs a valid Humanoid Avatar.");
                foreach(var move in motions.moves)if(move==null || !move.clip || !move.clip.humanMotion)notes.Add("Invalid Humanoid motion: "+(move?.action??"missing"));
            }
            var director=Object.FindFirstObjectByType<RoofDuel>();
            if(!director || !director.cam || !director.authoredArena || !director.authoredLandscape)notes.Add("Open a saved Ironveil scene with camera and world assigned.");
            if(EditorBuildSettings.scenes.FirstOrDefault(s=>s.enabled)?.path!=Main)notes.Add("Make MainMenu first in Build Profiles.");
            if(director){
                var actors=director.authoredLandscape?director.authoredLandscape.GetComponentInChildren<VillageCast>(true):null;
                if(!actors || !actors.Valid())notes.Add("Village cast references are incomplete.");
                if(director.weaponPrefabs==null || director.weaponPrefabs.Length!=4 || director.weaponPrefabs.Any(p=>!p))notes.Add("Weapon slot unassigned.");
                if(director.castPrefabs==null || director.castPrefabs.Length!=14 || director.castPrefabs.Any(p=>!p))notes.Add("Cast slot unassigned.");
            }
            if(EditorBuildSettings.scenes.Count(s=>s.enabled)!=27)notes.Add("Run Ironveil > Apply 2.4 world cleanup to configure the 27 required scenes.");
            if(director && (!System.Uri.TryCreate(director.serviceEndpoint,System.UriKind.Absolute,out var endpoint) || endpoint.IsLoopback || endpoint.Scheme!="wss"))notes.Add("Local multiplayer only until a public WSS endpoint is configured.");
            EditorUtility.DisplayDialog("Ironveil preflight",string.Join("\n\n",notes),"OK");
        }
    }
}
