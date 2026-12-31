using System;
using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;
public static partial class DodgeTrials {
    public static void Timing(string root,string folder){
        string reference=Path.Combine(root,"results","boss","policy.csv");
        var options=new List<BossDodge>();
        foreach(int m in new[]{21,25,29})
        foreach(int l in new[]{110,130,150})
        foreach(int b in new[]{15,20,28,40})
        foreach(int d in new[]{7,10})
        foreach(int r in new[]{20,45})options.Add(new BossDodge(m,l,b,360,d,r));
        var scores=new Result[options.Count];
        Parallel.For(0,options.Count,new ParallelOptions{MaxDegreeOfParallelism=3},i=>{
            scores[i]=Series(root,options[i],90000,4000);
        });
        int best=0;
        using(var log=new StreamWriter(Path.Combine(folder,"train.csv"))){
            log.WriteLine("margin,lead,catchWeight,speed,dead,reaction,hit,miss,safe,score");
            for(int i=0;i<options.Count;i++){
                var r=scores[i];
                if(r.Score>scores[best].Score)best=i;
                log.WriteLine(string.Join(",",options[i].Parameters(),r.hit,r.miss,r.safe,r.Score));
            }
        }
        string model=Path.Combine(folder,"policy.csv");
        File.WriteAllText(model,options[best].Parameters());
        Console.WriteLine("Selected "+options[best].Parameters());
        CompareTiming(root,folder,reference,model,110000,20000,false);
        CompareTiming(root,folder,reference,model,140000,20000,true);
    }
    static void CompareTiming(string root,string folder,string reference,string model,int start,int cases,bool noisy){
        string prefix=noisy?"jitter-":"";
        var net=new Policy();net.Load(Path.Combine(root,"rl.bin"));
        var shot=new ShotPolicy(Path.Combine(root,"results","curriculum","candidate.bin"),false,1);
        var old=new BossDodge(reference);var current=new BossDodge(model);
        int[] counts=new int[4];
        var before=new Result();var after=new Result();
        for(int i=start;i<start+cases;i++){
            var a=Trial(i,net,shot,old,noisy);var b=Trial(i,net,shot,current,noisy);
            counts[a.safe*2+b.safe]++;before.Add(a);after.Add(b);
        }
        File.WriteAllLines(Path.Combine(folder,prefix+"paired.csv"),new[]{"oldSafe,newSafe,cases",
            "0,0,"+counts[0],"0,1,"+counts[1],"1,0,"+counts[2],"1,1,"+counts[3]});
        string[] lines={"policy,cases,hit,miss,safe,overrides",
            string.Join(",","previous",cases,before.hit,before.miss,before.safe,before.changes),
            string.Join(",","timing",cases,after.hit,after.miss,after.safe,after.changes)};
        File.WriteAllLines(Path.Combine(folder,prefix+"test.csv"),lines);
        foreach(string row in lines)Console.WriteLine(row);
    }
}
