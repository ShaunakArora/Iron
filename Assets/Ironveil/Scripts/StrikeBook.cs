using UnityEngine;

namespace Overlook {
    [CreateAssetMenu(menuName="Ironveil/Strike Book")]
    public sealed class StrikeBook : ScriptableObject {
        [Tooltip("Local simulation at 60 Hz. Keep key names in sync with motion clips. Online play uses the host's rules.")]
        public FieldRules.Strike[] moves;
        public bool Check(out string error){
            var names=new System.Collections.Generic.HashSet<string>();
            if(moves==null || moves.Length!=19){error="Expected 19 strike rows.";return false;}
            foreach(var row in moves){
                if(string.IsNullOrEmpty(row.key) || !names.Add(row.key) || row.startup<1 || row.active<1 || row.recovery<1 ||
                   row.damage<1 || row.reach<=0 || row.versusDamage<1 || row.versusReach<=0 || row.hitstun<1 || row.blockstun<1){
                    error="Check the frame data for "+row.key;return false;
                }
            }
            error="";return true;
        }
    }
}
