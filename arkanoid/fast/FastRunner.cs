using System;
using System.IO;
using System.Globalization;
using System.Diagnostics;
public static partial class FastRunner {
    static BossDodge dodge;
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
    // Capture a genuine round transition, with no keyboard input latched.
    static void ReachRound(string folder,string weights,string opener,int round){
        var policy=new Policy();policy.Load(weights);
        int[] starts=round==3?new[]{36,34,11,38,5,8,2,21}:new[]{34,38,11,8,2,21,5,17};
        foreach(int start in starts){
            Core.Restore();
            var shot=new ShotPolicy(opener,false,1);
            Tracker t=StartRound(start);
            int held=0;bool fire=false;long due=0;
            for(int frame=2;frame<Core.Fps*(round==3?180:60);frame+=2){
                Tick(2);
                long ms=(long)Math.Round(frame*1000/Core.Fps);
                Core.Copy(t.FramePixels);t.Analyze(ms);
                if(t.Reserves<(round==3?1:4)) break;
                if(t.NextRound && t.Round==round && (round==3?t.Bricks==42 && t.Permanent==24:t.Bricks==66)){
                    if(held!=0)Core.Press(held<0?276:275,false);
                    if(fire)Core.Press(32,false);
                    Tick(3);
                    Core.Save(Path.Combine(folder,"round"+round+".png"));
                    Core.Snapshot();
                    Console.WriteLine("Captured round {0} after {1} ms, start {2}",round,ms,start);
                    return;
                }
                int action=policy.Choose(t.X,t.Y,t.VX,t.VY,t.Paddle);
                shot.Observe(ms,t.Round,0,t.Y,t.NextRound);
                action=shot.Steer(ms,action,t.X,t.Y,t.VX,t.VY,t.Paddle,t.Width,t.Target,t.Layout,
                    t.Balls==1&&!t.ExitOpen&&!t.Attached&&t.Item=="");
                int next=t.Assist(action);
                if(t.Boss && dodge!=null)next=dodge.Choose(t,next,ms);
                if(next!=held){
                    if(held!=0)Core.Press(held<0?276:275,false);
                    if(next!=0)Core.Press(next<0?276:275,true);
                    held=next;
                }
                if(ms>=due && (fire||t.Fire)){
                    fire=!fire;Core.Press(32,fire);due=ms+(fire?45:100);
                }
            }
        }
        throw new Exception("Could not reach round "+round);
    }
    static Tracker BoardStart(int seed,int round,int aim){
        Core.Restore();
        Tracker t=null;
        for(int i=0;i<60;i++){
            t=new Tracker{Resume=round==3};
            Core.Copy(t.FramePixels);t.Analyze(0);
            if(t.Active && (round==3?t.Round==3 && t.Permanent==24 && t.Bricks==42:
                t.Bricks==66 && t.Layout[22]=='1' && t.Layout[32]=='0'))break;
            Core.Run();t=null;
        }
        if(t==null)throw new Exception("Invalid snapshot for round "+round);
        t.Round=round;
        for(int i=0;i<120;i++){
            if(t.Y>=339)break;
            Core.Run();Core.Copy(t.FramePixels);t.Analyze(0);
        }
        if(t.Y<339)throw new Exception("Missing ball on serve");
        if(aim!=0){
            Tick(seed%20);
            t.OpeningAim=aim;
            return t;
        }
        int arrow=round==3?276:seed%2==0?275:276;
        Core.Press(arrow,true);Tick(round==3?2+seed%32:2+(seed/2)%10);Core.Press(arrow,false);
        Core.Press(32,true);Tick(2);Core.Press(32,false);
        // Ignore the paddle movement before launch when estimating ball velocity.
        t=new Tracker{Resume=round==3};
        Core.Copy(t.FramePixels);t.Analyze(0);
        if(!t.Active || (round==3 && (t.Round!=3 || t.Bricks!=42)))throw new Exception("Invalid serve");
        t.Round=round;
        return t;
    }
    public static void Batch(string local,string folder,string weights,string shots,string mode,int episodes,int seconds,int seed,int step,string opener=null,string reference=null,int board=2,int train=0,int[] aims=null,int contacts=0,bool finishThird=false,string bossPolicy=null){
        dodge=String.IsNullOrEmpty(bossPolicy)?null:new BossDodge(bossPolicy);
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Core.Start(local);
        try{
            Tick(310);
            Core.Snapshot();
            Console.WriteLine("Emulator clock: {0:F3} Hz",Core.Fps);
            string csv=Path.Combine(folder,"scores.csv");
            File.WriteAllText(csv,"Episode,Reward,Lost,Removed,Round,Returns,Seconds,WallMs,Updates,AboveMs,Choices,Seed\n");
            if(!String.IsNullOrEmpty(opener)){
                ReachRound(folder,weights,opener,board);
                if(contacts!=0){
                    Contacts(folder,weights,reference,Math.Max(0,contacts),episodes,seconds,seed,step,csv,finishThird);
                    return;
                }
                if(aims!=null && aims.Length>0){
                    for(int i=0;i<episodes;i++){
                        for(int j=0;j<aims.Length;j++){
                            int index=(i+j)%aims.Length;
                            Play(folder,weights,reference,"Strategy",i*aims.Length+j+1,seconds,seed+i,step,csv,3,aims[index]);
                        }
                    }
                    return;
                }
                string header=File.ReadAllText(csv);
                for(int e=1;e<=train;e++)
                    Play(folder,weights,shots,"TrainStrategy",e,seconds,seed+episodes+e-1,step,csv,board);
                foreach(string model in new[]{"reference","candidate"}){
                    string output=Path.Combine(folder,model);
                    Directory.CreateDirectory(output);
                    string table=Path.Combine(output,"scores.csv");
                    File.WriteAllText(table,header);
                    Console.WriteLine(model);
                    for(int e=1;e<=episodes;e++)
                        Play(output,weights,model=="reference"?reference:shots,"Strategy",e,seconds,seed+e-1,step,table,board);
                }
                return;
            }
            for(int e=1;e<=episodes;e++){
                if(e>1) Core.Restore();
                Play(folder,weights,shots,mode,e,seconds,seed+e-1,step,csv);
            }
        }finally{Core.Close();}
    }
    static int Play(string folder,string weights,string shots,string mode,int episode,int seconds,int seed,int step,string csv,int board=1,int aim=0,Decision fork=null,int force=-1,bool finishThird=false){
        bool learn=mode=="Learn"||mode=="FineTune", strategy=mode=="Strategy"||mode=="TrainStrategy";
        var policy=new Policy();policy.Load(weights);
        var shot=strategy?new ShotPolicy(shots,mode=="TrainStrategy",seed):null;
        bool capture=fork!=null && force<0, replay=fork!=null && force>=0;
        if(replay){Core.RestoreDecision();shot.BeginTrial(force);}
        var t=replay?fork.View.Fork():board==1?StartRound(seed):BoardStart(seed,board,aim);
        double fps=Core.Fps;
        int direction=0,removed=0,lives=t.Reserves,lost=0,reward=0,updates=0;
        bool pressed=false;
        long due=0,ms=0;
        if(replay){
            direction=fork.Direction;pressed=fork.Fire;due=fork.Due;
            removed=t.Removed;
        }
        var timer=Stopwatch.StartNew();
        string prefix=Path.Combine(folder,episode+"-");
        using(var log=new StreamWriter(prefix+"tracking.csv")){
            log.WriteLine("ms,x,y,vx,vy,paddle,target,arrow,hits,bricks,reserves,reward,item,itemX,itemY,balls,exit,fire,assist,width,laser,attached,aim,round,removed");
            for(int frame=replay?0:step;ms<seconds*1000;frame+=step){
                Tick(step);
                ms=(long)Math.Round(frame*1000/fps);
                if(frame!=0){
                    Core.Copy(t.FramePixels);t.Analyze(ms+(replay?fork.Time:0));
                }
                updates++;
                int loss=Math.Max(0,lives-t.Reserves);
                int r=t.Removed-removed-loss*5+(t.NextRound?10:0);
                // Reward completion through either the gate or clearing all breakable bricks.
                if(finishThird){
                    r=-10*loss;
                    if(t.NextRound)r+=50+(int)Math.Round(20*(1.0-ms/(seconds*1000.0)));
                    else if(t.Reserves==0 || ms>=seconds*1000 || t.Title)
                        r+=Math.Max(0,fork.View.Bricks-t.Bricks)/2;
                }
                removed=t.Removed;lives=t.Reserves;lost+=loss;reward+=r;
                if(learn)policy.Reward(r);
                int action=learn?policy.Sample(t.X,t.Y,t.VX,t.VY,t.Paddle,ms):policy.Choose(t.X,t.Y,t.VX,t.VY,t.Paddle);
                if(strategy){
                    shot.Observe(ms,t.Round,r,t.Y,t.NextRound);
                    action=shot.Steer(ms,action,t.X,t.Y,t.VX,t.VY,t.Paddle,t.Width,t.Target,t.Layout,
                        t.Balls==1&&!t.ExitOpen&&!t.Attached&&t.Item=="");
                }
                if(capture && shot.Decisions==1){
                    Core.CaptureDecision();
                    fork.View=t;fork.Time=ms;fork.Direction=direction;fork.Fire=pressed;
                    fork.Due=due-ms;fork.Baseline=shot.Offset;
                    return 0;
                }
                int next=t.Assist(action);
                if(t.Boss && dodge!=null)next=dodge.Choose(t,next,ms);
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
                if(lives==0 || (finishThird && (t.NextRound || t.Title)))break;
            }
        }
        if(capture)throw new Exception("No shot decision within the opening window");
        if(replay && shot.Decisions==0)throw new Exception("Missing replay decision");
        timer.Stop();
        if(learn){
            policy.Learn(weights,mode=="FineTune"?0.25:1.0);
            File.Copy(weights,prefix+"rl.bin");
        }
        if(strategy)shot.Finish(shots,prefix+"shots.csv");
        if(!replay && aim!=0)File.AppendAllText(Path.Combine(folder,"aims.csv"),episode+","+aim+"\n");
        Core.Save(prefix+"frame.png");
        File.AppendAllText(csv,string.Join(",",episode,reward,lost,removed,t.Round,t.Hits,ms/1000.0,timer.ElapsedMilliseconds,updates,
            strategy?shot.AboveMs:0,strategy?shot.Decisions:0,seed)+"\n");
        Console.WriteLine("Game {0}: {1:F2}x, {2} returns, {3} bricks, {4} lost, round {5}, reward {6}",
            episode,ms/timer.Elapsed.TotalMilliseconds,t.Hits,removed,lost,t.Round,reward);
        return reward;
    }
}
