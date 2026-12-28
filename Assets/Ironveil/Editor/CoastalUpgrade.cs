using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Overlook {
    public static class CoastalUpgrade {
        const string World="Assets/Ironveil/World/";
        [MenuItem("Ironveil/Rebuild terrain caches")]
        public static void RebuildTerrainCaches(){
            try {
                for(int z=0;z<5;z++)for(int x=0;x<5;x++){
                    string path=World+"Provinces/Reach"+z+x+".asset";
                    var data=AssetDatabase.LoadAssetAtPath<TerrainData>(path);
                    if(!data || data.heightmapResolution!=513)throw new System.InvalidOperationException("Invalid terrain: "+path);
                    EditorUtility.DisplayProgressBar("Terrain cache",path,(z*5+x)/25f);
                    var heights=data.GetHeights(0,0,513,513);
                    data.SetHeights(0,0,heights);
                    if(z==2 && x==2) PaintCentralFoothills(data);
                    EditorUtility.SetDirty(data);
                }
                AssetDatabase.SaveAssets();
                Debug.Log("Coastal terrain height caches rebuilt.");
            } finally {EditorUtility.ClearProgressBar();}
        }
        static void PaintCentralFoothills(TerrainData data){
            var layers=data.terrainLayers;
            int meadow=System.Array.FindIndex(layers,l=>l && l.name=="Meadow");
            int woodland=System.Array.FindIndex(layers,l=>l && l.name=="Woodland");
            int shale=System.Array.FindIndex(layers,l=>l && l.name=="Shale");
            int drift=System.Array.FindIndex(layers,l=>l && l.name=="Drift");
            if(meadow<0 || woodland<0 || shale<0 || drift<0)throw new System.InvalidOperationException("Central tile missing terrain layers");
            var a=data.GetAlphamaps(0,0,data.alphamapWidth,data.alphamapHeight);
            for(int z=0;z<data.alphamapHeight;z++)for(int x=0;x<data.alphamapWidth;x++){
                float u=(x+.5f)/data.alphamapWidth,v=(z+.5f)/data.alphamapHeight;
                float px=u*6000-3000,pz=v*6000-3000;
                float dx=Mathf.Max(0,Mathf.Abs(px-12)-178),dz=Mathf.Max(0,Mathf.Abs(pz-10)-114);
                float distance=Mathf.Sqrt(dx*dx+dz*dz);
                if(distance>800)continue;
                float h=data.GetInterpolatedHeight(u,v)-80, slope=data.GetSteepness(u,v);
                float snow=Mathf.SmoothStep(0,1,Mathf.InverseLerp(650,1000,h));
                float stone=Mathf.SmoothStep(0,1,Mathf.InverseLerp(20,47,slope))*(1-snow);
                float forest=Mathf.PerlinNoise(px*.014f+17,pz*.014f+37)*(1-snow-stone);
                float grass=1-snow-stone-forest;
                float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(650,800,distance));
                a[z,x,meadow]=Mathf.Lerp(a[z,x,meadow],grass,fade);
                a[z,x,woodland]=Mathf.Lerp(a[z,x,woodland],forest,fade);
                a[z,x,shale]=Mathf.Lerp(a[z,x,shale],stone,fade);
                a[z,x,drift]=Mathf.Lerp(a[z,x,drift],snow,fade);
            }
            data.SetAlphamaps(0,0,a);
        }
        [MenuItem("Ironveil/Apply 2.4 world cleanup")]
        public static void Apply(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!EditorUtility.DisplayDialog("Ironveil 2.4","Update shared build list to MainMenu, Blade Terrace and 25 coastal tiles. Delete the four retired duel scenes and the redundant valley scene? Back up your project first.","Apply cleanup","Cancel"))return;
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EditorSceneManager.OpenScene(World+"MainMenu.unity");
            var paths=new List<string>{World+"MainMenu.unity",World+"Stages/BladeTerrace.unity"};
            for(int z=0;z<5;z++)for(int x=0;x<5;x++)paths.Add(World+"Provinces/Reach"+z+x+".unity");
            if(paths.Any(p=>!AssetDatabase.LoadAssetAtPath<SceneAsset>(p))){Debug.LogError("Coastal patch is incomplete. No scenes were deleted.");return;}
            EditorBuildSettings.scenes=paths.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
            foreach(var name in new[]{"Stages/EmberCrossing","Stages/ScarletCourt","Stages/FrostCrown","Stages/SaltCliffs","FourPathsValley"}){
                var path=World+name+".unity";
                if(AssetDatabase.LoadAssetAtPath<SceneAsset>(path))AssetDatabase.DeleteAsset(path);
            }
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            Debug.Log("Ironveil: 27 required scenes configured. Run Verify coastal world.");
        }
    }
}
