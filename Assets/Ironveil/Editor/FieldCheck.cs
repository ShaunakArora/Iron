using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace Overlook {
    public static class FieldCheck {
        [MenuItem("Ironveil/4 - Check Black Reed")]
        static void Check(){
            var errors=new List<string>();
            void Expect(bool ok,string text){if(!ok)errors.Add(text);}
            var file=Resources.Load<TextAsset>("EdgeStrikes");
            var ticks=new Dictionary<string,Vector2Int>();
            if(!file)errors.Add("Missing motion data.");
            else using(var r=new BinaryReader(new MemoryStream(file.bytes))){
                Expect(r.ReadUInt32()==0x37544341,"Wrong technique version");
                int count=r.ReadInt32();
                for(int i=0;i<count;i++){
                    string key=System.Text.Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte()));
                    int contact=r.ReadUInt16(),length=r.ReadUInt16();
                    ticks[key]=new Vector2Int(contact,length);r.BaseStream.Seek(length*14*12L,SeekOrigin.Current);
                }
            }
            foreach(var strike in FieldRules.Arsenal)
                Expect(ticks.TryGetValue(strike.key,out var t) && t.x==strike.contact && t.y==strike.length,
                    "Technique contact/recovery mismatch: "+strike.key);
            Expect(FieldRules.Select("jab",0,false,0,false).key=="jab","First hit");
            Expect(FieldRules.Select("jab",1,false,0,false).key=="cross","Second hit");
            Expect(FieldRules.Select("jab",2,false,0,false).key=="hook","Third hit");
            Expect(FieldRules.Select("kick",2,false,0,false).key=="finish","Finisher");
            Expect(FieldRules.Select("kick",0,true,0,false).key=="airkick","Flying kick");
            Expect(FieldRules.Select("jab",0,false,0,true).key=="riposte","Counter");
            for(int i=0;i<4;i++)Expect(FieldRules.Select("special",0,false,i,false).key==
                new[]{"backkick","uppercut","knee","sidekick"}[i],"Signature "+i);
            Expect(FieldRules.Damage(18,true,false)==3 && FieldRules.Damage(18,false,true)==0,"Defence");
            Expect(FieldRules.WinMask(3,2)==7 && FieldRules.WinMask(7,2)==7,"Progress mask");
            for(int i=0;i<3;i++)Expect(FieldRules.EnemyHealth(i)<=100 && FieldRules.TellTime(i)>=.6f,"Enemy fairness "+i);
            string message=errors.Count==0?"Field timing, move variants, defensive damage and saved progress rules passed.":"Check:\n"+string.Join("\n",errors);
            if(errors.Count>0)Debug.LogError(message);
            EditorUtility.DisplayDialog("Black Reed",message,"OK");
        }
    }
}
