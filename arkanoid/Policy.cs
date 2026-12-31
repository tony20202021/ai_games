using System;
using System.IO;
using System.Collections.Generic;

// Imitation learning: five observations -> tanh layer -> three arrow probabilities.
public class Policy {
    const int H=24, N=6*H;
    double[] w=new double[N+3*(H+1)];
    double[] a=new double[H+1], p=new double[3];
    static double[] Features(double x,double y,double vx,double vy,double paddle) {
        return new double[]{1,Math.Max(-3,Math.Min(3,(x-paddle)/32)),(y-180)/160,vx/240,vy/360,(x-256)/175};
    }
    int Forward(double[] f) {
        a[H]=1;
        for(int i=0;i<H;i++){
            double s=0;
            for(int j=0;j<6;j++) s+=w[6*i+j]*f[j];
            a[i]=Math.Tanh(s);
        }
        int best=0;
        for(int k=0;k<3;k++){
            p[k]=0;
            for(int i=0;i<=H;i++) p[k]+=a[i]*w[N+k*(H+1)+i];
            if(p[k]>p[best]) best=k;
        }
        double max=p[best],sum=0;
        for(int k=0;k<3;k++) sum+=(p[k]=Math.Exp(p[k]-max));
        for(int k=0;k<3;k++) p[k]/=sum;
        return best-1;
    }
    public int Choose(int x,int y,double vx,double vy,int paddle){
        if(x<0||paddle<0) return 0;
        return Forward(Features(x,y,vx,vy,paddle));
    }
    void Step(double[] f,int label,double rate,double[] output=null) {
        if(output==null) output=w;
        Forward(f);
        for(int i=0;i<=H;i++){
            double grad=0;
            for(int k=0;k<3;k++){
                double delta=(k==label+1?1:0)-p[k];
                int idx=N+k*(H+1)+i;
                grad+=delta*w[idx];
                output[idx]+=rate*delta*a[i];
            }
            if(i<H) for(int j=0;j<6;j++) output[6*i+j]+=rate*grad*(1-a[i]*a[i])*f[j];
        }
    }
    // REINFORCE. Accumulate all gradients at the policy used for sampling.
    class Decision {
        public double[] f; public int action; public long ms; public double reward;
    }
    readonly List<Decision> trace=new List<Decision>();
    readonly Random rng=new Random();
    public int Sample(int x,int y,double vx,double vy,int paddle,long ms) {
        if(x<0||paddle<0) return 0;
        var f=Features(x,y,vx,vy,paddle);
        Forward(f);
        double u=rng.NextDouble();
        int action=u<p[0]?-1:u<p[0]+p[1]?0:1;
        trace.Add(new Decision{f=f,action=action,ms=ms});
        return action;
    }
    public void Override(){ if(trace.Count>0) trace.RemoveAt(trace.Count-1); }
    public void Reward(double value) {
        if(trace.Count>0) trace[trace.Count-1].reward+=value;
    }
    public int Learn(string path) {return Learn(path,1.0);}
    public int Learn(string path,double rateFactor) {
        if(!(rateFactor>0 && rateFactor<=1)) throw new ArgumentOutOfRangeException("rateFactor");
        if(trace.Count==0) throw new Exception("No playable frames");
        double[] gradient=new double[w.Length];
        double g=0;
        long next=trace[trace.Count-1].ms;
        for(int t=trace.Count-1;t>=0;t--){
            Decision d=trace[t];
            g=d.reward+(d.reward<0?0:g*Math.Exp((d.ms-next)/1200.0));
            next=d.ms;
            Step(d.f,d.action,g,gradient);
        }
        double norm=0;
        foreach(double v in gradient) norm+=v*v;
        if(!(norm>0)) throw new Exception("No learning signal");
        double scale=rateFactor*Math.Min(0.003,0.12/Math.Sqrt(norm));
        using(var writer=new BinaryWriter(File.Create(path+".tmp")))
            for(int i=0;i<w.Length;i++) writer.Write(w[i]+scale*gradient[i]);
        if(File.Exists(path)) File.Replace(path+".tmp",path,null);
        else File.Move(path+".tmp",path);
        return trace.Count;
    }
    public void Load(string file) {
        using(var reader=new BinaryReader(File.OpenRead(file)))
            for(int i=0;i<w.Length;i++) w[i]=reader.ReadDouble();
    }
    public void Train(string data,string model) {
        var random=new Random(42);
        var rows=new List<Tuple<double[],int>>();
        foreach(string line in File.ReadLines(data)){
            if(line.StartsWith("ms,")) continue;
            int[] r=Array.ConvertAll(line.Split(','),int.Parse);
            if(r[1]>=0 && r[5]>=0) rows.Add(Tuple.Create(Features(r[1],r[2],r[3],r[4],r[5]),r[7]));
        }
        int n=rows.Count*4/5;
        if(n<100) throw new Exception("Insufficient teacher data");
        for(int i=0;i<w.Length;i++) w[i]=random.NextDouble()-0.5;
        for(int epoch=0;epoch<140;epoch++){
            for(int i=n-1;i>0;i--){
                int j=random.Next(i+1);
                var tmp=rows[i];rows[i]=rows[j];rows[j]=tmp;
            }
            for(int i=0;i<n;i++) Step(rows[i].Item1,rows[i].Item2,0.035/(1+epoch*0.04));
        }
        int correct=0,idle=0;
        for(int i=n;i<rows.Count;i++){
            if(Forward(rows[i].Item1)==rows[i].Item2) correct++;
            if(rows[i].Item2==0) idle++;
        }
        Console.WriteLine("Train {0}, validation {1}, correct {2}, idle baseline {3}",n,rows.Count-n,correct,idle);
        using(var writer=new BinaryWriter(File.Create(model))) foreach(double value in w) writer.Write(value);
    }
}
