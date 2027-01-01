using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;

// One observation represents a possible departure from the median.
// The label is measured by playing the rest of the crossing in DOSBox.
public partial class Frog {
    public static bool Samples;
    public static double Cutoff=.65;
    public static string Model;
    const int Width=50;
    const string Schema="Frogger-River-50-24-1-v1";
    ActionValues net;
    int lastProbe=-100,probes;
    static readonly int[] Offset={-48,-32,-20,-10,0,10,20,32,48};
    double[] Features(int x){
        var f=new double[Width];
        int j=0;
        for(int i=1;i<=5;i++){
            int source=x+Shift(i)-(int)Math.Round(Velocity(6+i)*(2+5*(i-1)));
            foreach(int offset in Offset){
                int a=source+offset;
                if(source<6 && i==3)a=Math.Max(0,offset+12);
                f[j++]=a<0 || a>=640?-1:Surface(6+i,a)?1:0;
            }
        }
        f[j++]=(target-x)/80.0;
        f[j++]=x/640.0;
        f[j++]=Bits(homes)/5.0;
        f[j++]=target==96?1:0;
        f[j++]=target==544?1:0;
        return f;
    }
    int ForecastTrial(out int farthest){
        int savedTarget=target;
        farthest=6;
        int key=Up,next=0;
        try{
            Core.CaptureDecision();
            for(int t=0;t<140;t++){
                if(t>=next && key!=0){
                    Core.Tap(key);t+=3;
                    next=t+(farthest==11?1:2);
                    key=0;
                    if(t>=140)break;
                }
                Core.Run();
                if(t+1<next)continue;
                Core.Copy(pixels);
                if(farthest==11 && (Occupied()&~homes)!=0)return 1;
                if(Find(0)>=0)return 0;
                for(int l=7;l<=11;l++){
                    int u=Find(l);
                    if(u<0)continue;
                    farthest=Math.Max(farthest,l);
                    key=Choose(u,l);break;
                }
            }
            return -1;
        }finally{
            target=savedTarget;
            Core.RestoreDecision();
            // The caller restores its observation, which is not serialized by the core.
        }
    }
    int Departure(int t,int x,int planned,StreamWriter data){
        if(net==null && data==null)return planned;
        if(!Clear(x,7,2) || !Clear(x+Shift(2),8,7))return planned;
        int gaps=0;
        for(int i=3;i<=5;i++)if(!Clear(x+Shift(i),6+i,2+5*(i-1)))gaps++;
        if(gaps>1)return planned;
        var f=Features(x);
        if(data!=null && (planned==Up || (probes<6 && t-lastProbe>=11))){
            lastProbe=t;probes++;
            int high;
            var saved=(int[])pixels.Clone();
            int success=ForecastTrial(out high);
            Array.Copy(saved,pixels,pixels.Length);
            data.WriteLine(string.Join(",",visits,t,target,x,planned,high,success)+","+
                string.Join(",",Array.ConvertAll(f,z=>z.ToString("R",CultureInfo.InvariantCulture))));
        }
        if(net==null)return planned;
        double p=net.Predict(f)[0];
        if(planned==Up)return p<.22?0:Up;
        return p>=Cutoff?Up:0;
    }
}
