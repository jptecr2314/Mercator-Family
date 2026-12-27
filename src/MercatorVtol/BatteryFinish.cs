// Project the paint atlas in the stowed frame before applying yaw and pitch.
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using UV=UnityEngine.Vector2;
internal static class BatteryFinish
{
 static Texture2D color,relief;
 static readonly Dictionary<int,Material> palette=new();
 static Texture2D Map(string file, bool linear){
   using var stream=typeof(BatteryFinish).Assembly.GetManifestResourceStream(file);
   using var bytes=new System.IO.MemoryStream();stream.CopyTo(bytes);
   var map=new Texture2D(2,2,TextureFormat.RGBA32,true,linear){name=file,filterMode=FilterMode.Trilinear,anisoLevel=8,wrapMode=TextureWrapMode.Clamp};
   if(!ImageConversion.LoadImage(map,bytes.ToArray(),true))throw new InvalidOperationException(file);
   return map;
 }
 static Material Surface(Material source,int role){
   if(palette.TryGetValue(source.GetInstanceID(),out var held)&&held)return held;
   if(!color){color=Map("BatteryPaint.png",false);relief=Map("BatteryNormal.png",true);}
   var m=new Material(source){name="AC75 "+source.name};
   m.SetTexture("_BaseMap",color);m.SetTexture("_MainTex",color);
   m.SetTextureOffset("_BaseMap",UV.zero);m.SetTextureScale("_BaseMap",UV.one);
   float grey=role==1?.72f:role==2?.90f:role==3?.74f:.706f;
   m.SetColor("_BaseColor",new Color(grey,grey,grey,1));
   if(!source.GetTexture("_BumpMap")){
      m.SetTexture("_BumpMap",relief);m.SetFloat("_BumpScale",.6f);
      m.SetFloat("_Metallic",.14f);m.SetFloat("_Smoothness",.31f);
   }
   if(role==1){m.SetFloat("_Metallic",.45f);m.SetFloat("_Smoothness",.36f);}
   m.EnableKeyword("_NORMALMAP");
   palette[source.GetInstanceID()]=m;return m;
 }
 static UV Atlas(int k,float u,float v){
   float x=Mathf.Clamp01(u),y=Mathf.Clamp01(v);
   return k<0?new UV((2+x*2044)/2048,(1540+504*y)/2048):
    new UV((k%4*512+5+x*502)/2048,(3-k/4)*.25f+(5+y*502)/2048);
 }
 static float Angle(float right,float fwd)=>.5f+Mathf.Atan2(right,fwd)/(2*Mathf.PI);
 static float Strip(float a,float origin){
    if(a-origin>.5f)return a-1;
    if(a-origin<-.5f)return a+1;
    return a;
 }
 public static bool Apply(Transform part,Matrix4x4 local,bool fore,Action<string> log){
    var name=part.name;
    var renderer=part.GetComponent<MeshRenderer>();
    var filter=part.GetComponent<MeshFilter>();
    bool sleeve=name.Contains("_Stage_"),panel=name.Contains("SHGT_LiveryPaint"),
        barrel=name.Contains("FIT___30_barrel")||name.Contains("_Muzzle_"),collar=name.Contains("BaseCollar")&&panel,
        shroud=name.Contains("FGA57_Barrel"),pitch=name.Contains("PitchRotor"),yaw=name.Contains("YawRotor");
    // Retain the joint, axle, rubber and mechanical finishes.
    if(!sleeve&&!barrel&&!panel ||name.Contains("___fixed___"))return false;
    Mesh prev=filter.sharedMesh;
    if(prev.subMeshCount!=1||!prev.isReadable)throw new Exception(name+" unreadable");
    var source=renderer.sharedMaterial;
    var points=prev.vertices;var normals=prev.normals;var tri=prev.triangles;
    var v=points.Select(p=>local.MultiplyPoint3x4(p)).ToArray();
    var box=new Bounds(v[0],V.zero);foreach(var p in v)box.Encapsulate(p);
    var center=box.center;var half=box.extents;
    int fc=tri.Length/3;
    var fn=new V[fc];var parent=new int[fc];var adj=new Dictionary<V,List<int>>();
    int Find(int k){while(k!=parent[k])k=parent[k];return k;}
    for(int i=0;i<fc;i++){
       parent[i]=i;
       var a=v[tri[i*3]];var b=v[tri[i*3+1]];var c=v[tri[i*3+2]];
       fn[i]=V.Cross((b-a).normalized,(c-a).normalized).normalized;
       if(sleeve||barrel||shroud||collar)continue;
       foreach(var p in new[]{a,b,c}){
         var key=new V(Mathf.Round(p.x*5000),Mathf.Round(p.y*5000),Mathf.Round(p.z*5000));
         if(!adj.TryGetValue(key,out var around))adj[key]=around=new List<int>();
         foreach(int other in around)if(V.Dot(fn[i],fn[other])>.996f)parent[Find(i)]=Find(other);
         around.Add(i);
       }
    }
    var faces=new Dictionary<int,Bounds>();
    for(int i=0;i<tri.Length;i++){
       int k=Find(i/3);V p=v[tri[i]];
       if(!faces.TryGetValue(k,out var b))b=new Bounds(p,V.zero);
       b.Encapsulate(p);faces[k]=b;
    }
    var pos=new V[tri.Length];var norm=new V[tri.Length];var uv=new UV[tri.Length];
    var used=new HashSet<int>();
    for(int f=0;f<fc;f++){
      var n=fn[f];var b=faces[Find(f)];
      bool x=Mathf.Abs(n.x)>.86f,y=Mathf.Abs(n.y)>.86f,z=Mathf.Abs(n.z)>.86f;
      V first=v[tri[f*3]]-center;
      for(int i=f*3;i<f*3+3;i++){
        int index=tri[i];V p=v[index],q=p-center;
        pos[i]=points[index];norm[i]=normals[index];
        float u=.5f,vv=.5f;int id=7;
        float Unit(float a,float span)=>span>.00001f?.5f+a/span:.5f;
        if(sleeve||collar){
           if(y){
             id=4;u=Unit(q.x,half.x*2);vv=Unit(q.z,half.z*2);
           }else{
             float relative=Strip(Angle(-q.x,q.z),Angle(-first.x,first.z));
             if(sleeve){
                id=-1;u=relative;
                // The outer sleeve masks the top of its successor. Keep marks
                // on the visible stroke and out of the overlap.
                vv=(p.y-box.min.y)/(fore?.7925f:.5732f);
                if(n.x*first.x+n.z*first.z<0){
                   // Inside the sleeve there is no scale or stencil.
                   id=6;u=relative;vv=Unit(q.y,box.size.y);
                }else if(!name.Contains(fore?"Stage_04_":"Stage_06_")){
                   // Earlier stages only carry the turned lines and wiper.
                   u=.163f+.065f*relative;
                }
             }else{id=6;u=Unit(q.y,box.size.y);vv=relative;}
           }
        }else if(barrel){
           id=13;u=Unit(q.z,box.size.z);vv=Strip(Angle(q.x,q.y),Angle(first.x,first.y));
        }else if(shroud){
           id=z?6:14;u=Unit(q.z,box.size.z);vv=Unit(x?q.y:q.x,x?box.size.y:box.size.x);
        }else{
           V d=p-b.center;
           float w=x?b.size.z:b.size.x,h=y?b.size.z:b.size.y;
           u=x?Unit(d.z*Mathf.Sign(n.x),w):Unit(d.x*(z?-Mathf.Sign(n.z):1),w);
           vv=Unit(y?d.z*Mathf.Sign(n.y):d.y,h);
           id=yaw?6:7;
           if(w>.29f&&h>.275f&&(x||y||z)){
              if(yaw)id=x?5:z?9:7;
              if(pitch)id=x?(b.center.z<center.z+.20f?7:10):y?7:6;
           }else if(Mathf.Max(w,h)>.29f&&Mathf.Min(w,h)>.046f){
              id=11;if(h>w){float t=u;u=vv;vv=t;}
           }else if(yaw&&b.size.y<.08f&&y&&b.size.z>.3f)id=6;
        }
        used.Add(id);uv[i]=Atlas(id,u,vv);
      }
    }
    var mesh=new Mesh{name="AC75 finish "+prev.name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
    mesh.vertices=pos;mesh.normals=norm;mesh.uv=uv;mesh.triangles=Enumerable.Range(0,tri.Length).ToArray();mesh.RecalculateTangents();mesh.RecalculateBounds();
    if((mesh.bounds.size-prev.bounds.size).sqrMagnitude>.000001f||!uv.All(t=>t.x>=0&&t.x<=1&&t.y>=0&&t.y<=1))throw new Exception("face check "+name);
    var material=Surface(source,sleeve?1:barrel?2:shroud?3:4);
    filter.sharedMesh=mesh;renderer.sharedMaterial=material;
    log($"COAT {name} faces={fc} charts={string.Join(",",used)} base={material.GetTexture("_BaseMap").name} bump={material.GetTexture("_BumpMap").name}");
    return true;
 }
}