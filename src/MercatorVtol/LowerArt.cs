using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace JP.MercatorVtol
{
    // Static, local-space render data shared by all aircraft. Only transforms
    // and the moving parts' animation state belong to the individual mount.
    internal static class LowerArt
    {
        sealed class Part
        {
            internal string name;
            internal Mesh mesh;
            internal Material surface;
        }
        static Part[][] art;
        static readonly Dictionary<string,Material> finishes=new();
        static Material Finish(string name)
        {
            string key=name.Contains("seal")?"rubber":name.Contains("Stage_")?"alloy":
                name.Contains("LiveryPaint")?"paint":name.Contains("barrel")||name.Contains("Muzzle")?"tube":"steel";
            if(finishes.TryGetValue(key,out var old)&&old)return old;
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Lower "+key,enableInstancing=true};
            float c=key=="rubber"?.105f:key=="steel"?.34f:.48f;
            m.SetColor("_BaseColor",new Color(c,c*1.02f,c*1.06f));
            m.SetFloat("_Metallic",key=="rubber"?0f:.63f);
            m.SetFloat("_Smoothness",key=="rubber"?.21f:.45f);
            if(name.Contains("TwoSided"))m.SetFloat("_Cull",0);
            return finishes[key]=m;
        }
        static Part[][] Read()
        {
            using var input=new BinaryReader(typeof(LowerArt).Assembly.GetManifestResourceStream("LowerMounts.bin"));
            if(input.ReadUInt32()!=0x35374341)throw new InvalidDataException("Lower mount format");
            var result=new Part[2][];
            V Vector()=>new V(input.ReadSingle(),input.ReadSingle(),input.ReadSingle());
            for(int k=0;k<2;k++){
                int count=input.ReadByte();
                if(count!=(k==0?23:28))throw new InvalidDataException("Lower part count");
                var parts=result[k]=new Part[count];
                for(int i=0;i<count;i++){
                    string name=input.ReadString();
                    var v=new V[input.ReadUInt16()];var n=new V[v.Length];
                    var tri=new int[input.ReadInt32()];
                    for(int j=0;j<v.Length;j++){v[j]=Vector();n[j]=Vector();}
                    for(int j=0;j<tri.Length;j++)tri[j]=input.ReadUInt16();
                    parts[i]=new Part{name=name,mesh=new Mesh{name=name,vertices=v,normals=n,triangles=tri}};
                }
            }
            if(input.BaseStream.Position!=input.BaseStream.Length)throw new InvalidDataException("Lower extra data");
            return result;
        }
        internal static IEnumerable<Transform> Attach(Transform frame,bool fore)
        {
            if(art==null||!art[0][0].mesh||!art[1][0].mesh)art=Read();
            foreach(var part in art[fore?0:1]){
                var node=new GameObject(part.name){layer=frame.gameObject.layer};
                node.transform.SetParent(frame,false);
                var filter=node.AddComponent<MeshFilter>();filter.sharedMesh=part.mesh;
                var renderer=node.AddComponent<MeshRenderer>();
                if(!part.surface){
                    renderer.sharedMaterial=Finish(part.name);
                    if(BatteryFinish.Apply(node.transform,Matrix4x4.identity,fore,_=>{})){
                        UnityEngine.Object.Destroy(part.mesh);
                        part.mesh=filter.sharedMesh;
                    }
                    part.surface=renderer.sharedMaterial;
                }else renderer.sharedMaterial=part.surface;
                yield return node.transform;
            }
        }
    }
}
