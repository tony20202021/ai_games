using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;

public static partial class Levels {
    sealed class Dial {
        public int Shield,Spawn,Speed,Noise,Extra;
        public override string ToString(){return string.Join(",",Shield,Spawn,Speed,Noise,Extra);}
    }
    sealed class Windows {
        public readonly List<ulong> Starts=new List<ulong>();
        readonly double[,] sums=new double[6,6];
        public int Episodes;
        public void Add(int turn,double red,double blue,double pink,double left,double near){
            if(turn>=60)return;
            int bin=turn/10;
            sums[bin,0]++;sums[bin,1]+=red/4;sums[bin,2]+=blue;
            sums[bin,3]+=pink;sums[bin,4]+=left/12;sums[bin,5]+=near;
        }
        public double Difference(Windows other){
            double ss=0;
            for(int i=0;i<6;i++)for(int j=0;j<6;j++){
                double delta=(sums[i,j]/Episodes-other.sums[i,j]/other.Episodes)/10;
                ss+=delta*delta;
            }
            return Math.Sqrt(ss/36);
        }
        static string Number(double n){return n.ToString("F6",CultureInfo.InvariantCulture);}
        public void Write(StreamWriter log,int level,string label){
            for(int i=0;i<6;i++){
                double n=Math.Max(1,sums[i,0]);
                log.WriteLine(string.Join(",",level,label,i*10,Number(sums[i,0]/(10*Episodes)),Number(4*sums[i,1]/n),
                    Number(sums[i,2]/n),Number(sums[i,3]/n),Number(12*sums[i,4]/n),Number(sums[i,5]/n)));
            }
        }
    }
    static Windows Simulate(string root,int i,Windows games,Dial dial,int seed,int repeats){
        var policy=Planner.Load(Path.Combine(root,"results","watch.csv"));
        policy.LoadNetwork(Path.Combine(root,"results","network"));
        var result=new Windows();
        result.Starts.AddRange(games.Starts);
        result.Episodes=games.Episodes*repeats;
        Series(policy,seed,result.Episodes,i,true,true,stats:result,knobs:dial);
        return result;
    }
    public static void ValidateDomain(string root,string folder){
        LoadMaps(root);
        string results=Path.Combine(root,"results");
        var dials=File.ReadAllLines(Path.Combine(folder,"fit.csv"));
        using(var log=new StreamWriter(Path.Combine(folder,"comparison.csv"))){
            log.AutoFlush=true;
            log.WriteLine("level,model,policy,cases,wins,losses,cells,steps,pinks,value");
            foreach(int level in new[]{6,7}){
                var a=dials[level-5].Split(',');
                if(int.Parse(a[0])!=level)throw new FormatException("Wrong level");
                var tuned=new Dial{Shield=int.Parse(a[1]),Spawn=int.Parse(a[2]),Speed=int.Parse(a[3]),Noise=int.Parse(a[4]),Extra=int.Parse(a[5])};
                var data=new Windows();
                int actual=0,control=0;
                foreach(string line in File.ReadAllLines(Path.Combine(folder,"starts.csv"))){
                    var row=line.Split(',');
                    if(int.Parse(row[0])!=level)continue;
                    data.Starts.Add(ulong.Parse(row[1]));
                    if(row[2]=="win")control++;
                    if(row[3]=="win")actual++;
                }
                int count=data.Starts.Count;
                if(count==0)throw new InvalidOperationException("No comparable trials");
                log.WriteLine(level+",game,watch,"+count+","+control+","+(count-control)+",,,,");
                log.WriteLine(level+",game,reserveNet,"+count+","+actual+","+(count-actual)+",,,,");
                foreach(var dial in new Dial[]{null,tuned})foreach(bool useNet in new[]{false,true}){
                    var policy=Planner.Load(useNet?Path.Combine(results,"joint16","candidate.csv"):Path.Combine(results,"watch.csv"));
                    if(useNet)policy.LoadNetwork(Path.Combine(results,"cycle16"));
                    int n=count*64;
                    var score=Series(policy,39200000,n,level-1,true,true,stats:data,knobs:dial);
                    log.WriteLine(string.Join(",",level,dial==null?"original":"tuned",useNet?"reserveNet":"watch",n,score));
                }
            }
        }
    }
    public static void Calibrate(string root,string folder,string trials){
        LoadMaps(root);
        using(var log=new StreamWriter(Path.Combine(folder,"windows.csv")))
        using(var report=new StreamWriter(Path.Combine(folder,"fit.csv"))){
            report.AutoFlush=true;
            log.WriteLine("level,model,from_turn,alive,enemies,blue,pink,remaining,near");
            report.WriteLine("level,shield,spawn,speed,noise,extra,fit,original_test,tuned_test");
            foreach(int level in new[]{6,7}){
                var train=new Windows();var test=new Windows();
                foreach(string line in File.ReadAllLines(Path.Combine(folder,"episodes.csv"))){
                    var a=line.Split(',');
                    if(int.Parse(a[1])!=level)continue;
                    int cycle=int.Parse(a[0]),index=int.Parse(a[3]);
                    var obs=cycle<=32?train:test;
                    var set=RiskNet.ReadSet(Path.Combine(trials,"cycle-"+cycle+"-level-"+level,"risk.csv"),false,true);
                    int at=-1,turn=0;
                    for(int j=0;j<set.X.Count;j++){
                        if(set.Starts.Contains(j))at++;
                        if(at!=index)continue;
                        var x=set.X[j];
                        obs.Add(turn++,2*(x[1]+x[2]+x[3]+x[4]+x[5]),x[7],x[8],x[10]*20,2*(x[1]+x[2]));
                    }
                    if(turn==0)throw new FormatException("Missing episode "+line);
                    obs.Episodes++;obs.Starts.Add(ulong.Parse(a[2]));
                }
                if(train.Episodes!=32 || test.Episodes!=18)throw new FormatException("Need 50 complete rounds");
                var rng=new Random(9400+level);
                var pool=new List<Dial>();
                for(int n=0;n<48;n++)pool.Add(new Dial{
                    Shield=rng.Next(12,24),Spawn=rng.Next(10,45),Speed=rng.Next(4,11)*10,
                    Noise=rng.Next(8,44),Extra=rng.Next(1,5)});
                var errors=PolicySearch.Evaluate(pool,d=>Simulate(root,level-1,train,d,37100000,3).Difference(train));
                int best=0;
                for(int n=1;n<errors.Length;n++)if(errors[n]<errors[best])best=n;
                var baseline=Simulate(root,level-1,test,null,38500000,16);
                var tuned=Simulate(root,level-1,test,pool[best],38500000,16);
                test.Write(log,level,"game");baseline.Write(log,level,"original");tuned.Write(log,level,"tuned");
                report.WriteLine(string.Join(",",level,pool[best],errors[best].ToString("F6",CultureInfo.InvariantCulture),
                    baseline.Difference(test).ToString("F6",CultureInfo.InvariantCulture),tuned.Difference(test).ToString("F6",CultureInfo.InvariantCulture)));
            }
        }
    }
}
