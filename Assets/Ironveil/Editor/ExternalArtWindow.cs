using System.IO;
using UnityEditor;
using UnityEngine;

namespace Overlook {
    // Import third-party models through the owner's Unity account. Never downloads,
    // copies or redistributes packages from an account or a website automatically.
    public sealed class ExternalArtWindow : EditorWindow {
        static readonly string[] Npcs={"Hui","Jun","Bo","Mei","Ren","Yao","Jin","Lan","Shun","Liang","Nan","Stablehand","Hermit"};
        const string Actors="Assets/Ironveil/Resources/EdgeActors";
        const string Animals="Assets/Ironveil/Resources/EdgeAnimals";
        int kind,slot;
        GameObject source;
        float scale=1;
        string status="";
        [MenuItem("Ironveil/Bind licensed character and animal models")]
        static void Open()=>GetWindow<ExternalArtWindow>("Production models");
        void OnGUI(){
            EditorGUILayout.LabelField("External model replacement",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Import your licensed FBX or prefab into this project first. This creates a Resources prefab referencing your imported assets. It does not change the game rules or delete your existing art.",MessageType.Info);
            int next=EditorGUILayout.Popup("Type",kind,new[]{"Playable fighter outfit","NPC or patrol","Animal"});
            if(next!=kind){kind=next;slot=0;source=null;}
            string[] labels;
            if(kind==0){labels=new string[12];for(int i=0;i<12;i++)labels[i]=Roster.Names[i%4]+" - "+Roster.Skins[i];}
            else labels=kind==1?Npcs:new[]{"Horse","Deer"};
            slot=EditorGUILayout.Popup("Replace slot",slot,labels);
            source=(GameObject)EditorGUILayout.ObjectField("Imported prefab or FBX",source,typeof(GameObject),false);
            scale=EditorGUILayout.FloatField("Scale multiplier",scale);
            EditorGUILayout.HelpBox(kind==2?"Animal: root Animator with controller states idle, walk, run (optional graze). Model must face +Z, feet at ground level. Align the horse saddle with the current rider seat.":"Human: set Rig > Animation Type > Humanoid and Apply on the FBX. The prefab root must contain a valid Humanoid Animator. Use a neutral T-pose, feet at origin, +Z forward. Aim for about 1.8 metres tall. The included CombatMotion controller is assigned when no controller exists.",MessageType.None);
            using(new EditorGUI.DisabledScope(!source || EditorApplication.isPlayingOrWillChangePlaymode || scale<=0 || float.IsNaN(scale) || float.IsInfinity(scale))){
                if(GUILayout.Button("Bind imported model"))Bind();
            }
            if(status!="")EditorGUILayout.HelpBox(status,MessageType.Info);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Environment",EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Open FourPathsValley or World.prefab. Drag licensed environment prefabs into the Terrain and villages hierarchy. Use decorative rocks, trees and vegetation first; changing blocking geometry requires updating the SceneBarrier navigation bounds. Scan-based ferns and moss rocks are already included.",MessageType.Info);
        }
        void Bind(){
            var animator=source.GetComponent<Animator>();
            if(!animator || (kind!=2 && (!animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman)) || (kind==2 && !animator.runtimeAnimatorController)){
                status="Invalid root Animator. Configure the imported model before binding.";return;
            }
            if(source.GetComponentsInChildren<Renderer>(true).Length==0){status="No renderers found on the model.";return;}
            string dir=kind==2?Animals:Actors;
            string key=kind==0?Roster.Resource(slot):kind==1?"NPC"+Npcs[slot]:slot==0?"ValleyHorse":"ValleyDeer";
            if(!AssetDatabase.IsValidFolder(dir))AssetDatabase.CreateFolder("Assets/Ironveil/Resources",Path.GetFileName(dir));
            string path=dir+"/"+key+".prefab";
            if(AssetDatabase.GetAssetPath(source)==path){status="Select the original imported asset, not the binding prefab.";return;}
            if(source.GetComponentsInChildren<MonoBehaviour>(true).Length>0){status="Use a model-only prefab. Remove sample movement or gameplay scripts from a duplicate first.";return;}
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path) && !EditorUtility.DisplayDialog("Replace binding","Replace only the existing binding prefab? The original imported model will be kept.","Replace","Cancel"))return;
            GameObject instance=null;
            try{
                instance=(GameObject)PrefabUtility.InstantiatePrefab(source);
                if(!instance)throw new System.InvalidOperationException("Select an imported prefab or model asset, not a scene object.");
                instance.name=key;instance.transform.localPosition=Vector3.zero;instance.transform.localRotation=Quaternion.identity;
                instance.transform.localScale*=scale;
                var a=instance.GetComponent<Animator>();a.applyRootMotion=false;
                if(kind!=2 && !a.runtimeAnimatorController && ProductionMotion.Shared)a.runtimeAnimatorController=ProductionMotion.Shared.controller;
                // These are visual models only. Existing gameplay and network collision remain authoritative.
                foreach(var c in instance.GetComponentsInChildren<Collider>(true))c.enabled=false;
                foreach(var rb in instance.GetComponentsInChildren<Rigidbody>(true)){rb.isKinematic=true;rb.useGravity=false;}
                var saved=PrefabUtility.SaveAsPrefabAsset(instance,path);
                if(!saved)throw new IOException("Could not save "+path);
                AssetDatabase.SaveAssets();status="Bound "+key+". Stop and restart Play mode to inspect the result.";
                EditorGUIUtility.PingObject(saved);
            }catch(System.Exception e){status=e.Message;Debug.LogException(e);}
            finally{if(instance)DestroyImmediate(instance);}
        }
    }
}
