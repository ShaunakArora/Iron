using UnityEngine;
namespace Overlook {
    // Short-lived weapon forms. The weapon follows the animated wrist, never the hit test.
    public sealed class WeaponArt {
        public static readonly string[] Keys={"tidecut","emberrush","rookfall","valearc"};
        static readonly string[] Titles={"Katana cut","Tanto lunge","Kunai strike","Naginata arc"};
        public static bool IsWeapon(string id)=>System.Array.IndexOf(Keys,id)>=0;
        public static string Title(string id){int i=System.Array.IndexOf(Keys,id);return i<0?"":Titles[i];}
        readonly Transform mount;
        public WeaponArt(SkyDeck deck,Transform wrist,int style){
            if(deck.Weapons==null || style<0 || style>=deck.Weapons.Length || !deck.Weapons[style])return;
            mount=Object.Instantiate(deck.Weapons[style],wrist,false).transform;
            mount.localPosition=new Vector3(.019f,-.35f,.043f);
            mount.gameObject.SetActive(false);
        }
        public void Release(){if(mount)Object.Destroy(mount.gameObject);}
        public bool Drawn;
        public void Show(Fighter f){
            if(!mount)return;
            bool visible=IsWeapon(f.action) || f.action=="recover" && IsWeapon(f.lastHit) || Drawn && (f.action=="idle" || f.action=="guard" || f.action=="dash") && f.y<.1f;
            if(mount.gameObject.activeSelf!=visible)mount.gameObject.SetActive(visible);
        }
    }
}
