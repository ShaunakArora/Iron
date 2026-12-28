using System;
using UnityEngine;
namespace Overlook {
    // Artist-authored clips and contact calibration, editable without changing game rules.
    [CreateAssetMenu(menuName="Ironveil/Production combat motion")]
    public sealed class ProductionMotion : ScriptableObject {
        [Serializable] public sealed class Move {
            public string action;
            public AnimationClip clip;
            [Range(.05f,.95f)] public float impact=.5f;
        }
        public bool useImportedOnLegacyActors=true;
        public GameObject humanoidDriver;
        public RuntimeAnimatorController controller;
        public Move[] moves;
        static ProductionMotion loaded;
        public static ProductionMotion Shared {
            get { if(!loaded)loaded=Resources.Load<ProductionMotion>("CombatMotion"); return loaded; }
        }
        public Move Find(string key){
            if(moves!=null)foreach(var m in moves)if(m!=null && m.action==key && m.clip)return m;
            return null;
        }
        public float SampleTime(string key,Fighter fighter,float age,float? viewer){
            var move=Find(key);
            if(move==null || fighter==null)return -1;
            var take=StrikeClips.Find(key);
            if(take==null)return -1;
            float frame=viewer??((fighter.action=="recover"?take.length-1:take.contact)-fighter.frames+age*60);
            float normalized=frame<=take.contact?
                move.impact*Mathf.Clamp01(frame/Mathf.Max(1,take.contact)):
                Mathf.Lerp(move.impact,1,Mathf.Clamp01((frame-take.contact)/Mathf.Max(1,take.length-1-take.contact)));
            return Mathf.Clamp(normalized,0,.9999f);
        }
    }
}
