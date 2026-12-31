using System;
using System.IO;
using System.Globalization;

// One sigmoid per action. Several or none can succeed from the same observation.
public sealed class ActionValues {
    readonly int inputs,hidden,outputs,offset;
    readonly double[] weights;
    public ActionValues(int n,int h,int k,int seed){
        inputs=n;hidden=h;outputs=k;offset=(n+1)*h;
        weights=new double[offset+(h+1)*k];
        var random=new Random(seed);
        for(int i=0;i<weights.Length;i++)weights[i]=(random.NextDouble()-.5)*.8;
    }
    static double Dot(double[] x,double[] w,int start){
        double v=w[start++];
        for(int i=0;i<x.Length;i++)v+=x[i]*w[start+i];
        return v;
    }
    public double[] Predict(double[] x,double[] labels=null,double rate=0){
        if(x.Length!=inputs || (labels!=null && labels.Length!=outputs))throw new ArgumentException();
        var z=new double[hidden];
        for(int j=0;j<hidden;j++)z[j]=Math.Tanh(Dot(x,weights,j*(inputs+1)));
        var result=new double[outputs];
        var delta=new double[hidden];
        for(int a=0;a<outputs;a++){
            int b=offset+a*(hidden+1);
            result[a]=1/(1+Math.Exp(-Dot(z,weights,b)));
            if(labels==null)continue;
            double e=rate*(labels[a]-result[a]);
            weights[b]+=e;
            for(int j=0;j<hidden;j++){
                delta[j]+=e*weights[++b];
                weights[b]+=e*z[j];
            }
        }
        if(labels!=null)for(int j=0;j<hidden;j++){
            int b=j*(inputs+1);
            double e=delta[j]*(1-z[j]*z[j]);
            weights[b]+=e;
            for(int i=0;i<inputs;i++)weights[++b]+=e*x[i];
        }
        return result;
    }
    public void Save(string path,string version){
        File.WriteAllText(path,version+"\n"+string.Join(",",Array.ConvertAll(weights,
            v=>v.ToString("R",CultureInfo.InvariantCulture)))+"\n");
    }
    public void Load(string path,string version){
        var rows=File.ReadAllLines(path);
        if(rows.Length!=2 || rows[0]!=version)throw new InvalidDataException("Model version");
        var parts=rows[1].Split(',');
        if(parts.Length!=weights.Length)throw new InvalidDataException("Weight count");
        for(int i=0;i<parts.Length;i++){
            double v=double.Parse(parts[i],CultureInfo.InvariantCulture);
            if(double.IsNaN(v)||double.IsInfinity(v)||Math.Abs(v)>1000)throw new InvalidDataException("Invalid weight");
            weights[i]=v;
        }
    }
}
