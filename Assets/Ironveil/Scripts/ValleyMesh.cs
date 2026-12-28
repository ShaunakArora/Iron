using UnityEngine;
using UnityEngine.Rendering;
using System.IO;
using System.Collections.Generic;
namespace Overlook {
    public sealed class ValleyMesh {
        int ox,oz,width,depth;
        float[] heights;
        readonly List<GameObject> details=new List<GameObject>();
        bool showGrass;
        readonly List<MeshRenderer> cover=new List<MeshRenderer>();
        public void Detail(bool on){showGrass=on;foreach(var g in details)g.SetActive(on);}
        public void Near(Vector3 eye){
            if(!showGrass)return;
            foreach(var r in cover)r.enabled=r.bounds.SqrDistance(eye)<34*34;
        }
        public System.Func<float,float,float> Elevation;
        public float Ground(float x,float z){
            if(Elevation!=null)return Elevation(x,z);
            return HubGround(x,z);
        }
        public float HubGround(float x,float z){
            x=Mathf.Clamp(x-ox,0,width-1.001f);z=Mathf.Clamp(z-oz,0,depth-1.001f);
            int a=(int)x,b=(int)z,i=a+b*width;
            float u=x-a,v=z-b;
            if(u+v<=1)return (1-u-v)*heights[i]+u*heights[i+1]+v*heights[i+width];
            return (u+v-1)*heights[i+1+width]+(1-u)*heights[i+width]+(1-v)*heights[i+1];
        }
        public Vector3 At(Vector3 p)=>new Vector3(p.x,Ground(p.x,p.z),p.z);
        public ValleyMesh(Transform root,List<Rect> blocks){
            var file=Resources.Load<TextAsset>("PathsCollision");
            using(var rd=new BinaryReader(new MemoryStream(file.bytes,false))){
                if(rd.ReadUInt32()!=0x38305046)throw new InvalidDataException("Invalid FourPaths data");
                ox=rd.ReadInt32();oz=rd.ReadInt32();width=rd.ReadInt32();depth=rd.ReadInt32();
                heights=new float[width*depth];
                for(int i=0;i<heights.Length;i++)heights[i]=rd.ReadSingle();
                int count=rd.ReadInt32();
                for(int i=0;i<count;i++){
                    float x=rd.ReadSingle(),z=rd.ReadSingle(),w=rd.ReadSingle(),d=rd.ReadSingle();
                    if(i<8)blocks.Add(new Rect(x-w,z-d,w*2,d*2)); // navigation only, never physical collision
                }

                    foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))
                        if(r.name.StartsWith("Scanned Fern ")){details.Add(r.gameObject);cover.Add(r);}
                        else if(r.name.StartsWith("Grass ")){details.Add(r.gameObject);cover.Add(r);var props=new MaterialPropertyBlock();r.GetPropertyBlock(props);props.SetFloat("_Breeze",.009f);r.SetPropertyBlock(props);}
            }
        }
    }
}
