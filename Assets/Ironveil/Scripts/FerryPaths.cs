using UnityEngine;
using System.Collections.Generic;

namespace Overlook {
    // A half-metre flow field for navigation hints. Never steers or teleports the player.
    sealed class FerryPaths {
        public static float Crossing(float z)=>Mathf.Min(Mathf.Min(Mathf.Abs(z+10),Mathf.Abs(z-25)),Mathf.Min(Mathf.Abs(z+65),Mathf.Abs(z-82)));
        const int W=681,H=425,Cells=W*H;
        readonly bool[] wall=new bool[Cells];
        readonly int[] link=new int[Cells],queue=new int[Cells];
        readonly int[] offsets={1,-1,W,-W};
        int last=-1;
        int Cell(Vector3 p)=>Mathf.Clamp(Mathf.RoundToInt((p.z+96)*2),0,H-1)*W+
            Mathf.Clamp(Mathf.RoundToInt((p.x+158)*2),0,W-1);
        Vector3 Pos(int n)=>new Vector3((n%W)*.5f-158,0,(n/W)*.5f-96);
        public FerryPaths(List<Rect> obstacles,Vector3 teacher){
            for(int n=0;n<Cells;n++){
                Vector3 p=Pos(n);
                wall[n]=p.x>=27.5f && p.x<=46.5f && FerryPaths.Crossing(p.z)>1.5f;
            }
            Block(new Rect(teacher.x-.38f,teacher.z-.38f,.76f,.76f));
            foreach(var bounds in obstacles)Block(bounds);
        }
        void Block(Rect r){
            int a=Mathf.Max(0,Mathf.CeilToInt((r.xMin+158-.57f)*2));
            int b=Mathf.Min(W-1,Mathf.FloorToInt((r.xMax+158+.57f)*2));
            int c=Mathf.Max(0,Mathf.CeilToInt((r.yMin+96-.57f)*2));
            int d=Mathf.Min(H-1,Mathf.FloorToInt((r.yMax+96+.57f)*2));
            for(int z=c;z<=d;z++)for(int x=a;x<=b;x++)wall[z*W+x]=true;
        }
        int Close(Vector3 p,bool connected){
            int n=Cell(p),x=n%W,z=n/W;
            if(!wall[n] && (!connected || link[n]>=0))return n;
            int best=-1;float d=16;
            for(int v=Mathf.Max(z-6,0);v<=Mathf.Min(z+6,H-1);v++){
                for(int u=Mathf.Max(x-6,0);u<=Mathf.Min(x+6,W-1);u++){
                    int cell=v*W+u;
                    if(wall[cell] || (connected && link[cell]<0))continue;
                    float dist=(Pos(cell)-p).sqrMagnitude;
                    if(dist<d){d=dist;best=cell;}
                }
            }
            return best;
        }
        void Fill(int goal){
            last=goal;
            for(int i=0;i<link.Length;i++)link[i]=-1;
            int end=1;
            queue[0]=goal;link[goal]=goal;
            for(int start=0;start<end;start++){
                int n=queue[start];
                foreach(int delta in offsets){
                    int next=n+delta;
                    if(next<0 || next>=Cells || wall[next] || link[next]>=0)continue;
                    if(delta==1 && n%W==W-1 || delta== -1 && n%W==0)continue;
                    link[next]=n;queue[end++]=next;
                }
            }
        }
        bool Clear(Vector3 a,Vector3 b){
            int steps=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)*6));
            for(int j=1;j<=steps;j++)if(wall[Cell(Vector3.Lerp(a,b,j/(float)steps))])return false;
            return true;
        }
        public Vector3 Trace(Vector3 start,Vector3 goal,List<Vector3> dots){
            dots.Clear();
            int dest=Close(goal,false);
            if(dest<0)return goal;
            // A moving villager in sight does not need a new valley-wide search.
            if(!wall[Cell(start)] && Clear(start,goal)){
                int steps=Mathf.CeilToInt(Vector3.Distance(start,goal)*.5f);
                for(int k=0;k<steps;k++)dots.Add(Vector3.Lerp(start,goal,k/(float)steps));
                return goal;
            }
            if(dest!=last)Fill(dest);
            int cur=Close(start,true);
            if(cur<0)return goal;
            var guide=Pos(cur);
            bool blocked=wall[Cell(start)];
            int i=0;
            for(;cur!=dest && i<Cells;i++){
                if(i%4==0)dots.Add(Pos(cur));
                if(!blocked && i<32 && Clear(start,Pos(cur)))guide=Pos(cur);
                cur=link[cur];
            }
            if(i<32 && Clear(start,Pos(dest)) || (start-goal).sqrMagnitude<5)return goal;
            return guide;
        }
    }
}
