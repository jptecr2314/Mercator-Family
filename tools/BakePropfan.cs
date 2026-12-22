using System;
using System.IO;

// Original mono loops. Bake once at build time, never synthesize on the audio thread.
static class BakePropfan
{
    const int Rate=24000, Seconds=4, N=Rate*Seconds;
    const double Tau=2*Math.PI;
    static double Tone(double hz,double t)=>Math.Sin(Tau*hz*t);

    // Circular band-limited noise. Warm the filter with the previous pass.
    static double[] Band(Random seed,double lo,double hi)
    {
        double a=1-Math.Exp(-Tau*lo/Rate), b=1-Math.Exp(-Tau*hi/Rate);
        var white=new double[N];var result=new double[N];
        for(int i=0;i<N;i++)white[i]=seed.NextDouble()*2-1;
        double low=0,mid=0,top=0,energy=0;
        for(int pass=0;pass<2;pass++)
        for(int i=0;i<N;i++){
            mid+=b*(white[i]-mid);top+=b*(mid-top);low+=a*(top-low);
            result[i]=top-low;
            if(pass==1)energy+=result[i]*result[i];
        }
        double scale=Math.Sqrt(N/energy);
        for(int i=0;i<N;i++)result[i]*=scale;
        return result;
    }
    static void Main(string[] args)
    {
        var seed=new Random(751010);
        using(var w=new BinaryWriter(File.Create(args[0]))){
            w.Write(Rate);w.Write(N);
            foreach(string name in new[]{"Rotor","Cabin","Core","Wash","Hull","Far"}){
                var rumble=Band(seed,44,240);var rush=Band(seed,270,1450);
                var hiss=Band(seed,1500,5600);var flutter=Band(seed,1,9);
                w.Write(name);
                for(int i=0;i<N;i++){
                    double t=(double)i/Rate;
                    // 3000 engine rpm x .247 reduction x 10 blades / 60.
                    // Both rows pass at 123.5 Hz, interacting twice per passage.
                    double a=Tau*123.5*t+.045*flutter[i]+.08*Tone(2.25,t);
                    double beat=Math.Sin(a),cross=Math.Sin(2*a+.41);
                    double chop=1+.24*beat+.16*cross+.08*flutter[i];
                    double growl=.63*beat+.71*cross+.22*Math.Sin(3*a)+.18*Math.Sin(4*a+.88)
                        +.09*Math.Sin(6*a)+.055*Math.Sin(9*a);
                    double low=rumble[i],air=rush[i],high=hiss[i];
                    double sample;
                    switch(name){
                        case "Rotor":sample=.116*(growl+chop*(.64*low+.48*air+.19*high));break;
                        case "Cabin":sample=.071*(.78*beat+.53*cross+.68*low+.16*air);break;
                        case "Core":sample=.0585*(.76*air+.45*high+.23*Tone(1740,t)+.13*Tone(2560,t));break;
                        case "Wash":sample=.041*(.83*low+.76*air+.37*high)*(1+.08*flutter[i]);break;
                        case "Hull":sample=.049*(low+.24*air+.16*Tone(350,t));break;
                        default:sample=.123*(.87*beat+.61*cross+.82*low+.16*air);break;
                    }
                    w.Write((short)Math.Round(32767*Math.Tanh(sample)));
                }
            }
        }
    }
}
