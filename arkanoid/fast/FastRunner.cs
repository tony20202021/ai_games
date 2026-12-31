using System;
using System.IO;
using System.Globalization;
using System.Diagnostics;
public static class FastRunner {
    static void Tick(int frames){for(int i=0;i<frames;i++)Core.Run();}
    static Tracker StartRound(int seed){
        var t=new Tracker();
        Tick(seed%41);
        for(int i=0;i<700;i++){
            if(i%70==0)Core.Press(32,true);
            if(i%70==10)Core.Press(32,false);
            Core.Run();
            if(i%4!=0)continue;
            Core.Copy(t.FramePixels);t.Analyze(0);
            if(t.Active){
                Core.Press(32,false);
                return t;
            }
        }
        throw new Exception("Round not detected");
    }
    public static void Batch(string local,string folder,string weights,string shots,string mode,int episodes,int seconds,int seed,int step){
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Core.Start(local);
        try{
            Tick(310);
            Core.Snapshot();
            Console.WriteLine("Emulator clock: {0:F3} Hz",Core.Fps);
            string csv=Path.Combine(folder,"scores.csv");
            File.WriteAllText(csv,"Episode,Reward,Lost,Removed,Round,Returns,Seconds,WallMs,Updates,AboveMs,Choices,Seed\n");
            for(int e=1;e<=episodes;e++){
                if(e>1) Core.Restore();
                Play(folder,weights,shots,mode,e,seconds,seed+e-1,step,csv);
            }
        }finally{Core.Close();}
    }
    static void Play(string folder,string weights,string shots,string mode,int episode,int seconds,int seed,int step,string csv){
        bool learn=mode=="Learn"||mode=="FineTune", strategy=mode=="Strategy"||mode=="TrainStrategy";
        var policy=new Policy();policy.Load(weights);
        var shot=strategy?new ShotPolicy(shots,mode=="TrainStrategy",seed):null;
        var t=StartRound(seed);
        double fps=Core.Fps;
        int direction=0,removed=0,lives=4,lost=0,reward=0,updates=0;
        bool pressed=false;
        long due=0,ms=0;
        var timer=Stopwatch.StartNew();
        string prefix=Path.Combine(folder,episode+"-");
        using(var log=new StreamWriter(prefix+"tracking.csv")){
            log.WriteLine("ms,x,y,vx,vy,paddle,target,arrow,hits,bricks,reserves,reward,item,itemX,itemY,balls,exit,fire,assist,width,laser,attached,aim,round,removed");
            for(int frame=step;ms<seconds*1000;frame+=step){
                Tick(step);
                ms=(long)Math.Round(frame*1000/fps);
                Core.Copy(t.FramePixels);t.Analyze(ms);updates++;
                int loss=Math.Max(0,lives-t.Reserves);
                int r=t.Removed-removed-loss*5+(t.NextRound?10:0);
                removed=t.Removed;lives=t.Reserves;lost+=loss;reward+=r;
                if(learn)policy.Reward(r);
                int action=learn?policy.Sample(t.X,t.Y,t.VX,t.VY,t.Paddle,ms):policy.Choose(t.X,t.Y,t.VX,t.VY,t.Paddle);
                if(strategy){
                    shot.Observe(ms,t.Round,r,t.Y,t.NextRound);
                    action=shot.Steer(ms,action,t.X,t.Y,t.VX,t.VY,t.Paddle,t.Width,t.Target,t.Layout,
                        t.Balls==1&&!t.ExitOpen&&!t.Attached&&t.Item=="");
                }
                int next=t.Assist(action);
                if(learn && next!=action && t.X>=0 && t.Paddle>=0)policy.Override();
                if(next!=direction){
                    if(direction!=0)Core.Press(direction<0?276:275,false);
                    if(next!=0)Core.Press(next<0?276:275,true);
                    direction=next;
                }
                if(ms>=due && (pressed || t.Fire)){
                    pressed=!pressed;Core.Press(32,pressed);due=ms+(pressed?45:100);
                }
                log.WriteLine(string.Join(",",ms,t.X,t.Y,(int)t.VX,(int)t.VY,t.Paddle,t.Target,next,t.Hits,
                    t.Bricks,lives,r,t.Item,t.ItemX,t.ItemY,t.Balls,t.ExitOpen?1:0,pressed?1:0,action==next?0:1,
                    t.Width,t.Laser?1:0,t.Attached?1:0,t.Aim,t.Round,removed));
                if(lives==0)break;
            }
        }
        timer.Stop();
        if(learn){
            policy.Learn(weights,mode=="FineTune"?0.25:1.0);
            File.Copy(weights,prefix+"rl.bin");
        }
        if(strategy)shot.Finish(shots,prefix+"shots.csv");
        Core.Save(prefix+"frame.png");
        File.AppendAllText(csv,string.Join(",",episode,reward,lost,removed,t.Round,t.Hits,ms/1000.0,timer.ElapsedMilliseconds,updates,
            strategy?shot.AboveMs:0,strategy?shot.Decisions:0,seed)+"\n");
        Console.WriteLine("Game {0}: {1:F2}x, {2} returns, {3} bricks, {4} lost, round {5}, reward {6}",
            episode,ms/timer.Elapsed.TotalMilliseconds,t.Hits,removed,lost,t.Round,reward);
    }
}
