using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace Overlook {
    // Scene-bound stage and character references. The arena centre is the origin, one Unity unit per metre.
    public sealed class SkyDeck {
        public static Color Hex(string hex){ ColorUtility.TryParseHtmlString("#"+hex,out Color c);return c; }
        readonly Dictionary<string,GameObject> models=new Dictionary<string,GameObject>();
        public void SetCast(GameObject[] prefabs){
            if(prefabs==null)return;
            foreach(var p in prefabs)if(p)models[p.name]=p;
        }
        public GameObject ModelFor(string label)=>models.TryGetValue(label,out var p)?p:null;
        public VillageCast Cast {get; private set;}
        public GameObject[] Weapons {get; private set;}
        readonly Transform anchor,deck;
        public readonly Transform spark;
        public static Transform Pivot(Transform parent,string label,Vector3 pos){
            var t=new GameObject(label).transform;
            t.SetParent(parent,false);t.localPosition=pos;return t;
        }
        public SkyDeck(Transform parent,Transform city,Transform floor,VillageCast actors,GameObject[] weapons){
            Cast=actors; Weapons=weapons;anchor=city;deck=floor;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=Hex("DDE8F0");
            RenderSettings.ambientEquatorColor=Hex("9FA9AB");
            RenderSettings.ambientGroundColor=Hex("585571");
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogStartDistance=18;
            RenderSettings.fogEndDistance=115;
            RenderSettings.fogColor=Hex("E1A18C");
            spark=Pivot(parent,"Contact",Vector3.zero);
            spark.gameObject.SetActive(false);
        }
        public void Visible(bool visible){if(anchor)anchor.gameObject.SetActive(false);if(deck)deck.gameObject.SetActive(false);spark.gameObject.SetActive(false);}
        public void Radius(float r){}
    }
}
