using System;
using System.Text;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#else
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Concurrent;
#endif

namespace Overlook {
    [Serializable] public class Fighter {
        public Fighter Copy()=>(Fighter)MemberwiseClone();
        public int hp,focus;
        public int id,look,wins,sets,guard,dash,frames,balance,combo,window,trail,wait,opening,slips,returns;
        public string name,action,lastHit,telegraph,evade,reaction;
        public bool rescue,bot,lightHit;
        public float x,z,fx,fz,y,vy,mx,mz;
        public Vector3 Pos => new Vector3(x,y,z);
    }
    [Serializable] public class Snapshot {
        public bool vitality,quick,coach;
        public int rules,echo;
        public int me,target,owner,tick,round,pause,winner,serial,actor;
        public int[] ready;
        public float left,radius;
        public string phase,kind,code,cue,error,difficulty;
        public Fighter[] players;
    }
    [Serializable] public class Hello { public bool coach; public int v=7,look,other;public string guest,name,room,mode,difficulty; }
    [Serializable] public class Hand { public bool jump; public float x,z; public string move=""; }
    [Serializable] public class Command : Hand { public Hand second=new Hand(); public bool start; }
    // One connection per game instance. All Unity object work stays on the main thread.
    public sealed class EdgeWire : IDisposable {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void EdgeOpen(string endpoint,string hello);
        [DllImport("__Internal")] static extern void EdgeSend(string data);
        [DllImport("__Internal")] static extern string EdgePoll();
        [DllImport("__Internal")] static extern void EdgeClose();
        public EdgeWire(string url,string hello){ EdgeOpen(url,hello); }
        public string Poll()=>EdgePoll();
        public bool Send(string data){ EdgeSend(data);return true; }
        public void Dispose()=>EdgeClose();
#else
        readonly ClientWebSocket socket=new ClientWebSocket();
        readonly CancellationTokenSource stop=new CancellationTokenSource();
        readonly ConcurrentQueue<string> events=new ConcurrentQueue<string>();
        int writing;
        const string Lost="{\"error\":\"Connection lost. Try again or play locally.\"}";
        public EdgeWire(string url,string hello){ _=ReadLoop(url,hello); }
        async Task ReadLoop(string url,string hello) {
            var ct=stop.Token;
            try {
                using(var timer=CancellationTokenSource.CreateLinkedTokenSource(ct)){
                    timer.CancelAfter(8000);
                    await socket.ConnectAsync(new Uri(url),timer.Token).ConfigureAwait(false);
                }
                await socket.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(hello)),WebSocketMessageType.Text,true,ct).ConfigureAwait(false);
                byte[] bytes=new byte[65536];
                while(!ct.IsCancellationRequested){
                    int used=0;
                    WebSocketReceiveResult part;
                    do {
                        part=await socket.ReceiveAsync(new ArraySegment<byte>(bytes,used,bytes.Length-used),ct).ConfigureAwait(false);
                        if(part.MessageType!=WebSocketMessageType.Text)throw new Exception();
                        used+=part.Count;
                        if(used>=bytes.Length)throw new Exception();
                    } while(!part.EndOfMessage);
                    if(events.Count>5)events.TryDequeue(out _);
                    events.Enqueue(Encoding.UTF8.GetString(bytes,0,used));
                }
            } catch(Exception){ if(!ct.IsCancellationRequested) events.Enqueue(Lost); }
        }
        public string Poll(){ events.TryDequeue(out string item); return item; }
        public bool Send(string data){
            if(socket.State!=WebSocketState.Open || Interlocked.Exchange(ref writing,1)!=0)return false;
            _=WriteAsync(data);return true;
        }
        async Task WriteAsync(string data){
            try {
                await socket.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(data)),WebSocketMessageType.Text,true,stop.Token).ConfigureAwait(false);
            }catch(Exception){ if(!stop.IsCancellationRequested)events.Enqueue(Lost); }
            finally{ Interlocked.Exchange(ref writing,0); }
        }
        public void Dispose(){ stop.Cancel(); socket.Abort(); socket.Dispose(); }
#endif
    }
}
