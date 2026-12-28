using UnityEngine;
namespace Overlook {
    public sealed partial class RoofDuel {
        [System.Serializable] sealed class CreditItem {
            public string title, author, description, source, license;
        }
        [System.Serializable] sealed class CreditList { public string developerName,studioName; public CreditItem[] entries; }
        CreditList credits;
        Vector2 creditsScroll;
        void CreditsPanel(float x,float y){
            if(credits==null){
                var data=Resources.Load<TextAsset>("Credits");
                if(data)credits=JsonUtility.FromJson<CreditList>(data.text);
            }
            if(credits==null || credits.entries==null){
                Type(x,y,940,40,"Credits file unavailable",22,Grey);return;
            }
            float height=credits.entries.Length*94+14;
            creditsScroll=GUI.BeginScrollView(new Rect(x,y,970,442),creditsScroll,new Rect(0,0,946,height),false,false);
            for(int i=0;i<credits.entries.Length;i++){
                var item=credits.entries[i];float row=i*94;
                if(i==0 && !string.IsNullOrWhiteSpace(credits.developerName))
                    item.author=credits.developerName+(string.IsNullOrWhiteSpace(credits.studioName)?"":"   •   "+credits.studioName);
                Type(6,row+2,660,30,item.title,25,Paper,true);
                Type(6,row+30,660,25,item.author,18,Lime);
                Paragraph(6,row+55,675,34,item.description,15,Grey);
                if(!string.IsNullOrEmpty(item.source) && Button(700,row+13,112,42,"Source"))Application.OpenURL(item.source);
                if(!string.IsNullOrEmpty(item.license) && Button(821,row+13,112,42,"License"))Application.OpenURL(item.license);
                RectFill(6,row+90,925,1,new Color(.87f,.76f,.59f,.22f));
            }
            GUI.EndScrollView();
        }
    }
}
