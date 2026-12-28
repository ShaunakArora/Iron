using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Overlook {
    // Read-only import verification. It never creates assets or replaces a user's scenes.
    public static class JourneyCheck {
        const string World="Assets/Ironveil/World/";
        static bool Matches(float[,] a,float[,] b){
            if(a.Length!=b.Length)return false;
            for(int i=0;i<a.GetLength(0);i++)
                for(int j=0;j<a.GetLength(1);j++)
                    if(Mathf.Abs(a[i,j]-b[i,j])>0.00004f)return false;
            return true;
        }
        [MenuItem("Ironveil/Verify coastal world")]
        public static void Verify(){
            var issues=new List<string>();
            var enabled=new HashSet<string>(EditorBuildSettings.scenes.Where(x=>x.enabled).Select(x=>x.path));
            void Scene(string path){
                path=World+path+".unity";
                if(!enabled.Contains(path) || !AssetDatabase.LoadAssetAtPath<SceneAsset>(path))issues.Add("Missing scene or disabled build entry "+path);
            }
            Scene("MainMenu");
            foreach(string stage in new[]{"BladeTerrace"})Scene("Stages/"+stage);
            var grid=new TerrainData[5,5];
            for(int z=0;z<5;z++)for(int x=0;x<5;x++){
                string key="Provinces/Reach"+z+x;
                Scene(key);
                var t=AssetDatabase.LoadAssetAtPath<TerrainData>(World+key+".asset");
                if(!t || t.heightmapResolution!=513 || Mathf.Abs(t.size.x-6000)>.05f ||
                    Mathf.Abs(t.size.z-6000)>.05f || Mathf.Abs(t.size.y-1800)>.05f){
                    issues.Add("Terrain import or dimensions "+key);continue;
                }
                grid[z,x]=t;
                var layers=t.terrainLayers;
                if(layers.Length!=4 || layers.Any(l=>!l || !l.diffuseTexture || !l.normalMapTexture))issues.Add("Check terrain layers "+key);
                if(t.alphamapResolution!=512 || t.alphamapTextures.Length!=1)issues.Add("Check paint data "+key);
                if(z>0 && grid[z-1,x] && !Matches(t.GetHeights(0,0,513,1),grid[z-1,x].GetHeights(0,512,513,1)))issues.Add("South seam "+key);
                if(x>0 && grid[z,x-1] && !Matches(t.GetHeights(0,0,1,513),grid[z,x-1].GetHeights(512,0,1,513)))issues.Add("West seam "+key);
            }
            var environment=AssetDatabase.LoadAssetAtPath<GameObject>(World+"World.prefab");
            if(environment){
                var nodes=environment.GetComponentsInChildren<Transform>(true);
                if(nodes.Any(n=>n.name=="Village 70766C 1" || n.name=="Village 88857D 35" || n.name=="Village 637342 7" || n.name.StartsWith("Canopy ")))
                    issues.Add("Old World.prefab is installed: replace it with the 2.4.2 version.");
                if(!nodes.Any(n=>n.name=="Valley foothill transition") || nodes.Count(n=>n.name.StartsWith("Bamboo grove "))!=15)
                    issues.Add("Missing 2.4.2 foothill or bamboo assets.");
            }
            var residence=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ironveil/ProductionArt/Prefabs/Coastal interior.prefab");
            if(!residence || residence.GetComponentsInChildren<Light>(true).Length!=2 || !residence.GetComponentsInChildren<Transform>(true).Any(n=>n.name=="Low writing table top"))
                issues.Add("Residence prefab is not the furnished 2.4.2 version.");
            var cast=environment?environment.GetComponentInChildren<VillageCast>(true):null;
            if(!cast || !cast.Valid())issues.Add("Incomplete VillageCast on World.prefab");
            else foreach(var person in cast.residents){
                var body=person.GetComponent<SkinnedMeshRenderer>();
                if(!body || !body.sharedMesh || body.bones.Length!=13 || body.bones.Any(b=>!b))issues.Add("Resident rig "+person.name);
            }
            for(int i=0;i<12;i++){
                string key=Roster.Resource(i);
                var actor=AssetDatabase.LoadAssetAtPath<GameObject>(World+"Cast/"+key+".prefab");
                var rig=actor?actor.GetComponent<SkinnedMeshRenderer>():null;
                if(!rig || !rig.sharedMesh || rig.bones.Length!=13 || rig.bones.Any(b=>!b))issues.Add("Fighter rig "+key);
            }
            var lantern=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ironveil/ProductionArt/Prefabs/Vault lantern.prefab");
            if(!lantern || !lantern.GetComponent<VaultLantern>())issues.Add("Missing vault lantern prefab or behaviour");
            var book=Resources.Load<StrikeBook>("StrikeBook");
            if(!book)issues.Add("Cannot load StrikeBook");
            else if(!book.Check(out var problem))issues.Add(problem);
            var keys=new KeyBindings();
            if(!keys.Valid() || keys.Count!=32)issues.Add("Check input bindings");
            if(issues.Count>0){
                string message=string.Join("\n",issues);
                Debug.LogError(message);
                if(Application.isBatchMode)throw new System.InvalidOperationException(message);
                EditorUtility.DisplayDialog("Ironveil",message,"Close");return;
            }
            const string ok="v2.4.2: 27 build scenes, 25 terrain assets, 40 shared borders, foothill, bamboo, furnished residence, cast, combat data and default keys checked.";
            Debug.Log(ok);
            if(!Application.isBatchMode)EditorUtility.DisplayDialog("Ironveil",ok,"Close");
        }
    }
}
