using System;
using System.IO;
using System.Collections.Generic;

public partial class Cat {
    public static string Policies;
    readonly Dictionary<string,int[]> policies=new Dictionary<string,int[]>();
    void LoadPolicy(string name){
        if(string.IsNullOrEmpty(Policies))return;
        string path=Path.Combine(Policies,name+".txt");
        if(!File.Exists(path))return;
        var a=Array.ConvertAll(File.ReadAllText(path).Trim().Split(','),int.Parse);
        if(a.Length!=6 || a[0]<30 || a[0]>180 || a[1]<0 || a[1]>a[0] ||
            a[2]<0 || a[2]>8 || a[3]<0 || a[3]>8 || a[4]<0 || a[4]>1 || a[5]<0 || a[5]>1)
            throw new InvalidDataException("Invalid "+name+" policy");
        policies[name]=a;
    }
    static int[] Command(int[] a,int t){
        int leg=t/a[0];
        bool right=((leg+a[4])%2)!=0;
        int choice=t%a[0]<a[1]?5:a[2+leg%2];
        if(right && choice>=3)choice+=(choice%2==1?1:-1);
        var keys=directions[choice];
        if(a[5]==0)return keys;
        var result=new int[keys.Length+1];
        keys.CopyTo(result,0);result[keys.Length]=Alt;
        return result;
    }
    int[] RoomMove(string scene,int t){
        int[] policy;
        if(t>=36 && policies.TryGetValue(scene,out policy))return Command(policy,t);
        return new[]{(t/110)%2==0?Left:Right,Up,Alt};
    }
    public int Caught(){
        int n=0;
        for(int i=0;i<8;i++){
            int ink=0;
            for(int j=6;j<24;j+=2)for(int k=46;k<66;k+=2)
                if(Color(k+32*i,j)==0)ink++;
            if(ink<14 || ink>60)break;
            n++;
        }
        return n;
    }
    static readonly int[] standard={110,110,5,5,0,1};
    int Attempt(string scene,int[] a,int limit,string caption,StreamWriter log){
        Core.RestoreDecision();
        int catches=0,streak=0,won=0,outside=0,spent=0;
        string goal=scene=="cheese"?"tally":"bonus";
        for(int t=0;t<limit;t+=6){
            Step(6,Command(a,t+36));
            spent=t+6;
            string current=Observe(pixels);
            if(current=="cheese" && scene=="cheese"){
                int count=Caught();
                if(count>catches && count<=5)catches=count;
            }
            streak=current==goal || (scene=="cheese" && current=="hearts")?streak+1:0;
            outside=current=="street" || current=="title"?outside+1:0;
            if(streak>=4){won=1;break;}
            if(outside>=5)break;
        }
        int value=won!=0?20000-spent:500*catches;
        log.WriteLine(string.Join(",",caption,scene,string.Join("/",a),won,catches,spent,value));
        if(won!=0 && !File.Exists(Path.Combine(folder,"success.png")))Save("success");
        return value;
    }
    static int[] Proposal(Random rng,int[] best,int round){
        int[] a=(int[])best.Clone();
        if(round%3==1 || rng.Next(4)==0)a[0]=rng.Next(10,26)*6;
        a[1]=rng.Next(1,a[0]/6)*6;
        a[2]=rng.Next(9);a[3]=rng.Next(9);
        if(round%3==1)a[4]=rng.Next(2);
        a[5]=rng.Next(2);
        return a;
    }
    public static void Learn(string local,string folder,string checkpoint,string scene,int rounds,int seed,bool compare){
        var bot=new Cat{folder=folder};
        Core.Start(local,"CAT.EXE",3000);
        try{
            bot.Step(300);
            Core.LoadPractice(checkpoint);
            bot.Step(18);
            if(bot.Observe(bot.pixels)!=scene)throw new Exception("Practice scene mismatch: "+bot.Observe(bot.pixels));
            bot.Save("start");
            // LoadPractice already captured the checkpoint before the preview ticks.
            var rng=new Random(seed);
            int[] best=standard;
            int limit=scene=="cheese"?4600:2600;
            using(var log=new StreamWriter(Path.Combine(folder,"trials.csv"))){
                log.AutoFlush=true;log.WriteLine("trial,scene,policy,win,mice,frames,score");
                if(compare){
                    bot.LoadPolicy(scene);
                    if(!bot.policies.ContainsKey(scene))throw new FileNotFoundException(scene+".txt");
                    bot.Attempt(scene,standard,limit,"baseline",log);
                    bot.Save("baseline");
                    bot.Attempt(scene,bot.policies[scene],limit,"candidate",log);
                    bot.Save("candidate");
                    return;
                }
                int high=int.MinValue;
                for(int i=0;rounds==0 || i<rounds;i++){
                    if(File.Exists(Path.Combine(folder,"STOP")))break;
                    var a=i==0?standard:Proposal(rng,best,i);
                    int value=bot.Attempt(scene,a,limit,i.ToString(),log);
                    if(value>high){
                        high=value;best=a;
                        File.WriteAllText(Path.Combine(folder,scene+".txt"),string.Join(",",best)+Environment.NewLine);
                        bot.Save("best");
                    }
                }
            }
        }finally{Core.Close();}
    }
}
