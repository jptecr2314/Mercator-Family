// Offline material baker. No game data in these maps.
using System;
using System.IO;
using System.IO.Compression;
using static System.Math;

static class BakeFinish
{
    const double Tau=2*PI;
    static double Sat(double v)=>Min(1,Max(0,v));
    static byte B(double v)=>(byte)Round(255*Sat(v));
    static double Frac(double v)=>v-Floor(v);
    static double Noise(int x,int y){
        unchecked{
            uint k=(uint)(x*92837111+y*689287499+91);
            k^=k>>16;k*=0x7feb352d;k^=k>>15;k*=0x846ca68b;k^=k>>16;
            return k/4294967295.0-.5;
        }
    }
    static double Patch(double u,double v,int n){
        int x=(int)(u*n),y=(int)(v*n);
        double a=Frac(u*n),b=Frac(v*n);
        return (1-b)*((1-a)*Noise(x,y)+a*Noise((x+1)%n,y))+
            b*((1-a)*Noise(x,(y+1)%n)+a*Noise((x+1)%n,(y+1)%n));
    }
    static double Dist(double a)=>Abs(Frac(a+.5)-.5);
    static double Mask(double d,double radius,int n)=>Sat(.5+n*(radius-Abs(d)));
    static readonly string[] stencil={
        "11110 10001 11111 10000",
        "10000 10001 10000 10000",
        "10000 10001 10000 10000",
        "11110 10001 11110 10000",
        "10000 10001 10000 10000",
        "10000 10001 10000 10000",
        "10000 01110 11111 11111"
    };
    static void Bake(BinaryWriter file,string type,int n){
        var color=new byte[4*n*n];var normal=new byte[color.Length];var mask=new byte[color.Length];
        var height=new double[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            double u=(x+.5)/n,v=(y+.5)/n;
            double grain=Noise(x,y), stain=Patch(u,v,7)+.55*Patch(u,v,21)+.25*Patch(u,v,43);
            double f=1+.075*stain+.052*grain, h=.014*grain,metal=.18,ao=1,smooth=.38;
            double r=.38,g=.43,b=.46;
            switch(type){
            case "Body":
            case "Shell":
                double seam=Min(Dist(u-.178),Dist(u-.838));
                double pin=Frac(v*12)-.5;
                double socket=Sqrt(Pow(seam-.022,2)+Pow(pin/12,2));
                double recess=Mask(seam,.003,n),lip=Mask(seam-.006,.003,n);
                double fastener=Mask(socket,.007,n),edge=Mask(socket-.008,.0018,n);
                double slot=fastener*Mask(pin/12+.004-seam*.18,.0015,n);
                h+=.055*lip-.18*recess-.10*fastener-.24*slot-.07*edge;
                f+=.10*lip-.48*recess-.13*fastener-.40*slot-.30*edge;
                ao-=.18*recess+.12*fastener;
                r=.415;g=.46;b=.495;
                if(type=="Body"){
                    // One service mark on the exposed face of the breech.
                    int col=(int)Floor((u-.376)*116),row=(int)Floor((.535-v)*105);
                    bool mark=col>=0&&col<23&&row>=0&&row<7&&stencil[row][col]=='1';
                    double dx=u-.636,dy=Abs(v-.50);
                    if(mark || (dx>0&&dx<.061&&dy<.039-dx*.64) || (dx>-.037&&dx<0&&dy<.009)){
                        r=.79;g=.80;b=.77;metal=.04;smooth=.25;
                    }
                    if(Abs(u-.768)<.017 || Abs(u-.735)<.004){
                        r=.82;g=.61;b=.23;smooth=.28;
                    }
                }
                if(seam<.014 && grain+.6*stain>.57){r=g=b=.66;metal=.60;}
                break;
            case "BoomPaint":
            case "BoomStock":
            case "BoomPiston":
            case "BoomMark":{
                bool piston=type=="BoomPiston",paint=type=="BoomPaint",yellow=type=="BoomMark";
                // Circumferential tool marks on the locking collar. The moving
                // tube instead picks up long axial streaks through its wiper.
                double brush=piston?Noise(x,113):Noise(y,319);
                double dirt=Patch(u,v,13)+.6*Patch(u,v,37)+.34*Patch(u,v,97);
                double edgeDist=Min(v,1-v);
                double edgeWear=Sat(1-edgeDist*24);
                double grime=Sat((stain+.50*dirt-.13)*2.1);
                double scar=Mask(Dist(2*u+.08*Sin(Tau*v)+.32),.002,n)*Sat(3*dirt);
                double nick=Sat(5*(dirt+.26*grain+.51*edgeWear-.57));
                double flake=Sat(2.8*(dirt+.49*edgeWear+.23*grain-.65));
                if(piston){
                    double rub=Noise(x,17)*.12+.07*Patch(u,0,64);
                    double score=(Noise(x,31)>.471?1:0)*Sat(1.2+2*stain);
                    double grease=Exp(-v*23)+Exp(-(1-v)*44);
                    r=.61;g=.635;b=.645;metal=.73;smooth=.49+.26*rub-.19*grease;
                    f+=rub+.15*brush-.105*grime-.22*score-.31*grease;
                    h+=.023*brush-.034*score;
                }else{
                    r=yellow?.86:paint?.46:.29;
                    g=yellow?.56:paint?.50:.325;
                    b=yellow?.15:paint?.525:.35;
                    double wear=Sat(nick*.6+flake+scar);
                    double oxide=Sat(grime+.34*edgeWear);
                    double machined=Sat(.20+edgeWear*.60+.28*brush);
                    double bare=.53+.11*brush;
                    r+=(bare-r)*wear;g+=(bare-g)*wear;b+=(bare-b)*wear;
                    f+=.099*dirt+.06*brush-.25*oxide-.13*edgeWear+.044*grain;
                    b-=.027*oxide;g-=.013*oxide;
                    metal=Sat((paint||yellow?.16:.44)+wear*.56);
                    smooth=.29+.11*machined+.17*wear-.12*grime;
                    ao=1-.13*edgeWear-.10*oxide;
                    h+=.03*grain-.065*flake-.04*nick-.057*scar+.01*brush;
                }
                break;
            }
            case "Steel":
            case "Slide":
                double brushing=Noise(x,13)*.052+Noise(y,11)*.035;
                double wipe=type=="Slide"?Exp(-u*12)+.55*Exp(-(1-u)*15):0;
                r=.56;g=.585;b=.61;
                f+=brushing-.245*wipe;
                h+=brushing*.18;metal=.71;smooth=.56-.21*wipe+.36*brushing;
                if(type=="Slide"){
                    double wear=Mask(u-.849,.003,n)+Mask(u-.872,.003,n);
                    f-=.29*wear;h-=.052*wear;
                }
                break;
            case "Seal":
                r=.145;g=.164;b=.18;metal=.10;smooth=.28;
                double groove=Mask(Dist(u*3)/3,.011,n);
                f+=.11*stain-.24*groove;h-=.085*groove;
                break;
            case "Hose":
            case "Cloth":
                bool fabric=type=="Cloth";
                r=fabric?.745:.105;g=fabric?.736:.123;b=fabric?.68:.13;
                metal=0;smooth=.17;
                double braid=Sin(Tau*(u*27+v*10))*Sin(Tau*(u*27-v*10));
                f+=braid*.061+.14*stain;h+=braid*.053;
                if(fabric){
                    double hem=Mask(Dist(v),.041,n);
                    double stitch=Mask(Dist(v)-.028,.005,n)*Mask(Dist(u*18)/18,.018,n);
                    f-=.28*hem-.18*stitch;h+=.054*hem-.05*stitch;
                    f-=.18*Cos(Tau*v);
                }else if(Abs(u-.126)<.012 || Abs(u-.164)<.005){r=.44;g=.39;b=.255;}
                break;
            }
            int k=y*n+x,i=k*4;
            height[k]=h;
            color[i]=B(r*f);color[i+1]=B(g*f);color[i+2]=B(b*f);color[i+3]=255;
            mask[i]=B(metal);mask[i+1]=B(ao);mask[i+3]=B(smooth-.078*stain+.075*grain);
        }
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            int i=(y*n+x)*4;
            double dx=(height[y*n+(x+n-1)%n]-height[y*n+(x+1)%n])*1.5;
            double dy=(height[((y+n-1)%n)*n+x]-height[((y+1)%n)*n+x])*1.5;
            double q=.5/Sqrt(1+dx*dx+dy*dy);
            normal[i]=B(.5+dx*q);normal[i+1]=B(.5+dy*q);normal[i+2]=B(.5+q);normal[i+3]=255;
        }
        file.Write(type);file.Write(n);file.Write(color);file.Write(normal);file.Write(mask);
    }
    static void Main(string[] args){
        using(var stream=File.Create(args[0]))
        using(var data=new DeflateStream(stream,CompressionLevel.Optimal))
        using(var file=new BinaryWriter(data)){
            file.Write(11);
            Bake(file,"Body",512);Bake(file,"Shell",256);
            Bake(file,"Steel",128);Bake(file,"Slide",256);Bake(file,"Seal",128);
            Bake(file,"BoomPaint",512);Bake(file,"BoomStock",512);
            Bake(file,"BoomPiston",256);Bake(file,"BoomMark",128);
            Bake(file,"Cloth",128);Bake(file,"Hose",128);
        }
    }
}
