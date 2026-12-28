using System;
using UnityEngine;
namespace Overlook {
    public static class OnlineAddress {
        // Set by the publisher in source control. A blank release value disables native public matchmaking.
        public const string Hosted="";
        public static string Resolve(){
            if(Uri.TryCreate(Hosted,UriKind.Absolute,out var url) && url.Scheme=="wss" && !url.IsLoopback)return Hosted;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return "ws://127.0.0.1:8777/ws";
#elif UNITY_WEBGL
            if(Uri.TryCreate(Application.absoluteURL,UriKind.Absolute,out var origin) && origin.Scheme=="https")
                return "wss://"+origin.Authority+"/ws";
            return "";
#else
            return "";
#endif
        }
    }
}
