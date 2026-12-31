using System;
using System.IO;
using System.Globalization;

// Log-odds correction on top of a frozen risk model, fit from recorded actions.
public sealed class TurnHistory {
    readonly double[] weights;
    double[] last,older;
    public TurnHistory(int width){weights=new double[width];}
    public static TurnHistory Load(string file){
        if(string.IsNullOrEmpty(file))return null;
        var rows=File.ReadAllLines(file);
        if(rows.Length!=16 && rows.Length!=32)throw new FormatException("Invalid correction width");
        var model=new TurnHistory(rows.Length);
        for(int i=0;i<rows.Length;i++)model.weights[i]=double.Parse(rows[i],CultureInfo.InvariantCulture);
        return model;
    }
    public void Reset(){last=null;older=null;}
    public void Remember(double[] observed){older=last;last=observed;}
    static double[] Encode(double[] x,double[] last,double[] older){
        var values=new double[32];
        Array.Copy(x,values,16);
        if(last==null)return values;
        values[16]=1;
        values[17]=last[1]+last[2];
        values[18]=last[3];
        values[19]=last[7];
        values[20]=last[8]-x[8];
        values[21]=last[9];
        values[22]=last[10]-x[10];
        values[23]=last[13]-x[13];
        values[24]=last[15]-x[15];
        values[25]=(last[1]+last[2])*(x[1]+x[2]);
        if(older==null)return values;
        values[26]=older[1]+older[2];
        values[27]=older[3];
        values[28]=older[7];
        values[29]=older[8]-x[8];
        values[30]=older[13]-x[13];
        values[31]=older[15]-x[15];
        return values;
    }
    static double Logit(double p){return Math.Log(Math.Max(1e-10,p)/Math.Max(1e-10,1-p));}
    double Output(double z,double[] x){
        for(int i=0;i<weights.Length;i++)z+=weights[i]*x[i];
        return 1/(1+Math.Exp(-z));
    }
    public double Predict(double p,double[] x){return Output(Logit(p),Encode(x,last,older));}
    void Fit(RiskNet net,RiskNet.Dataset data){
        int n=data.X.Count;
        var rows=new double[n][];
        var offset=new double[n];
        for(int i=0;i<n;i++){
            if(data.Starts.Contains(i))Reset();
            var x=data.X[i];
            rows[i]=Encode(x,last,older);
            offset[i]=Logit(net.Predict(x));
            Remember(x);
        }
        var gradient=new double[weights.Length];
        for(int epoch=0;epoch<240;epoch++){
            Array.Clear(gradient,0,gradient.Length);
            for(int i=0;i<n;i++){
                double error=(data.Y[i]?1:0)-Output(offset[i],rows[i]);
                for(int j=0;j<weights.Length;j++)gradient[j]+=rows[i][j]*error;
            }
            for(int j=0;j<weights.Length;j++)weights[j]+=1.5*(gradient[j]-4*weights[j])/n;
        }
        Reset();
    }
    string Evaluate(RiskNet net,RiskNet.Dataset data){
        double brier=0,entropy=0;
        int n=data.X.Count;
        for(int i=0;i<n;i++){
            if(data.Starts.Contains(i))Reset();
            var x=data.X[i];
            double p=Predict(net.Predict(x),x),y=data.Y[i]?1:0;
            brier+=(p-y)*(p-y);
            entropy-=Math.Log(Math.Max(1e-10,y==1?p:1-p));
            Remember(x);
        }
        return string.Join(",",n,data.Y.FindAll(v=>v).Count,(brier/n).ToString("F6",CultureInfo.InvariantCulture),(entropy/n).ToString("F6",CultureInfo.InvariantCulture));
    }
    public static void Study(string network,string folder){
        var net=RiskNet.Load(network);
        var train=RiskNet.ReadSet(Path.Combine(folder,"train"),true);
        var test=RiskNet.ReadSet(Path.Combine(folder,"test"),true);
        using(var log=new StreamWriter(Path.Combine(folder,"metrics.csv"))){
            log.WriteLine("model,train,decisions,positive,brier,log_loss");
            foreach(int width in new[]{0,16,32}){
                string name=width==0?"frozen":width==16?"current":"history";
                var model=new TurnHistory(width);
                if(width>0){
                    model.Fit(net,train);
                    File.WriteAllLines(Path.Combine(folder,name+".txt"),Array.ConvertAll(model.weights,v=>v.ToString("R",CultureInfo.InvariantCulture)));
                }
                log.WriteLine(name+","+train.X.Count+","+model.Evaluate(net,test));
            }
        }
    }
}
