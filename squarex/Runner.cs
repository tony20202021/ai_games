using System;
using System.IO;
public static class Runner {
    public static bool Motion,Launch,Fresh,NeuralRetry;
    public static string Correction,Control;
    static int Reserves(int[] p){
        int count=0;
        for(int i=0;i<4;i++)if((p[390*640+10+i*23]&0xffffff)==0xffff55)count++;
        return count;
    }
    public static int Probes,MotionLayout;
    public static int RedSquares(int[] p){
        int count=0;
        for(int i=0;i<25;i++){
            int x=SquareAgent.CX(i%5)+20,y=SquareAgent.CY(i/5)+20;
            if((p[y*640+x]&0xffffff)==0xff5555)count++;
        }
        return count;
    }
    public static bool Unlimited;
    public static string BonusDuel;
    static void CompareBonus(string folder,string model,string original,int[] pixels,bool reverse){
        Core.CaptureDecision();
        Core.Save(Path.Combine(folder,"bonus-start.png"));
        using(var log=new StreamWriter(Path.Combine(folder,"bonus.csv"))){
            log.AutoFlush=true;
            log.WriteLine("policy,pink,green,earned,frames,result");
            foreach(string name in reverse?new[]{"candidate","previous"}:new[]{"previous","candidate"}){
                Core.RestoreDecision();
                var player=new SquareAgent();
                var policy=Planner.Load(model);
                policy.AddBonus(name=="previous"?original:BonusDuel);
                var screen=(int[])pixels.Clone();
                long start=Core.Frames;
                int green=0,ended=0;
                bool earned=false;
                string result="limit";
                ulong pink=0;
                while(Core.Frames-start<10000){
                    int move=player.Next(screen,policy);
                    if(pink==0)pink=player.Map.Pink;
                    if(player.Bonus){
                        ended=0;
                        green=Math.Max(green,player.Green);
                        if(green>=18 && SquareAgent.ExtraEarned(screen)){
                            green=21; earned=true;result="extra";break;
                        }
                        if(RedSquares(screen)>=5){result="tally";break;}
                        if(move>=0)Core.Tap(Board.Keys[move],2);
                    }else if(++ended>=8){result="left";break;}
                    Core.Tick(4);Core.Copy(screen);
                }
                Core.Save(Path.Combine(folder,"bonus-"+name+".png"));
                log.WriteLine(string.Join(",",name,pink,green,earned,Core.Frames-start,result));
            }
        }
    }
    public static void Play(string local,string folder,string model,int frames,bool watch,int level,string compare,bool dodge,string retryModel,bool campaign,string bonus,string openings,string neural,bool reverse,bool compareNeural,string baseNet,bool finish,string prizes){
        var planner=Planner.Load(model);
        var retry=string.IsNullOrEmpty(retryModel)?null:Planner.Load(retryModel);

        if(!string.IsNullOrEmpty(openings))planner.AddOpenings(openings);
        if(NeuralRetry)retry.LoadNetwork(neural);
        if(retry!=null)retry.AddBonus(bonus);
        if(!string.IsNullOrEmpty(neural)){
            planner.LoadNetwork(neural);
        }
        if(finish)planner.FinishAtClear(50);
        if(!string.IsNullOrEmpty(prizes))foreach(var line in File.ReadAllLines(prizes)){
            var fields=line.Split(',');
            var route=planner.ForLayout(int.Parse(fields[0]));
            if(route!=planner)route.ValuePrize(int.Parse(fields[1]));
        }
        planner.AddBonus(bonus);
        int[] p=new int[640*400];
        var trace=new RiskTrace(folder);
        var agent=new SquareAgent{Motion=Motion,Dodge=dodge,Trace=trace};
        agent.Map.History=TurnHistory.Load(Correction);
        Core.Start(local,"SQUAREX.EXE",10000);
        try{
            using(var view=watch?new FrameWindow(Unlimited?"Squarex  |  Unlimited cubes  |  Debug":"Squarex  |  AI Games  |  DOSBox Pure"):null){
                // Skip the publisher logo. Space dismisses the title screen.
                for(int i=0;i<610;i+=10){
                    Core.Tick(10);
                    if(watch){Core.Copy(p);if(!view.Present(p))return;}
                }
                for(int i=0;i<12;i++){
                    Core.Copy(p);
                    if(SquareAgent.Ready(p))break;
                    Core.Tap(32);Core.Tick(65);
                    if(watch){Core.Copy(p);if(!view.Present(p))return;}
                }
                Core.Copy(p);
                if(level>0){
                    Core.Tap(99,4);Core.Tick(50);
                    for(int i=1;i<level;i++){Core.Tap(274,3);Core.Tick(7);}
                    Core.Tap(13,4);Core.Tick(90);Core.Copy(p);
                }
                Core.Save(Path.Combine(folder,"start.png"));
                if(!SquareAgent.Ready(p))throw new Exception("No Squarex board");
                if(Probes>0){BranchStudy.Run(folder,planner,level,frames,Probes);return;}
                if(!string.IsNullOrEmpty(compare)){
                    if(watch || level==0)throw new ArgumentException("Comparison requires a headless practice level");
                    int[] ready=(int[])p.Clone();
                    Core.Snapshot();
                    using(var report=new StreamWriter(Path.Combine(folder,"pair.csv"))){
                        report.AutoFlush=true;
                        report.WriteLine("level,policy,pink,frames,green,result,detours");
                        foreach(string name in reverse?new[]{"candidate","previous"}:new[]{"previous","candidate"}){
                            Core.Restore();
                            var policy=name=="previous"?Planner.Load(compare):planner;
                            if(compareNeural && name=="previous")
                                policy.LoadNetwork(baseNet);
                            var player=new SquareAgent{Trace=trace,Motion=Motion && name=="candidate",Dodge=dodge && name=="candidate"};
                            if(name=="previous" && !string.IsNullOrEmpty(Correction))policy.LoadNetwork(neural);
                            player.Map.History=TurnHistory.Load(name=="previous"?Control:Correction);
                            Core.Tap(Launch && name=="candidate"?player.StartKey(ready):275);
                            long start=Core.Frames;
                            int green=0,marked=0,firstCell=0;
                            string result="limit";
                            ulong spawn=0;
                            while(Core.Frames-start<frames){
                                Core.Tick(4);Core.Copy(p);
                                player.Frame=Core.Frames-start;
                                int action=player.Next(p,policy);
                                if(player.Turns==1 && action>=0){
                                    spawn=player.Map.Pink;
                                    if(Launch)File.AppendAllText(Path.Combine(folder,"launch.csv"),
                                        string.Join(",",name,player.LaunchDirection<0?1:player.LaunchDirection,action,player.X,player.Y)+Environment.NewLine);
                                }
                                if(green==0 && player.Map.Prize!=0)marked=player.Map.Prize;
                                if(green==0 && player.Green>0)firstCell=player.Map.Layout&~player.Map.Open;
                                green=Math.Max(green,player.Green);
                                if((p[390*640+79]&0xffffff)!=0xffff55){result="loss";break;}
                                if(player.Map.Open==0 && RedSquares(p)>=5){result="win";break;}
                                if(action>=0)Core.Tap(Board.Keys[action],2);
                            }
                            if(!string.IsNullOrEmpty(prizes)){
                                string bonusLog=Path.Combine(folder,"first.csv");
                                if(!File.Exists(bonusLog))File.WriteAllText(bonusLog,"level,policy,marked,first,capture"+Environment.NewLine);
                                File.AppendAllText(bonusLog,string.Join(",",level,name,marked,firstCell,(marked&firstCell)!=0)+Environment.NewLine);
                            }
                            if(player.Motion)File.WriteAllText(Path.Combine(folder,"projections.txt"),player.Projections.ToString());
                            trace.Finish(result);
                            Core.Save(Path.Combine(folder,name+".png"));
                            report.WriteLine(string.Join(",",level,name,spawn,Core.Frames-start,green,result,player.Detours));
                        }
                    }
                    return;
                }
                Core.Tap(Launch && level>0?agent.StartKey(p):275);
                long begin=Core.Frames,lastMove=begin;
                using(var log=new StreamWriter(Path.Combine(folder,"route.csv"))){
                    log.WriteLine("frame,x,y,open,trail,enemies,dir,green,pink");
                    int sample=0,layout=0,clears=0;
                    var lives=new LifeCounter();
                    var restarts=new RestartDetector();
                    bool alternate=false,entered=false;
                    var progress=Path.Combine(folder,"progress.csv");
                    File.WriteAllText(progress,"frame,layout,reserves,event"+Environment.NewLine);
                    while(watch || Core.Frames-begin<frames){
                        Core.Tick(4);
                        Core.Copy(p);
                        if(watch && !view.Present(p))break;
                        if(level>0 && SquareAgent.RepeatPractice(p)){
                            trace.Finish("loss");
                            File.AppendAllText(progress,string.Join(",",Core.Frames-begin,layout,lives.Count,"repeat-practice")+Environment.NewLine);
                            layout=0;alternate=false;lives=new LifeCounter();agent.Reset();
                            Core.Tap(115,4);Core.Tick(60);Core.Copy(p);
                            if(SquareAgent.Ready(p))Core.Tap(Launch?agent.StartKey(p):275);
                            lastMove=Core.Frames;
                            continue;
                        }
                        if(SquareAgent.ContinuePrompt(p)){
                            if(Core.Frames-lastMove>120){Core.Tap(99,4);lastMove=Core.Frames;}
                            continue;
                        }
                        if(SquareAgent.ScoreBoard(p)){
                            if(layout!=0)File.AppendAllText(progress,string.Join(",",Core.Frames-begin,layout,lives.Count,"game-over")+Environment.NewLine);
                            if(campaign && layout!=0){
                                trace.Finish("loss");
                                Core.Save(Path.Combine(folder,"scores.png"));
                                break;
                            }
                            trace.Finish("unknown");
                            layout=0;alternate=false;agent.Reset();
                            bool prompt=SquareAgent.Initials(p);
                            if(SquareAgent.NewGamePrompt(p)){
                                if(!watch)Core.Save(Path.Combine(folder,"restart.png"));
                                Core.Tap(121,4);Core.Tick(14);
                                entered=false;lastMove=Core.Frames;lives=new LifeCounter();
                            }else if(prompt && (!entered || Core.Frames-lastMove>600)){
                                foreach(int key in new[]{98,111,116}){Core.Tap(key,3);Core.Tick(5);}
                                entered=true;lastMove=Core.Frames;
                            }else if(!prompt && Core.Frames-lastMove>350){
                                if(!watch)Core.Save(Path.Combine(folder,"scores.png"));
                                Core.Tap(110);Core.Tick(14);
                                lastMove=Core.Frames;
                            }
                            continue;
                        }
                        entered=false;
                        agent.Frame=Core.Frames-begin;
                        if(MotionLayout!=0)agent.Motion=!alternate && layout==MotionLayout;
                        int oldX=agent.X,oldY=agent.Y;
                        agent.Read(p);
                        bool restarted=Unlimited && restarts.Update(agent,layout);
                        if(restarted){
                            trace.Finish("loss");
                            agent.Reset();
                            alternate=retry!=null && !alternate;
                            if(MotionLayout!=0)agent.Motion=!alternate && layout==MotionLayout;
                            if(Fresh)agent.AwaitRestart(layout);
                        }
                        int next=agent.Decide(alternate?retry:planner,oldX,oldY);
                        if(!string.IsNullOrEmpty(BonusDuel) && agent.Bonus && agent.X>=0 && agent.Green==0 && agent.Map.Pink!=0 && agent.Map.Open==agent.Map.Layout){
                            CompareBonus(folder,model,bonus,p,reverse);
                            return;
                        }
                        int left=Reserves(p);
                        string status=restarted?(alternate?"debug-retry-alternate":"debug-retry"):null;
                        // Some level transitions draw the player before all cells have appeared.
                        if(agent.Bonus && agent.X<0 && SquareAgent.Ready(p)){
                            Core.Tap(275);lastMove=Core.Frames;
                            continue;
                        }
                        bool known=planner.ForLayout(agent.Map.Layout)!=planner;
                        if((known || !planner.HasLevelTable) && RedSquares(p)==0 && agent.Map.Open!=0 && agent.X>=0 && agent.Map.Layout!=0 &&
                           (layout==0 || (known && agent.Map.Layout!=layout))){
                            if(known && layout!=0)alternate=false;
                            layout=agent.Map.Layout;
                            status=agent.Bonus?"bonus":"start";
                        }
                        if(lives.Update(left) && layout!=0 && !Unlimited){
                            trace.Finish("loss");agent.ClearHistory();
                            if(Fresh && planner.ForLayout(layout)!=planner && !agent.Bonus){agent.AwaitRestart(layout);next=-1;}
                            alternate=retry!=null && !alternate;
                            status=alternate?"retry-alternate":"retry";
                        }
                        if(layout!=0 && agent.Map.Open==0 && RedSquares(p)>=5){
                            trace.Finish("win");agent.ClearHistory();
                            clears++;
                            status="clear";
                            Core.Save(Path.Combine(folder,"clear-"+clears+".png"));
                        }
                        if(restarted && !watch)Core.Save(Path.Combine(folder,"retry-"+(Core.Frames-begin)+".png"));
                        if(status!=null)File.AppendAllText(progress,string.Join(",",Core.Frames-begin,layout,lives.Count,status)+Environment.NewLine);
                        if(status=="clear"){
                            bool last=layout==18295249;
                            layout=0;alternate=false;
                            if(last && campaign){Core.Tick(180);break;}
                        }
                        log.WriteLine(string.Join(",",Core.Frames-begin,agent.X,agent.Y,Board.Count(agent.Map.Open),
                            agent.Map.Trail,agent.Map.Enemies.Count,next,agent.Green,agent.Map.Pink));
                        if(next>=0){Core.Tap(Board.Keys[next],2);lastMove=Core.Frames;}
                        if(Core.Frames-lastMove>1100){
                            agent.Reset();
                            if(SquareAgent.Ready(p))Core.Tap(275);
                            else if(watch && level>0)Core.Tap(115);
                            else if(watch || campaign){Core.Tap(110);Core.Tick(14);Core.Tap(121);}
                            lastMove=Core.Frames;
                        }
                        if(!watch && Core.Frames-begin>=sample){
                            Core.Save(Path.Combine(folder,sample+".png"));sample+=500;
                        }
                    }
                }
                Core.Save(Path.Combine(folder,"end.png"));
                Console.WriteLine("Turns "+agent.Turns);
            }
        }finally{Core.Close();}
    }
}
