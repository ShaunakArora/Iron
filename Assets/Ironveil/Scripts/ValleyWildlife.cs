using UnityEngine;
using UnityEngine.Rendering;

namespace Overlook {
    public sealed partial class RoofDuel {
        readonly Vector3[] BirdCircles={Bank(-12,20),Bank(58,18)};
        void TickWildlife(){
            var birds=deck.Cast.birds;if(birds!=null)foreach(var b in birds)if(b)b.gameObject.SetActive(false);
        }
    }
}
