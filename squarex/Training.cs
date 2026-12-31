using System;
using System.Collections.Generic;
using System.IO;
public static class Training {
    struct Score {
        public int Wins,Lost,Cells,Moves;
        public int Points {get{return 100*Wins+10*Cells-40*Lost-Moves/5;}}
        public override string ToString(){return string.Join(",",Wins,Lost,Cells,Moves,Points);}
    }
    // Approximate pursuit on the intersection graph. Each turn means one edge.
    static Score Series(Planner agent,int start,int cases){
        var total=new Score();
        for(int seed=start;seed<start+cases;seed++){
            var rng=new Random(seed);
            var b=new Board();
            for(int i=0;i<25;i++){
                int x=i%5,y=i/5;
                bool goal=seed%2==0?x>=1 && x<=3 && y>=1 && y<=3:rng.Next(100)<55;
                if(goal)b.Open|=1<<i;
            }
            int initial=Board.Count(b.Open);
            int p=0,previous=-1;
            b.Enemies.Add(35);
            for(int step=0;step<110 && b.Open!=0;step++){
                if(step==45)b.Enemies.Add(35);
                int dir=agent.Choose(b,p,previous);
                if(Board.Road[p,dir]==0)throw new Exception("Invalid route");
                b.Visit(p,dir);p+=Board.Step[dir];previous=dir;total.Moves++;
                if(b.Open==0){total.Wins++;break;}
                if(b.Enemies.Contains(p)){total.Lost++;break;}
                if(step%2==1){
                    for(int e=0;e<b.Enemies.Count;e++){
                        int enemy=b.Enemies[e],next=enemy,best=int.MaxValue;
                        for(int d=0;d<4;d++)if(Board.Road[enemy,d]!=0){
                            int q=enemy+Board.Step[d],v=Board.Distance(q,p)*10+rng.Next(25);
                            if(v<best){best=v;next=q;}
                        }
                        b.Enemies[e]=next;
                    }
                    if(b.Enemies.Contains(p)){total.Lost++;break;}
                }
            }
            total.Cells+=initial-Board.Count(b.Open);
        }
        return total;
    }
    public static void Run(string root,string folder){
        var choices=new List<Planner>();
        foreach(int finish in new[]{15,40,75})
        foreach(int risk in new[]{30,65,110})
        foreach(int depth in new[]{3,4,5})choices.Add(new Planner(finish,risk,depth));
        var scores=PolicySearch.Evaluate(choices,p=>Series(p,1000,48));
        int best=PolicySearch.Best(scores,s=>s.Points);
        using(var log=new StreamWriter(Path.Combine(folder,"train.csv"))){
            log.WriteLine("finish,risk,depth,wins,lost,cells,moves,points");
            for(int i=0;i<choices.Count;i++)log.WriteLine(choices[i]+","+scores[i]);
        }
        var winner=choices[best];
        File.WriteAllText(Path.Combine(folder,"candidate.csv"),winner.ToString());
        var baseline=Planner.Load(Path.Combine(root,"baseline.csv"));
        var report=new[]{"policy,finish,risk,depth,wins,lost,cells,moves,points",
            "baseline,"+baseline+","+Series(baseline,5000,96),
            "candidate,"+winner+","+Series(winner,5000,96)};
        File.WriteAllLines(Path.Combine(folder,"test.csv"),report);
        foreach(string row in report)Console.WriteLine(row);
    }
}
