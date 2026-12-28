using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using System.IO;
namespace Overlook {
    [DisallowMultipleComponent]
    public sealed class GrassDensity : MonoBehaviour {
        [SerializeField] Texture2D density;
        [SerializeField] Mesh blades;
        [SerializeField] Material material;
        [SerializeField] Terrain ground;
        [SerializeField] Vector2 origin, extent;
        readonly List<Matrix4x4>[] batches = {new List<Matrix4x4>(1023),new List<Matrix4x4>(1023),new List<Matrix4x4>(1023),new List<Matrix4x4>(1023)};
        Color32[] pixels;
        float[] hubHeight;
        Vector2Int lastCell = new Vector2Int(int.MinValue,int.MinValue);
        int lastQuality=-1, width, depth, ox,oz;
        Vector3 lastRoot;
        static float Rand(int x,int z,int salt){
            unchecked {uint n=(uint)(x*73856093 ^ z*19349663 ^ salt*83492791);n^=n>>13;n*=1274126177u;n^=n>>16;return (n&0xffffff)/16777216f;}
        }
        float Height(float x,float z){
            if(ground)return ground.SampleHeight(transform.TransformPoint(x,0,z));
            float u=x-ox,v=z-oz;int i=Mathf.Clamp((int)u,0,width-2),j=Mathf.Clamp((int)v,0,depth-2);
            u=Mathf.Clamp01(u-i);v=Mathf.Clamp01(v-j);int a=j*width+i;
            return u+v<=1?(1-u-v)*hubHeight[a]+u*hubHeight[a+1]+v*hubHeight[a+width]:(u+v-1)*hubHeight[a+width+1]+(1-u)*hubHeight[a+width]+(1-v)*hubHeight[a+1];
        }
        void OnEnable(){
            if(!density || !blades || !material || !SystemInfo.supportsInstancing)return;
            pixels=density.GetPixels32();material.enableInstancing=true;
            if(!ground){
                var f=Resources.Load<TextAsset>("PathsCollision");if(!f)return;
                using(var r=new BinaryReader(new MemoryStream(f.bytes,false))){r.ReadUInt32();ox=r.ReadInt32();oz=r.ReadInt32();width=r.ReadInt32();depth=r.ReadInt32();hubHeight=new float[width*depth];for(int i=0;i<hubHeight.Length;i++)hubHeight[i]=r.ReadSingle();}
            }
            lastQuality=-1;
        }
        void LateUpdate(){
            if(Shader.GetGlobalFloat("_ValleyWeatherEnabled")<.5f)return;
            if(pixels==null || (!ground && hubHeight==null) || !material || !blades)return;
            var camera=Camera.main;if(!camera)return;
            int tier=Mathf.Clamp(Mathf.RoundToInt(Shader.GetGlobalFloat("_IronveilVisualQuality")),0,2);
            if(tier==0)return;
            Vector3 local=transform.InverseTransformPoint(camera.transform.position);
            float radius=tier==2?48:27;float step=tier==2?1.55f:2.2f;
            if(local.x<origin.x-radius || local.z<origin.y-radius || local.x>origin.x+extent.x+radius || local.z>origin.y+extent.y+radius)return;
            Vector2Int cell=new Vector2Int(Mathf.FloorToInt(local.x/4),Mathf.FloorToInt(local.z/4));
            if(cell!=lastCell || lastQuality!=tier || lastRoot!=transform.position){
                lastCell=cell;lastQuality=tier;lastRoot=transform.position;
                foreach(var b in batches)b.Clear();
                int minX=Mathf.FloorToInt((local.x-radius)/step),maxX=Mathf.CeilToInt((local.x+radius)/step);
                int minZ=Mathf.FloorToInt((local.z-radius)/step),maxZ=Mathf.CeilToInt((local.z+radius)/step);int total=0;
                for(int j=minZ;j<=maxZ;j++)for(int i=minX;i<=maxX;i++){
                    float x=(i+Rand(i,j,1))*step,z=(j+Rand(i,j,2))*step;
                    if((x-local.x)*(x-local.x)+(z-local.z)*(z-local.z)>radius*radius)continue;
                    float u=(x-origin.x)/extent.x,v=(z-origin.y)/extent.y;if(u<0 || u>=1 || v<0 || v>=1)continue;
                    int ix=Mathf.Min((int)(u*density.width),density.width-1),iz=Mathf.Min((int)(v*density.height),density.height-1);
                    if(Rand(i,j,3)>pixels[iz*density.width+ix].g/255f || total>=4092)continue;
                    float y=Height(x,z);if(float.IsNaN(y) || float.IsInfinity(y))continue;if(ground && (y+ground.transform.position.y<.4f || Mathf.Abs(Height(x+1,z)-y)>.72f || Mathf.Abs(Height(x,z+1)-y)>.72f))continue;
                    if(ground && Mathf.Abs(transform.position.x+x-12)<226 && Mathf.Abs(transform.position.z+z-10)<162)continue;
                    float size=Mathf.Lerp(.65f,1.4f,Rand(i,j,4));
                    Vector3 at=transform.TransformPoint(x,y-.025f,z);
                    batches[total/1023].Add(Matrix4x4.TRS(at,Quaternion.Euler(0,360*Rand(i,j,5),0),Vector3.one*size));total++;
                }
            }
            foreach(var b in batches)if(b.Count>0)Graphics.DrawMeshInstanced(blades,0,material,b,null,ShadowCastingMode.Off,true,gameObject.layer,camera,LightProbeUsage.Off);
        }
    }
}
