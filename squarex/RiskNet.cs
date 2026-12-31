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
    public RiskNet Copy(){
        var net=new RiskNet();
        Array.Copy(w,net.w,w.Length);
        return net;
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
        public readonly HashSet<int> Starts=new HashSet<int>();
        public readonly List<double[]> X=new List<double[]>();
        public readonly List<bool> Y=new List<bool>();
        public void Finish(bool lost){
            if(Y.Count<X.Count)Starts.Add(Y.Count);
            while(Y.Count<X.Count)Y.Add(lost && X.Count-Y.Count<=3);
        }
        public Dataset WithHorizon(int horizon){
            if(horizon<1 || Y.Count!=X.Count || !Starts.Contains(0))throw new InvalidOperationException("Incomplete episodes");
            var result=new Dataset();
            result.X.AddRange(X);
            result.Y.AddRange(Y);
            result.Starts.UnionWith(Starts);
            int end=Y.Count;
            for(int i=Y.Count-1;i>=0;i--)if(Starts.Contains(i)){
                bool lost=Y[end-1];
                for(int j=i;j<end;j++)result.Y[j]=lost && end-j<=horizon;
                end=i;
            }
            return result;
        }
    }
    public void Train(Dataset data,bool adapt=false){
        var rng=new Random(62421);
        if(!adapt)for(int i=0;i<w.Length;i++)w[i]=(rng.NextDouble()-0.5)*0.4;
        int n=data.X.Count;
        int[] order=new int[n];
        for(int i=0;i<n;i++)order[i]=i;
        for(int epoch=0;epoch<(adapt?4:7);epoch++){
            double rate=(adapt?0.0015:0.025)/(1+epoch*0.4);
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
    public static Dataset ReadSet(string root,bool collapse=false,bool single=false){
        var files=single?new[]{root}:Directory.GetFiles(root,"*.csv");
        Array.Sort(files,StringComparer.Ordinal);
        var set=new Dataset();
        foreach(string file in files){
            var rows=File.ReadAllLines(file);
            if(rows.Length<2 || !rows[0].StartsWith("episode,frame,layout,dir,outcome,risk,"))throw new FormatException(file);
            var episodes=new Dictionary<string,List<string>>();
            for(int row=1;row<rows.Length;row++){
                string line=rows[row];
                int split=line.IndexOf(',');
                string key=line.Substring(0,split);
                if(!episodes.ContainsKey(key))episodes[key]=new List<string>();
                episodes[key].Add(line.Substring(split+1));
            }
            // Two policies can make exactly the same decisions from a shared start.
            var seen=new HashSet<string>();
            var keep=new HashSet<string>();
            foreach(var episode in episodes)
                if(!collapse || seen.Add(string.Join("\n",episode.Value)))keep.Add(episode.Key);
            string previous=null;
            for(int i=1;i<rows.Length;i++){
                var a=rows[i].Split(',');
                if(!keep.Contains(a[0]))continue;
                if(a.Length!=6+Width || (a[5]!="0" && a[5]!="1"))throw new FormatException(file);
                var x=new double[Width];
                for(int j=0;j<Width;j++)x[j]=double.Parse(a[6+j],CultureInfo.InvariantCulture);
                if(a[0]!=previous)set.Starts.Add(set.X.Count);
                previous=a[0];
                set.X.Add(x);set.Y.Add(a[5]=="1");
            }
        }
        if(set.X.Count==0 || (!single && (!set.Y.Contains(true) || !set.Y.Contains(false))))throw new Exception("Need both safe and risky decisions in "+root);
        return set;
    }
    // Evaluate each episode with the checkpoint that existed before it was played.
    public static string Forecast(string trace,string original,string adapted,string current){
        var set=ReadSet(trace,true,true);
        var models=new[]{Load(original),Load(adapted),Load(current)};
        var parts=new List<string>{set.X.Count.ToString(),set.Y.FindAll(v=>v).Count.ToString()};
        foreach(var net in models){
            double squared=0,crossEntropy=0,totalRisk=0;
            for(int i=0;i<set.X.Count;i++){
                double p=net.Predict(set.X[i]),target=set.Y[i]?1:0;
                squared+=(target-p)*(target-p);
                crossEntropy-=Math.Log(Math.Max(1e-10,set.Y[i]?p:1-p));
                totalRisk+=p;
            }
            foreach(double value in new[]{squared,crossEntropy,totalRisk})
                parts.Add(value.ToString("R",CultureInfo.InvariantCulture));
        }
        return string.Join(",",parts);
    }
    public string Evaluate(Dataset set){
        double brier=0,entropy=0;
        int n=set.X.Count;
        for(int i=0;i<n;i++){
            double p=Predict(set.X[i]),target=set.Y[i]?1:0;
            brier+=(target-p)*(target-p);
            entropy-=Math.Log(Math.Max(1e-10,set.Y[i]?p:1-p));
        }
        return string.Join(",",n,set.Y.FindAll(x=>x).Count,(brier/n).ToString("F6",CultureInfo.InvariantCulture),(entropy/n).ToString("F6",CultureInfo.InvariantCulture));
    }
    public static void Adapt(string source,string input,string output){
        Adapt(source,input,output,null,true);
    }
    public static void Adapt(string source,string input,string output,Dataset replay,bool collapse){
        var train=ReadSet(Path.Combine(input,"train"),collapse);
        if(replay!=null){
            // Mix one simulated decision per real decision. Keep the four epochs.
            var rng=new Random(7741);
            int real=train.X.Count;
            for(int i=0;i<real;i++){
                int k=rng.Next(replay.X.Count);
                train.X.Add(replay.X[k]);
                train.Y.Add(replay.Y[k]);
            }
        }
        var heldout=ReadSet(Path.Combine(input,"test"));
        var model=Load(Path.Combine(source,"risk.txt"));
        string before=model.Evaluate(heldout);
        model.Train(train,true);
        string path=Path.Combine(output,"risk.txt");
        model.Save(path);
        File.Copy(Path.Combine(source,"strength.txt"),Path.Combine(output,"strength.txt"));
        string calibration=Path.Combine(input,"by-layout.csv");
        if(File.Exists(calibration))File.Copy(calibration,Path.Combine(output,"by-layout.csv"));
        string after=Load(path).Evaluate(heldout);
        File.WriteAllLines(Path.Combine(output,"metrics.csv"),new[]{"policy,decisions,positive,brier,log_loss","simulation,"+before,"adapted,"+after});
        Console.WriteLine(before+" -> "+after);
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

// Buffer a single life. Unfinished runs never become false negative examples.
public sealed class RiskTrace {
    readonly string file;
    readonly List<string> pending=new List<string>();
    int episode;
    public RiskTrace(string folder){
        file=Path.Combine(folder,"risk.csv");
        File.WriteAllText(file,"episode,frame,layout,dir,outcome,risk,x0,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15"+Environment.NewLine);
    }
    public void Record(long frame,Board board,int node,int dir){
        var values=RiskNet.Features(board,node,dir);
        var features=string.Join(",",Array.ConvertAll(values,x=>x.ToString("R",CultureInfo.InvariantCulture)));
        pending.Add(string.Join(",",episode,frame,board.Layout,dir)+",{0},{1},"+features);
    }
    public void Finish(string outcome){
        if(pending.Count==0)return;
        if(outcome=="win" || outcome=="loss"){
            using(var log=new StreamWriter(file,true)){
                for(int i=0;i<pending.Count;i++)
                    log.WriteLine(string.Format(pending[i],outcome,outcome=="loss" && pending.Count-i<=3?1:0));
            }
        }
        pending.Clear();episode++;
    }
}
