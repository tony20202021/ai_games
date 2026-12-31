using System;
using System.IO;
using System.Threading.Tasks;

// Local encounter model. Does not read the emulator or predict level completion.
public static partial class DodgeTrials {
    struct Result {
        public int hit,miss,safe,changes;
        public int Score {get{return 6*safe-4*hit-9*miss;}}
        public void Add(Result r){hit+=r.hit;miss+=r.miss;safe+=r.safe;changes+=r.changes;}
    }
    static int Fold(double x){
        double u=Math.Abs(x-83)%692;
        return (int)(83+Math.Min(u,692-u));
    }
    static Result Trial(int seed,Policy net,ShotPolicy shot,BossDodge guard,bool noisy=false){
        var rng=new Random(seed);
        double paddle=rng.Next(151,362),vy=rng.Next(285,610);
        double x=rng.Next(190,325),vx=vy*(rng.Next(2)==0?-1:1)*(rng.Next(4)==0?1:0.25);
        double fall=rng.Next(40,460)*0.001;
        double catchTime=fall+115/vy;
        int goal=Fold(x+115*vx/vy);
        int n=rng.Next(1,4),spacing=rng.Next(50,72);
        double slope=(paddle-256+rng.Next(-65,66))/176;
        double speed=rng.Next(230,480),start=rng.Next(191,254),step=rng.Next(26,52)*0.001;
        double movement=rng.Next(430,690);
        var noise=noisy?new Random(seed+800000):null;
        double time=0;
        bool hit=false,miss=false,returned=false;
        int changes=0;
        shot.BeginTrial(-1);
        if(guard!=null)guard.Reset();
        while(time<Math.Max(catchTime,(380-start+spacing*(n-1))/speed)){
            double elapsed=time-fall;
            int y=returned?-1:(int)(232+vy*elapsed);
            int ballX=returned?-1:Fold(x+elapsed*vx);
            double dir=elapsed<0 || returned?-vy:vy;
            int target=elapsed<0?ballX:goal;
            if(noisy){
                step=noise.Next(24,68)*0.001;
                if(elapsed>=0 && !returned){
                    target+=noise.Next(-9,10);
                    dir*=noise.Next(80,121)*0.01;
                }
            }
            int raw=net.Choose(ballX,y,vx,dir,(int)paddle);
            int action=shot.Steer((long)(time*1000),raw,ballX,y,vx,dir,(int)paddle,48,target,empty,!returned);
            if(guard!=null){
                guard.Count=0;
                for(int i=0;i<n;i++){
                    double py=start+speed*time-spacing*i;
                    if(py<200 || py>368)continue;
                    if(noisy && noise.Next(100)<8)continue;
                    guard.X[guard.Count]=(int)Math.Round(256+slope*(py-180))+rng.Next(-2,3);
                    guard.Y[guard.Count++]=(int)Math.Round(py)+(noisy?noise.Next(-3,4):0);
                }
                guard.Observe((long)(time*1000));
                int next=guard.Decide((int)paddle,48,target,y,dir,action);
                if(next!=action)changes++;
                action=next;
            }
            for(int sub=0;sub<8;sub++){
                time+=step/8;
                paddle=Math.Max(104,Math.Min(408,paddle+action*movement*step/8));
                for(int i=0;i<n;i++){
                    double py=start+speed*time-spacing*i;
                    if(py>=345 && py<=374 && Math.Abs(paddle-256-slope*(py-180))<31)hit=true;
                }
                if(!returned && time>=catchTime){
                    miss=Math.Abs(paddle-goal)>28;returned=true;
                }
            }
        }
        // Count both hazards even on a trajectory that would already have cost a life.
        return new Result{hit=hit?1:0,miss=miss?1:0,safe=hit||miss?0:1,changes=changes};
    }
    static readonly string empty=new string('0',165);
    static Result Series(string root,BossDodge guard,int start,int cases){
        var net=new Policy();net.Load(Path.Combine(root,"rl.bin"));
        var shot=new ShotPolicy(Path.Combine(root,"results","curriculum","candidate.bin"),false,1);
        var total=new Result();
        for(int i=0;i<cases;i++)total.Add(Trial(start+i,net,shot,guard));
        return total;
    }
    static void Paired(string root,string folder,string model){
        var net=new Policy();net.Load(Path.Combine(root,"rl.bin"));
        var shot=new ShotPolicy(Path.Combine(root,"results","curriculum","candidate.bin"),false,1);
        var dodge=new BossDodge(model);
        int[] counts=new int[4];
        for(int i=40000;i<45000;i++){
            int old=Trial(i,net,shot,null).safe;
            int current=Trial(i,net,shot,dodge).safe;
            counts[old*2+current]++;
        }
        File.WriteAllLines(Path.Combine(folder,"paired.csv"),new[]{"oldSafe,newSafe,cases",
            "0,0,"+counts[0],"0,1,"+counts[1],"1,0,"+counts[2],"1,1,"+counts[3]});
    }
    public static void Run(string root,string folder){
        var actions=new System.Collections.Generic.List<BossDodge>();
        foreach(int m in new[]{12,18,24})
        foreach(int l in new[]{140,190,260})
        foreach(int b in new[]{12,22,44})
        foreach(int s in new[]{330,410})
        foreach(int d in new[]{4,9})actions.Add(new BossDodge(m,l,b,s,d));
        var scores=new Result[actions.Count];
        Parallel.For(0,actions.Count,new ParallelOptions{MaxDegreeOfParallelism=3},i=>{
            scores[i]=Series(root,actions[i],1000,1200);
        });
        int best=0;
        using(var log=new StreamWriter(Path.Combine(folder,"train.csv"))){
            log.WriteLine("margin,lead,catchWeight,speed,dead,hit,miss,safe,score");
            for(int i=0;i<actions.Count;i++){
                var r=scores[i];
                if(r.Score>scores[best].Score)best=i;
                log.WriteLine(string.Join(",",actions[i].Parameters(),r.hit,r.miss,r.safe,r.Score));
            }
        }
        string model=Path.Combine(folder,"policy.csv");
        File.WriteAllText(model,actions[best].Parameters());
        Console.WriteLine("Selected "+actions[best].Parameters());
        Paired(root,folder,model);
        using(var log=new StreamWriter(Path.Combine(folder,"test.csv"))){
            log.WriteLine("policy,cases,hit,miss,safe,overrides");
            foreach(string name in new[]{"baseline","dodge"}){
                var r=Series(root,name=="baseline"?null:new BossDodge(model),40000,5000);
                string row=string.Join(",",name,5000,r.hit,r.miss,r.safe,r.changes);
                Console.WriteLine(row);log.WriteLine(row);
            }
        }
    }
}
