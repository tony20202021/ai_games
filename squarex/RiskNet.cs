using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;

// Predict a collision within three moves, given a board and one legal action.
public sealed class RiskNet {
    const int Width=16, Hidden=12;
    readonly double[] w=new double[(Width+1)*Hidden+1];
    readonly double[] h=new double[Hidden];
    const int Output=Width*Hidden;
    public static double[] Features(Board b,int p,int d){
        int q=p+Board.Step[d];
        var x=new double[Width];x[0]=1;
        foreach(int e in b.Enemies)x[1+Math.Min(Board.Distance(e,q),4)]+=0.5;
        x[6]=(b.Pink&(1UL<<q))!=0?1:0;
        x[7]=b.Blue!=0?1:0;
        x[8]=b.Pink!=0?1:0;
        x[9]=(Board.Road[p,d]&b.Trail)==0?1:0;
        x[10]=Board.Count(b.Open)/20.0;
        x[11]=Board.Distance(35,q)/10.0;
        for(int k=0;k<4;k++)if((Board.Road[q,k]&b.Allowed)!=0){
            int r=q+Board.Step[k];
            if(p==r)continue;
            int nearest=5;
            foreach(int e in b.Enemies)nearest=Math.Min(nearest,Board.Distance(r,e));
            x[12]+=0.33;
            if(nearest>=2)x[13]+=0.33;
            if((b.Pink&(1UL<<r))!=0)x[14]=1;
            x[15]=Math.Max(x[15],nearest/5.0);
        }
        return x;
    }
    public double Predict(double[] x){
        double z=w[Output+Hidden];
        for(int j=0;j<Hidden;j++){
            double a=0;
            for(int i=0;i<Width;i++)a+=x[i]*w[j*Width+i];
            h[j]=Math.Tanh(a);
            z+=h[j]*w[Output+j];
        }
        return 1/(1+Math.Exp(-z));
    }
    public sealed class Dataset {
        public readonly List<double[]> X=new List<double[]>();
        public readonly List<bool> Y=new List<bool>();
        public void Finish(bool lost){
            while(Y.Count<X.Count)Y.Add(lost && X.Count-Y.Count<=3);
        }
    }
    public void Train(Dataset data){
        var rng=new Random(62421);
        for(int i=0;i<w.Length;i++)w[i]=(rng.NextDouble()-0.5)*0.4;
        int n=data.X.Count;
        int[] order=new int[n];
        for(int i=0;i<n;i++)order[i]=i;
        for(int epoch=0;epoch<7;epoch++){
            double rate=0.025/(1+epoch*0.4);
            for(int i=n-1;i>=0;i--){
                int k=rng.Next(i+1),id=order[k];order[k]=order[i];order[i]=id;
                var x=data.X[id];
                double delta=rate*((data.Y[id]?1:0)-Predict(x));
                for(int j=0;j<Hidden;j++){
                    double back=delta*w[Output+j]*(1-h[j]*h[j]);
                    w[Output+j]+=delta*h[j];
                    for(int t=0;t<Width;t++)w[j*Width+t]+=back*x[t];
                }
                w[Output+Hidden]+=delta;
            }
        }
        Console.WriteLine("Training moves "+n);
    }
    public void Save(string path){
        File.WriteAllLines(path,Array.ConvertAll(w,v=>v.ToString("R",CultureInfo.InvariantCulture)));
    }
    public static RiskNet Load(string path){
        var net=new RiskNet();
        var rows=File.ReadAllLines(path);
        if(rows.Length!=net.w.Length)throw new FormatException("Unexpected network size");
        for(int i=0;i<rows.Length;i++)net.w[i]=double.Parse(rows[i],CultureInfo.InvariantCulture);
        return net;
    }
}
