using System;
using System.IO;
public static class Runner {
    public static void Play(string local,string folder,string model,int frames,bool watch,int level){
        var planner=Planner.Load(model);
        int[] p=new int[640*400];
        var agent=new SquareAgent();
        Core.Start(local,"SQUAREX.EXE",10000);
        try{
            using(var view=watch?new FrameWindow("Squarex  |  AI Games  |  DOSBox Pure"):null){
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
                Core.Tap(275);
                long begin=Core.Frames,lastMove=begin;
                using(var log=new StreamWriter(Path.Combine(folder,"route.csv"))){
                    log.WriteLine("frame,x,y,open,trail,enemies,dir,green,pink");
                    int sample=0;
                    while(watch || Core.Frames-begin<frames){
                        Core.Tick(4);
                        Core.Copy(p);
                        if(watch && !view.Present(p))break;
                        int next=agent.Next(p,planner);
                        log.WriteLine(string.Join(",",Core.Frames-begin,agent.X,agent.Y,Board.Count(agent.Map.Open),
                            agent.Map.Trail,agent.Map.Enemies.Count,next,agent.Green,agent.Map.Pink));
                        if(next>=0){Core.Tap(Board.Keys[next],2);lastMove=Core.Frames;}
                        if(Core.Frames-lastMove>1100){
                            agent.Reset();
                            if(SquareAgent.Ready(p))Core.Tap(275);
                            else if(watch){Core.Tap(110);Core.Tick(14);Core.Tap(121);}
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
