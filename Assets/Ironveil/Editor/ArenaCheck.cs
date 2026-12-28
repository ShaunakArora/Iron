using UnityEditor;
using UnityEngine;
namespace Overlook {
    // A deterministic host-free run through the same LocalArena used in Play mode.
    public static class ArenaCheck {
        static void Verify(bool ok,string step){if(!ok)throw new System.InvalidOperationException("Ironveil check failed at "+step);}
        [MenuItem("Ironveil/Check offline combat")]
        public static void Test(){
            for(int i=0;i<4;i++){
                var h=new Hello{look=i,other=(i+1)%4,mode="shared",name="Test A",guest="Test B",difficulty="easy"};
                var game=new LocalArena(h);
                var snapshot=game.Picture();
                Verify(snapshot.phase=="countdown" && snapshot.target==3 && snapshot.vitality,"round setup");
                var start=snapshot.players[0];
                bool hit=false,weapon=false,used=false;
                for(int tick=0;tick<18000 && snapshot.phase!="results";tick++){
                    var p=snapshot.players[0];var q=snapshot.players[1];
                    Verify(p.hp>=0 && p.hp<=120 && q.hp>=0 && q.hp<=120,"health range");
                    var input=new Command();
                    if(snapshot.phase=="fight"){
                        input.x=q.x-p.x>1.19f?1:0;
                        if(p.action=="idle" && q.x-p.x<1.91f){
                            input.move=p.focus>=50?"weapon":"jab";
                            if(input.move=="weapon")used=true;
                        }
                    }
                    snapshot=game.Advance(1f/60f,input,false)??snapshot;
                    if(snapshot.players[1].hp<120)hit=true;
                    if(snapshot.players[0].action==WeaponArt.Keys[i])weapon=true;
                    Verify(snapshot.players[0].Pos.magnitude<6.41f && snapshot.players[1].Pos.magnitude<6.41f,"wall clamp");
                }
                Verify(hit && used && weapon,"focus and "+WeaponArt.Keys[i]);
                Verify(snapshot.phase=="results" && snapshot.winner==1 && snapshot.players[0].wins==3,"set score");
                Verify(start.hp==120 && start.focus==25 && start.wins==0,"snapshot isolation");
                var reset=game.Advance(0,new Command(),true);
                Verify(reset.phase=="countdown" && reset.players[1].hp==120 && reset.players[0].wins==0,"rematch");
            }
            var training=new LocalArena(new Hello{look=0,other=3,mode="bot",name="Ronin",difficulty="normal"});
            var practice=training.Picture();
            Verify(practice.target==1 && practice.players[1].bot,"training setup");
            for(int frame=0;frame<700;frame++){
                practice=training.Advance(1f/60f,new Command{x=1,z=1,move="special"},false)??practice;
                foreach(var player in practice.players)Verify(Mathf.Abs(player.z)<.001f && Mathf.Abs(player.x)<=6.051f,"training plane");
            }
            Debug.Log("Ironveil offline combat and Blade Terrace movement passed.");
        }
    }
}
