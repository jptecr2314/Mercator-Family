using System;
using JpT.NuclearOption.Mercator.Assets;
using UnityEngine;

namespace JP.MercatorVtol
{
    // Only the dimensions of the new housings are authored here. Intersect
    // their outlines with the installed airframe once during registration.
    internal sealed class PortFit : IDisposable
    {
        internal readonly AeroPart Part;
        internal readonly Mesh Skin;
        internal readonly Vector3 Pivot;
        internal readonly Vector3[] Seat, Line;
        internal readonly float Radius;
        internal readonly Material Paint;
        internal readonly int PaintSlot;
        internal readonly Vector2 Centre,Right,Up;
        internal Vector2 Project(Vector3 v)
        {
            // Project the shoe onto its host panel. Fold the long housing onto
            // a narrow band next to the opening rather than sampling across UV islands.
            float u=v.x+.44f*(float)Math.Tanh(Mathf.Max(0,v.z-.30f)*1.15f);
            return Centre+Right*u+Up*v.y;
        }

        internal PortFit(Transform root, string path, Vector3 datum, double station, float radius,
            double width, double bottom, double top, bool front=false, bool middle=false)
        {
            Part=root.Find(path).GetComponent<AeroPart>();
            var filter=Part.GetComponent<MeshFilter>();
            Skin=NativeMeshCopy.Read(filter.sharedMesh);
            try
            {
                // Use the three design datums shared with the original housings.
                // Preserve the mount reference independently of the part transform.
                // Only the installed mesh supplies the intersection depths.
                var xyz=Skin.vertices;
                for(int i=0;i<xyz.Length;i++)xyz[i]+=datum;
                var indices=Skin.triangles;
                int face=-1; Vector2 c=default,dx=default,dv=default;
                var tex=Skin.uv;
                // Port side is the minimum local X at this station.
                double Surface(double y,double z)
                {
                    double edge=double.PositiveInfinity;
                    for(int i=0;i<indices.Length;i+=3)
                    {
                        var a=xyz[indices[i]];
                        var b=xyz[indices[i+1]];
                        var d=xyz[indices[i+2]];
                        if((y<a.y && y<b.y && y<d.y)||(y>a.y && y>b.y && y>d.y)||
                           (z<a.z && z<b.z && z<d.z)||(z>a.z && z>b.z && z>d.z)) continue;
                        double by=b.y-a.y,bz=b.z-a.z,dy=d.y-a.y,dz=d.z-a.z;
                        double determinant=by*dz-bz*dy;
                        if(Math.Abs(determinant)<1e-8)continue;
                        double p=((y-a.y)*dz-(z-a.z)*dy)/determinant;
                        double q=((z-a.z)*by-(y-a.y)*bz)/determinant;
                        if(p>=-1e-6 && q>=-1e-6 && p+q<=1.000001)
                            {
                            var x=a.x+p*(b.x-a.x)+q*(d.x-a.x);
                            if(x>=edge)continue;
                            edge=x;
                            if(y!=-.192 || z!=station)continue;
                            face=i;
                            var start=tex[indices[i]];
                            var db=tex[indices[i+1]]-start;
                            var dd=tex[indices[i+2]]-start;
                            c=start+db*(float)p+dd*(float)q;
                            dx=(dd*(float)by-db*(float)dy)/(float)determinant;
                            dv=(db*(float)dz-dd*(float)bz)/(float)determinant;
                        }
                    }
                    if(double.IsInfinity(edge))throw new InvalidOperationException("No port skin at "+path);
                    return edge;
                }

                const double centerY=-.192;
                double centerX=Surface(centerY,station)+.224;
                if(face<0)throw new InvalidOperationException("No paint surface at "+path);
                Centre=c;Right=dx;Up=dv;
                int mat=0;
                while(mat+1<Skin.subMeshCount&&face>=Skin.GetIndexCount(mat)){
                    face-=(int)Skin.GetIndexCount(mat++);
                }
                PaintSlot=mat;
                Paint=filter.GetComponent<MeshRenderer>().sharedMaterials[mat];
                Radius=radius;
                Pivot=new Vector3((float)Math.Round(centerX,4),(float)centerY,(float)station);
                Vector3[] Outline(double w,double lo,double hi,double corner)
                {
                    var contour=new Vector3[48];
                    int count=0;
                    void Add(double x,double y)
                    {
                        double depth=centerX-Surface(centerY+y,station+x);
                        if(!(depth>.08 && depth<.39))
                            throw new InvalidOperationException("Port fit out of range at "+path);
                        contour[count++]=new Vector3((float)Math.Round(x,4),(float)Math.Round(y,4),
                            (float)Math.Round(depth,4));
                    }
                    for(int k=0;k<4;k++)
                    {
                        double x=(k==0||k==3)?w-corner:corner-w;
                        double y=k<2?hi-corner:lo+corner;
                        for(int j=0;j<=4;j++){
                            double angle=(k+j*.25)*Math.PI*.5;
                            Add(x+corner*Math.Cos(angle),y+corner*Math.Sin(angle));
                        }
                        for(int j=1;j<8;j++){
                            double t=j/8.0;
                            if(k%2==1)Add(k==1?-w:w,y+t*(lo+hi-2*y));
                            else Add(x*(1-2*t),k==0?hi:lo);
                        }
                    }
                    return contour;
                }
                Seat=Outline(width,bottom,top,.154);
                Line=Outline(width+(front?.078:.34),bottom-(middle?.06:.125),top+.086,.068);
            }
            catch { Dispose(); throw; }
        }

        public void Dispose(){ if(Skin)UnityEngine.Object.Destroy(Skin); }
    }
}
