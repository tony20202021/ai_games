using System;
using System.IO;
using System.Globalization;

// The emulator stays on the planner's trajectory. Only the training log sees alternatives.
public static class BranchStudy {
    // The reserve icon disappears roughly 200 frames after the collision.
    const int Horizon=360;
    static bool Lost(int[] p){return (p[390*640+79]&0xffffff)!=0xffff55;}
    static bool Cleared(SquareAgent a,int[] p){return a.Map.Open==0 && Runner.RedSquares(p)>=5;}
    static string Rollout(SquareAgent source,int action,Planner planner,int[] p){
        Core.RestoreDecision();
        var agent=source.AfterAction(action);
        int green=source.Green,first=-1;
        string result="alive";
        long start=Core.Frames;
        Core.Tap(Board.Keys[action],2);
        while(Core.Frames-start<Horizon){
            Core.Tick(4);Core.Copy(p);
            int next=agent.Next(p,planner);
            green=Math.Max(green,agent.Green);
            if(Lost(p)){result="loss";break;}
            if(Cleared(agent,p)){result="win";break;}
            if(next>=0){
                if(first<0)first=agent.DecisionNode;
                Core.Tap(Board.Keys[next],2);
            }
        }
        return string.Join(",",first,green,result,Core.Frames-start);
    }
    public static void Run(string folder,Planner planner,int level,int limit,int samples){
        var agent=new SquareAgent();
        int[] p=new int[640*400];
        int probes=0,previous=-5;
        int[] layouts={0,473536,33343103,33349309,29207007,33080895,4543812,18295249};
        int elapsed=0;
        using(var motion=new StreamWriter(Path.Combine(folder,"motion.csv")))
        using(var log=new StreamWriter(Path.Combine(folder,"probes.csv"))){
            motion.AutoFlush=true;
            motion.WriteLine("level,turn,node,dir,entry,dx,dy,occupied,incoming,outgoing,atTarget");
            var tracker=new SquareAgent{Motion=true};
            log.AutoFlush=true;
            log.WriteLine("level,turn,node,choice,dir,expected,first,green,result,frames,x0,x1,x2,x3,x4,x5,x6,x7,x8,x9,x10,x11,x12,x13,x14,x15");
            Core.Tap(275);
            while(elapsed<limit && probes<samples){
                Core.Tick(4);elapsed+=4;Core.Copy(p);
                int oldX=agent.X,oldY=agent.Y;
                int entry=agent.DecisionNode;
                int action=agent.Next(p,planner);
                tracker.Read(p);
                if(Lost(p) || Cleared(agent,p))break;
                if(action<0)continue;
                int node=agent.DecisionNode;
                var b=agent.Map;
                bool danger=false;
                foreach(int e in b.Enemies)if(Board.Distance(node,e)<=2)danger=true;
                int legal=0;
                for(int d=0;d<4;d++)if((Board.Road[node,d]&b.Allowed)!=0)legal++;
                if(danger && legal>=2 && agent.Turns-previous>=2 && agent.Turns>=3 &&
                   b.Layout==layouts[level] && (agent.X!=oldX || agent.Y!=oldY)){
                    Core.CaptureDecision();
                    string control=Rollout(agent,action,planner,p);
                    if(probes==0 && Rollout(agent,action,planner,p)!=control)
                        throw new Exception("Inconsistent control rollout");
                    for(int d=0;d<4;d++){
                        if((Board.Road[node,d]&b.Allowed)==0)continue;
                        // Capture only information available before any of the simulated actions.
                        int target=node+Board.Step[d];
                        motion.WriteLine(string.Join(",",level,agent.Turns,node,d,entry,
                            agent.X-SquareAgent.CX(node%6),agent.Y-SquareAgent.CY(node/6),
                            agent.Occupied(node,d)?1:0,tracker.Approaching(node,d)?1:0,
                            tracker.Approaching(target,(d+2)%4)?1:0,tracker.Map.Enemies.Contains(target)?1:0));
                        var x=RiskNet.Features(b,node,d);
                        string result=d==action?control:Rollout(agent,d,planner,p);
                        log.WriteLine(string.Join(",",level,agent.Turns,node,action,d,node+Board.Step[d],result,
                            string.Join(",",Array.ConvertAll(x,v=>v.ToString("R",CultureInfo.InvariantCulture)))));
                    }
                    previous=agent.Turns;probes++;
                    Core.RestoreDecision();
                }
                Core.Tap(Board.Keys[action],2);elapsed+=2;
            }
        }
        Console.WriteLine("Evaluated junctions "+probes);
    }
}
