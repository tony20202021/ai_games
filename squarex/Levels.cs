using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Collections.Generic;

public static partial class Levels {
    static Board[] boards=new Board[8];
    static void LoadMaps(string root){
        int[] counts={9,18,19,18,16,9,12,20};
        for(int i=0;i<counts.Length;i++){
            int[] p=new int[640*400];
            using(var bmp=new Bitmap(Path.Combine(root,"levels",i==7?"bonus.png":"map"+(i+1)+".png"))){
                var data=bmp.LockBits(new Rectangle(0,0,640,400),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                try{Marshal.Copy(data.Scan0,p,0,p.Length);}finally{bmp.UnlockBits(data);}
            }
            var agent=new SquareAgent();agent.Read(p);
            var b=boards[i]=agent.Map;
            if(Board.Count(b.Open)!=counts[i])throw new Exception("Unexpected target count on "+(i+1));
            for(int j=0;j<25;j++)if((b.Open&(1<<j))!=0 && (b.Allowed&Board.Borders[j])!=Board.Borders[j])
                throw new Exception("Missing road beside target "+j+" on "+(i+1));
        }
    }
    sealed class Score{
        public readonly int[] Trials=new int[36],Cleared=new int[36];
        public int Wins,Losses,Cells,Steps,Pinks,Full,Paid,Decisions,Changes,Disagreements;
        public int Value {get{return Wins*150-Losses*60+Cells*8-Steps/6;}}
        public override string ToString(){return string.Join(",",Wins,Losses,Cells,Steps,Pinks,Value);}
    }
    static Score Series(Planner policy,int seed,int cases,int only,bool shieldMode,bool varied=false,RiskNet.Dataset data=null,bool extra=false,Planner compare=null,bool strict=false,bool prizes=false,TurnHistory history=null,Windows stats=null,Dial knobs=null,bool robust=false){
        var total=new Score();
        for(int n=0;n<cases;n++){
            int level=only;
            int losses=total.Losses;
            // Do not share random state with the pursuit logic or with the board generator.
            var dynamics=new Random(seed*17+n+level*10000);
            int protection=varied?dynamics.Next(17,24):20;
            int refresh=varied?dynamics.Next(38,47):42;
            int noise=varied?dynamics.Next(14,39):24;
            int flee=varied?dynamics.Next(-10,6):-6;
            bool fast=varied?dynamics.Next(100)<(level>=4?55:level>=2?15:0):(level>=4 && n%2==0);
            int reinforcements=varied?level/2:0;
            int phase=0;
            if(robust){
                // Mix ordinary dynamics, the calibrated sixth map and changing pursuit speeds.
                knobs=null;
                if(level==5 && n%3==1)knobs=new Dial{Shield=19,Spawn=28,Speed=90,Noise=34,Extra=2};
                else if(n%3!=0)knobs=new Dial{Shield=dynamics.Next(13,24),Spawn=dynamics.Next(14,44),
                    Speed=dynamics.Next(60,101),Noise=dynamics.Next(10,45),Extra=dynamics.Next(1,5)};
            }
            if(knobs!=null){
                protection=knobs.Shield;refresh=knobs.Spawn;noise=knobs.Noise;
                reinforcements=knobs.Extra;phase=dynamics.Next(100);
            }
            var map=boards[level];
            var b=new Board{Layout=map.Open,Open=map.Open,Pink=map.Pink,Allowed=map.Allowed};
            var layout=new Random(seed*31+n+level*10000);
            // Preserve the number of powers, randomize their locations on reachable roads.
            ulong remaining=b.Pink;
            b.Pink=0;
            while(remaining!=0){
                int v=layout.Next(1,35);
                ulong bit=1UL<<v;
                if((b.Pink&bit)!=0 || Board.Distance(0,v)<2)continue;
                int degree=0;
                for(int d=0;d<4;d++)if((Board.Road[v,d]&b.Allowed)!=0)degree++;
                if(degree<2)continue;
                b.Pink|=bit;remaining&=remaining-1;
            }
            if(prizes){
                var draw=new Random(seed*11+n+level*10000);
                do{b.Prize=1<<draw.Next(25);}while((b.Open&b.Prize)==0);
            }
            if(stats!=null)b.Pink=stats.Starts[n%stats.Starts.Count];
            if(history!=null){history.Reset();b.History=history;}
            b.FirstPink=b.NearestPink();
            if(b.FirstPink>=0)total.Trials[b.FirstPink]++;
            bool extraActive=false;
            int player=0,last=-1,shield=0;
            var enemies=shieldMode?new List<int>():b.Enemies;
            enemies.Add(35);
            if(!varied && level>=3)enemies.Add(35);
            var rng=new Random(seed+n+level*10000);
            for(int turn=0;turn<(level==7?(extra?120:63):150);turn++){
                if(turn>0 && (turn%refresh==0 || (turn%2==0 && turn<=reinforcements*2)))enemies.Add(35);
                if(shieldMode){
                    b.Blue=0;b.Enemies.Clear();
                    foreach(int e in enemies){
                        if(shield>0)b.Blue|=1UL<<e;
                        else if(!b.Enemies.Contains(e))b.Enemies.Add(e);
                    }
                }
                int dir=shieldMode && turn==0?1:policy.Choose(b,player,last);
                if(stats!=null){
                    int near=0;
                    foreach(int e in b.Enemies)if(Board.Distance(player+Board.Step[dir],e)<=1)near++;
                    stats.Add(turn,b.Enemies.Count,b.Blue==0?0:1,b.Pink==0?0:1,Board.Count(b.Open),near);
                }
                if(turn!=0){
                    total.Decisions++;
                    if(b.WithoutNet!=dir)total.Changes++;
                    if(compare!=null && dir!=compare.Choose(b,player,last))total.Disagreements++;
                }
                if(data!=null){
                    if(turn>0 && dynamics.Next(12)==0){
                        do{dir=dynamics.Next(4);}while((Board.Road[player,dir]&b.Allowed)==0);
                    }
                    data.X.Add(RiskNet.Features(b,player,dir));
                }
                if((Board.Road[player,dir]&b.Allowed)==0)throw new Exception("Illegal turn");
                if(history!=null)history.Remember(RiskNet.Features(b,player,dir));
                b.Visit(player,dir);player+=Board.Step[dir];last=dir;total.Steps++;
                if((b.Pink&(1UL<<player))!=0){
                    b.Pink&=~(1UL<<player);shield=protection;total.Pinks++;
                }
                if(b.Prize!=0 && b.Open!=map.Open){
                    if((b.Open&b.Prize)==0)total.Paid++;
                    b.Prize=0;
                }
                if(strict && shield==0 && enemies.Contains(player)){total.Losses++;break;}
                if(b.Open==0){
                    if(extra && !extraActive){
                        // Once all 20 cells are closed, one becomes a new four-edge target.
                        int cell=layout.Next(25);
                        b.Open=1<<cell;
                        b.Trail&=~Board.Borders[cell];
                        extraActive=true;total.Full++;
                    }else{
                        total.Wins++;
                        if(b.FirstPink>=0)total.Cleared[b.FirstPink]++;
                        break;
                    }
                }
                if(shield>0)enemies.RemoveAll(e=>e==player);
                if(enemies.Contains(player)){total.Losses++;break;}
                bool advance=turn%2==1 || fast;
                if(knobs!=null){
                    phase+=knobs.Speed;advance=phase>=100;
                    if(advance)phase-=100;
                }
                if(advance){
                    for(int i=0;i<enemies.Count;i++){
                        int e=enemies[i],next=e,best=int.MaxValue;
                        for(int d=0;d<4;d++)if((Board.Road[e,d]&b.Allowed)!=0){
                            int q=e+Board.Step[d];
                            if((b.Pink&(1UL<<q))!=0)continue;
                            int cost=Board.Distance(q,player)*(shieldMode && shield>0?flee:10)+rng.Next(noise);
                            if(cost<best){best=cost;next=q;}
                        }
                        enemies[i]=next;
                    }
                    if(shield>0)enemies.RemoveAll(e=>e==player);
                    if(enemies.Contains(player)){total.Losses++;break;}
                }
                if(shield>0)shield--;
            }
            if(data!=null)data.Finish(total.Losses>losses);
            total.Cells+=Board.Count(map.Open)-Board.Count(b.Open);
        }
        return total;
    }
    // Each promotion must survive a second batch, independent of the search batch.
    public static void Evolve(string root,string folder,int generations,bool varied,bool perimeter,string checkpoint,bool robust){
        LoadMaps(root);
        bool joint=!string.IsNullOrEmpty(checkpoint);
        var original=robust?Planner.Load(Path.Combine(root,"results","joint16","candidate.csv")):joint?Planner.Load(Path.Combine(root,"results","watch.csv")):Planner.Load(Path.Combine(root,"results",perimeter?"varied":varied?"evolution":"hunt","candidate.csv"));
        var active=new Planner[7];
        for(int i=0;i<7;i++)active[i]=original.ForLayout(boards[i].Open);
        if(joint)original.LoadNetwork(checkpoint);
        var rng=new Random(robust?46719:joint?20261:perimeter?8863:varied?6557:2157);
        using(var log=new StreamWriter(Path.Combine(folder,"evolution.csv"))){
            log.AutoFlush=true;
            log.WriteLine("generation,level,trial,oldWins,newWins,accepted");
            for(int g=1;g<=generations;g++){
                var rows=new List<string>{original.ToString()};
                for(int i=0;i<7;i++){
                    if(joint && i<5){rows.Add(boards[i].Open+","+active[i]);continue;}
                    var pool=new List<Planner>{active[i]};
                    if(joint && !robust && g==1)pool.Add(Planner.Load(Path.Combine(root,"results","reserve","candidate.csv")).ForLayout(boards[i].Open));
                    var seen=new HashSet<string>{active[i].ToString()};
                    while(pool.Count<13){
                        var proposal=active[i].Mutate(rng,perimeter,robust);
                        if(seen.Add(proposal.ToString()))pool.Add(proposal);
                    }
                    if(joint)foreach(var entry in pool)entry.UseNetworkOf(original.ForLayout(boards[i].Open));
                    int seed=(robust?41100000:joint?28100000:perimeter?4100000:varied?2400000:900000)+g*1000;
                    var scores=PolicySearch.Evaluate(pool,p=>Series(p,seed,48,i,true,varied,strict:robust,robust:robust));
                    int best=PolicySearch.Best(scores,s=>s.Wins*400+s.Value);
                    if(best>0){
                        var pair=new[]{active[i],pool[best]};
                        var val=PolicySearch.Evaluate(pair,p=>Series(p,seed+200,128,i,true,varied,strict:robust,robust:robust));
                        bool promote=val[1].Wins>=val[0].Wins+3 && val[1].Value>val[0].Value;
                        log.WriteLine(string.Join(",",g,i+1,pair[1].ToString().Replace(',','/'),val[0].Wins,val[1].Wins,promote));
                        if(promote)active[i]=pair[1];
                    }
                    rows.Add(boards[i].Open+","+active[i]);
                }
                File.WriteAllLines(Path.Combine(folder,"generation-"+g+".csv"),rows);
                Console.WriteLine("Completed generation "+g);
                if(File.Exists(Path.Combine(folder,"STOP")))break;
            }
        }
        var finalRows=new List<string>{original.ToString()};
        using(var output=new StreamWriter(Path.Combine(folder,"test.csv"))){
            output.WriteLine("level,policy,wins,losses,cells,steps,pinks,value");
            for(int i=0;i<7;i++){
                finalRows.Add(boards[i].Open+","+active[i]);
                if(joint && i<5)continue;
                var policies=new[]{original.ForLayout(boards[i].Open),active[i]};
                for(int k=0;k<2;k++)output.WriteLine((i+1)+","+(k==0?"previous":"candidate")+","+Series(policies[k],robust?43200000:joint?30700000:perimeter?3900000:varied?1700000:780000,joint?1024:512,i,true,varied,strict:robust,robust:robust));
            }
        }
        File.WriteAllLines(Path.Combine(folder,"candidate.csv"),finalRows);
    }
    public static void Prize(string root,string folder){
        LoadMaps(root);
        string source=Path.Combine(root,"results","watch.csv");
        int[] weights={0,10,25,50,100};
        using(var selected=new StreamWriter(Path.Combine(folder,"prize.csv")))
        using(var verify=new StreamWriter(Path.Combine(folder,"test.csv")))
        using(var report=new StreamWriter(Path.Combine(folder,"validation.csv"))){
            verify.WriteLine("level,weight,prizes,wins,losses,cells,steps,pinks,value");
            report.AutoFlush=true;
            report.WriteLine("level,weight,prizes,wins,losses,cells,steps,pinks,value");
            for(int i=0;i<7;i++){
                var scores=PolicySearch.Evaluate(weights,w=>{
                    var policy=Planner.Load(source);
                    policy.ValuePrize(w);
                    return Series(policy,19200000,256,i,true,true,null,false,null,true,true);
                });
                int best=PolicySearch.Best(scores,s=>s.Wins);
                selected.WriteLine(boards[i].Open+","+weights[best]);
                var chosen=new[]{0,weights[best]};
                var results=PolicySearch.Evaluate(chosen,w=>{
                    var policy=Planner.Load(source);
                    policy.ValuePrize(w);
                    return Series(policy,19800000,512,i,true,true,null,false,null,true,true);
                });
                for(int k=0;k<2;k++)verify.WriteLine((i+1)+","+chosen[k]+","+results[k].Paid+","+results[k]);
                for(int j=0;j<weights.Length;j++)report.WriteLine((i+1)+","+weights[j]+","+scores[j].Paid+","+scores[j]);
            }
        }
    }
    public static void Finish(string root,string folder){
        LoadMaps(root);
        string source=Path.Combine(root,"results","watch.csv");
        int[] rewards={-1,0,50,100,200,400};
        int[] totals=new int[rewards.Length];
        using(var log=new StreamWriter(Path.Combine(folder,"validation.csv"))){
            log.WriteLine("level,reward,wins,losses,cells,steps,pinks,value");
            for(int i=0;i<7;i++){
                var scores=PolicySearch.Evaluate(rewards,r=>{
                    var policy=Planner.Load(source);
                    policy.FinishAtClear(r);
                    return Series(policy,17200000,160,i,true,true,null,false,null,true);
                });
                for(int j=0;j<rewards.Length;j++){
                    log.WriteLine((i+1)+","+rewards[j]+","+scores[j]);
                    totals[j]+=scores[j].Wins;
                }
            }
        }
        int best=1;
        for(int j=2;j<totals.Length;j++)if(totals[j]>totals[best])best=j;
        Console.WriteLine("Wins "+string.Join(",",totals)+" selected "+rewards[best]);
        using(var report=new StreamWriter(Path.Combine(folder,"test.csv"))){
            report.WriteLine("level,reward,wins,losses,cells,steps,pinks,value");
            for(int i=0;i<7;i++){
                int[] pair={-1,rewards[best]};
                var scores=PolicySearch.Evaluate(pair,r=>{
                    var policy=Planner.Load(source);
                    policy.FinishAtClear(r);
                    return Series(policy,18100000,512,i,true,true,null,false,null,true);
                });
                for(int j=0;j<2;j++)report.WriteLine((i+1)+","+pair[j]+","+scores[j]);
            }
        }
    }
    // Keep the search policy and multiplier fixed to isolate the effect of real experience.
    public static void SwitchRoutes(string root,string folder){
        LoadMaps(root);
        var results=Path.Combine(root,"results");
        var original=Planner.Load(Path.Combine(results,"watch.csv"));
        var reserve=Planner.Load(Path.Combine(results,"joint16","candidate.csv"));
        var rows=new List<string>{original.ToString()};
        using(var selection=new StreamWriter(Path.Combine(folder,"validation.csv")))
        using(var report=new StreamWriter(Path.Combine(folder,"test.csv"))){
            selection.AutoFlush=report.AutoFlush=true;
            selection.WriteLine("level,remaining,wins,losses,cells,steps,pinks,value");
            report.WriteLine("level,policy,remaining,wins,losses,cells,steps,pinks,value");
            for(int i=0;i<7;i++){
                int layout=boards[i].Open;
                var start=original.ForLayout(layout);
                if(i<5){rows.Add(layout+","+start);continue;}
                var backup=reserve.ForLayout(layout);
                int[] thresholds={0,1,2,3,4};
                var scores=PolicySearch.Evaluate(thresholds,k=>Series(start.SwitchAt(k,backup),35100000,384,i,true,true));
                int best=PolicySearch.Best(scores,s=>s.Wins);
                for(int j=0;j<thresholds.Length;j++)
                    selection.WriteLine(string.Join(",",i+1,thresholds[j],scores[j]));
                var chosen=start.SwitchAt(thresholds[best],backup);
                rows.Add(layout+","+chosen);
                var routes=new[]{start,chosen,backup};
                var labels=new[]{"original","switch","reserve"};
                int[] cuts={0,thresholds[best],Board.Count(layout)};
                for(int j=0;j<routes.Length;j++){
                    var score=Series(routes[j],36600000,1024,i,true,true);
                    report.WriteLine(string.Join(",",i+1,labels[j],cuts[j],score));
                }
            }
        }
        File.WriteAllLines(Path.Combine(folder,"candidate.csv"),rows);
    }
    public static void CompareHistory(string root,string folder){
        LoadMaps(root);
        var results=Path.Combine(root,"results");
        using(var log=new StreamWriter(Path.Combine(folder,"test.csv"))){
            log.AutoFlush=true;
            log.WriteLine("level,correction,cases,wins,losses,cells,steps,pinks,value");
            foreach(int i in new[]{5,6})foreach(string label in new[]{"none","current","history"}){
                var policy=Planner.Load(Path.Combine(results,"watch.csv"));
                policy.LoadNetwork(Path.Combine(results,"cycle16"));
                var memory=label=="none"?null:TurnHistory.Load(Path.Combine(results,"history",label+".txt"));
                var score=Series(policy,32600000,1024,i,true,true,history:memory);
                log.WriteLine(string.Join(",",i+1,label,1024,score));
            }
        }
    }
    public static void Benchmark(string root,string folder,string checkpoint){
        LoadMaps(root);
        var labels=new[]{"planner","original40","original80","adapted80","checkpoint80"};
        var results=Path.Combine(root,"results");
        using(var log=new StreamWriter(Path.Combine(folder,"test.csv"))){
            log.AutoFlush=true;
            log.WriteLine("level,policy,cases,wins,losses,cells,steps,pinks,value");
            foreach(int i in new[]{6,5}){
                foreach(string label in labels){
                    var policy=Planner.Load(Path.Combine(results,"watch.csv"));
                    if(label!="planner"){
                        string source=label=="checkpoint80"?checkpoint:
                            label=="adapted80"?Path.Combine(results,"adaptation","weights"):Path.Combine(results,"network");
                        policy.Attach(RiskNet.Load(Path.Combine(source,"risk.txt")),label=="original40"?40:80);
                    }
                    var score=Series(policy,26400000,1024,i,true,true);
                    log.WriteLine(string.Join(",",i+1,label,1024,score));
                }
            }
        }
    }
    public static void Audit(string root,string folder){
        LoadMaps(root);
        var source=Path.Combine(root,"results","watch.csv");
        foreach(string file in new[]{"risk.txt","strength.txt"})
            File.Copy(Path.Combine(root,"results","adaptation","weights",file),Path.Combine(folder,file));
        using(var byLayout=new StreamWriter(Path.Combine(folder,"by-layout.csv")))
        using(var log=new StreamWriter(Path.Combine(folder,"audit.csv"))){
            log.AutoFlush=true;
            log.WriteLine("level,strength,decisions,changes_vs_planner,changes_vs_original_net,wins,losses,cells,steps,pinks,value");
            foreach(int i in new[]{6,5,2,3,4,0,1}){
                int[] weights={0,20,40,80,160};
                var scores=PolicySearch.Evaluate(weights,k=>{
                    var policy=Planner.Load(source);
                    if(k>0)policy.Attach(RiskNet.Load(Path.Combine(root,"results","adaptation","weights","risk.txt")),k);
                    var other=Planner.Load(source);
                    other.Attach(RiskNet.Load(Path.Combine(root,"results","network","risk.txt")),40);
                    return Series(policy,14600000,192,i,true,true,null,false,other);
                });
                int selected=PolicySearch.Best(scores,s=>s.Wins);
                byLayout.WriteLine(boards[i].Open+","+weights[selected]);
                for(int j=0;j<scores.Length;j++){
                    var t=scores[j];
                    string line=string.Join(",",i+1,weights[j],t.Decisions,t.Changes,t.Disagreements,t);
                    log.WriteLine(line);Console.WriteLine(line);
                }
            }
        }
        using(var test=new StreamWriter(Path.Combine(folder,"test.csv"))){
            test.WriteLine("level,policy,wins,losses,cells,steps,pinks,value");
            for(int i=0;i<7;i++){
                var labels=new[]{"planner","fixed","per_level"};
                var results=PolicySearch.Evaluate(labels,label=>{
                    var policy=Planner.Load(source);
                    if(label=="fixed")policy.LoadNetwork(Path.Combine(root,"results","adaptation","weights"));
                    if(label=="per_level")policy.LoadNetwork(folder);
                    return Series(policy,15800000,512,i,true,true);
                });
                for(int j=0;j<labels.Length;j++)test.WriteLine((i+1)+","+labels[j]+","+results[j]);
            }
        }
    }
    public static RiskNet.Dataset SimulationData(string root){
        LoadMaps(root);
        var data=new RiskNet.Dataset();
        string source=Path.Combine(root,"results","live.csv");
        var baseline=Planner.Load(source);
        for(int i=0;i<7;i++)Series(baseline,10400000,224,i,true,true,data);
        return data;
    }
    public static void Horizons(string root,string folder){
        var data=SimulationData(root);
        var source=Path.Combine(root,"results","watch.csv");
        int[] lengths={0,3,12,24};
        foreach(int horizon in lengths){
            if(horizon==0)continue;
            var target=data.WithHorizon(horizon);
            var net=new RiskNet();
            net.Train(target);
            string dest=Directory.CreateDirectory(Path.Combine(folder,"h"+horizon)).FullName;
            string file=Path.Combine(dest,"risk.txt");
            net.Save(file);
            File.WriteAllText(Path.Combine(dest,"strength.txt"),"40"+Environment.NewLine);
            if(horizon==3 && File.ReadAllText(file)!=File.ReadAllText(Path.Combine(root,"results","network","risk.txt")))
                throw new InvalidOperationException("Original model did not reproduce");
            Console.WriteLine("Horizon "+horizon+" positives "+target.Y.FindAll(v=>v).Count);
        }
        using(var log=new StreamWriter(Path.Combine(folder,"test.csv"))){
            log.AutoFlush=true;
            log.WriteLine("level,horizon,cases,wins,losses,cells,steps,pinks,value");
            foreach(int i in new[]{5,6,4,3,2,1,0}){
                var result=PolicySearch.Evaluate(lengths,horizon=>{
                    var policy=Planner.Load(source);
                    if(horizon>0)policy.LoadNetwork(Path.Combine(folder,"h"+horizon));
                    return Series(policy,44500000,512,i,true,true,strict:true);
                });
                for(int j=0;j<lengths.Length;j++)log.WriteLine(string.Join(",",i+1,lengths[j],512,result[j]));
            }
        }
    }
    public static void Neural(string root,string folder){
        var data=SimulationData(root);
        string source=Path.Combine(root,"results","live.csv");
        var baseline=Planner.Load(source);
        var net=new RiskNet();
        net.Train(data);
        string path=Path.Combine(folder,"risk.txt");
        net.Save(path);
        int[] scales={0,40,100,200,400};
        using(var train=new StreamWriter(Path.Combine(folder,"validation.csv")))
        using(var test=new StreamWriter(Path.Combine(folder,"test.csv"))){
            train.WriteLine("level,strength,wins,losses,cells,steps,pinks,value");
            test.WriteLine("level,policy,wins,losses,cells,steps,pinks,value");
            var totals=new int[scales.Length];
            for(int i=0;i<7;i++){
                var scores=PolicySearch.Evaluate(scales,k=>{
                    var policy=Planner.Load(source);
                    if(k>0)policy.Attach(RiskNet.Load(path),k);
                    return Series(policy,10500000,96,i,true,true);
                });
                for(int j=0;j<scales.Length;j++){
                    train.WriteLine((i+1)+","+scales[j]+","+scores[j]);
                    totals[j]+=scores[j].Wins;
                }
            }
            int best=1;
            for(int j=2;j<scales.Length;j++)if(totals[j]>totals[best])best=j;
            Console.WriteLine("Validation wins "+string.Join(",",totals));
            File.WriteAllText(Path.Combine(folder,"strength.txt"),scales[best]+Environment.NewLine);
            var candidate=Planner.Load(source);
            candidate.Attach(RiskNet.Load(path),scales[best]);
            for(int i=0;i<7;i++)foreach(var agent in new[]{baseline,candidate}){
                string line=(i+1)+","+(agent==baseline?"previous":"network")+","+Series(agent,10600000,256,i,true,true);
                test.WriteLine(line);Console.WriteLine(line);
            }
        }
    }
    public static void Openings(string root,string folder){
        LoadMaps(root);
        string[] sources={"predict","hunt","evolution","varied","perimeter","reserve","endgame"};
        var path=Path.Combine(folder,"openings.csv");
        var openings=new List<string>();
        using(var log=new StreamWriter(Path.Combine(folder,"train.csv")))
        using(var test=new StreamWriter(Path.Combine(folder,"test.csv"))){
            test.AutoFlush=true;
            log.WriteLine("level,node,policy,wins,trials");
            test.WriteLine("level,policy,wins,losses,cells,steps,pinks,value");
            foreach(int i in new[]{6,5,2,3,4,1}){
                var pool=new List<Planner>();
                var seen=new HashSet<string>();
                foreach(string source in sources){
                    var p=Planner.Load(Path.Combine(root,"results",source,"candidate.csv")).ForLayout(boards[i].Open);
                    if(seen.Add(p.ToString()))pool.Add(p);
                }
                var scores=PolicySearch.Evaluate(pool,p=>Series(p,9300000,1536,i,true,true));
                int all=PolicySearch.Best(scores,s=>s.Wins);
                for(int v=0;v<36;v++){
                    if(scores[0].Trials[v]==0)continue;
                    // Shrink the estimate for rare starts toward the average of this policy.
                    int best=PolicySearch.Best(scores,s=>s.Cleared[v]*1536+s.Wins*24);
                    for(int j=0;j<pool.Count;j++)log.WriteLine(string.Join(",",i+1,v,pool[j].ToString().Replace(',','/'),scores[j].Cleared[v],scores[j].Trials[v]));
                    openings.Add(boards[i].Open+","+v+","+pool[best]);
                }
                File.WriteAllLines(path,openings);
                var split=Planner.Load(Path.Combine(root,"results","reserve","candidate.csv"));
                split.AddOpenings(path);
                for(int k=0;k<2;k++){
                    string line=(i+1)+","+(k==0?"single":"openings")+","+Series(k==0?pool[all]:split,9400000,768,i,true,true);
                    test.WriteLine(line);Console.WriteLine(line);
                }
            }
        }
    }
    public static void AfterPower(string root,string folder,int generations){
        LoadMaps(root);
        var results=Path.Combine(root,"results");
        var baseline=Planner.Load(Path.Combine(results,"watch.csv"));
        var prior=Planner.Load(Path.Combine(results,"robust16","candidate.csv"));
        var reserve=Planner.Load(Path.Combine(results,"reserve","candidate.csv"));
        var rows=new List<string>{baseline.ToString()};
        var rng=new Random(771136);
        using(var log=new StreamWriter(Path.Combine(folder,"search.csv")))
        using(var test=new StreamWriter(Path.Combine(folder,"test.csv"))){
            log.AutoFlush=test.AutoFlush=true;
            log.WriteLine("level,generation,previous,candidate,accepted,late");
            test.WriteLine("level,dynamics,policy,cases,wins,losses,cells,steps,pinks,value");
            for(int i=0;i<7;i++){
                int layout=boards[i].Open;
                var opening=baseline.ForLayout(layout);
                if(i<5){rows.Add(layout+","+opening);continue;}
                var current=opening;
                for(int g=1;g<=generations;g++){
                    var pool=new List<Planner>{current,prior.ForLayout(layout),reserve.ForLayout(layout)};
                    while(pool.Count<10)pool.Add(current.Mutate(rng,true,true));
                    int seed=53100000+g*1000;
                    var fit=PolicySearch.Evaluate(pool,end=>Series(opening.AfterPower(end),seed,72,i,true,true,strict:true,robust:true));
                    int best=PolicySearch.Best(fit,s=>s.Wins*500+s.Cells);
                    if(best==0)continue;
                    var pair=new[]{current,pool[best]};
                    var check=PolicySearch.Evaluate(pair,end=>Series(opening.AfterPower(end),seed+200,192,i,true,true,strict:true,robust:true));
                    bool accept=check[1].Wins>=check[0].Wins+3;
                    log.WriteLine(string.Join(",",i+1,g,check[0].Wins,check[1].Wins,accept,pair[1].ToString().Replace(',','/')));
                    if(accept)current=pair[1];
                }
                var chosen=opening.AfterPower(current);
                rows.Add(layout+","+chosen);
                foreach(bool robust in new[]{false,true}){
                    var scores=PolicySearch.Evaluate(new[]{opening,chosen},route=>Series(route,robust?57100000:56100000,1024,i,true,true,strict:true,robust:robust));
                    for(int j=0;j<2;j++)test.WriteLine(string.Join(",",i+1,robust?"varied":"standard",j==0?"previous":"candidate",1024,scores[j]));
                }
            }
        }
        File.WriteAllLines(Path.Combine(folder,"candidate.csv"),rows.ToArray());
    }
    public static void BonusSearch(string root,string folder,int generations){
        LoadMaps(root);
        var routes=Planner.Load(Path.Combine(root,"results","watch.csv"));
        routes.AddBonus(Path.Combine(root,"results","extra","bonus.csv"));
        var original=routes.ForLayout(boards[7].Open);
        var current=original;
        var rng=new Random(46235);
        using(var log=new StreamWriter(Path.Combine(folder,"search.csv"))){
            log.AutoFlush=true;
            log.WriteLine("generation,old_full,new_full,old_extra,new_extra,accepted,proposal");
            for(int g=1;g<=generations;g++){
                var pool=new List<Planner>{current};
                var seen=new HashSet<string>{current.ToString()};
                while(pool.Count<12){
                    var next=current.MutateBonus(rng);
                    if(seen.Add(next.ToString()))pool.Add(next);
                }
                int seed=46800000+g*1000;
                var scores=PolicySearch.Evaluate(pool,p=>Series(p,seed,64,7,true,true,extra:true,strict:true,robust:true));
                int best=PolicySearch.Best(scores,s=>s.Wins*500+s.Full*80+s.Cells-s.Steps/50);
                if(best==0)continue;
                var pair=new[]{current,pool[best]};
                var check=PolicySearch.Evaluate(pair,p=>Series(p,seed+200,192,7,true,true,extra:true,strict:true,robust:true));
                bool accept=check[1].Wins>=check[0].Wins+4 && check[1].Full>=check[0].Full-2;
                log.WriteLine(string.Join(",",g,check[0].Full,check[1].Full,check[0].Wins,check[1].Wins,accept,pair[1].ToString().Replace(',','/')));
                if(accept)current=pair[1];
                if(File.Exists(Path.Combine(folder,"STOP")))break;
            }
        }
        File.WriteAllText(Path.Combine(folder,"bonus.csv"),boards[7].Open+","+current+Environment.NewLine);
        using(var log=new StreamWriter(Path.Combine(folder,"test.csv"))){
            log.WriteLine("dynamics,policy,cases,full,wins,losses,cells,steps,pinks,value");
            foreach(bool robust in new[]{false,true}){
                var results=PolicySearch.Evaluate(new[]{original,current},p=>Series(p,robust?49100000:48200000,1024,7,true,true,extra:true,strict:true,robust:robust));
                for(int i=0;i<2;i++)log.WriteLine(string.Join(",",robust?"varied_speed":"original",i==0?"previous":"candidate",1024,results[i].Full,results[i]));
            }
        }
    }
    public static void Extra(string root,string folder){
        LoadMaps(root);
        var original=Planner.Load(Path.Combine(root,"results","live.csv"));
        original.AddBonus(Path.Combine(root,"results","bonus","bonus.csv"));
        var policy=original.ForLayout(boards[7].Open);
        var pool=new List<Planner>{policy};
        foreach(int safety in new[]{10,35,75,150,240})
        foreach(int horizon in new[]{3,4,5,6})pool.Add(policy.Endgame(1,safety,horizon));
        using(var log=new StreamWriter(Path.Combine(folder,"train.csv")))
        using(var test=new StreamWriter(Path.Combine(folder,"test.csv"))){
            var scores=PolicySearch.Evaluate(pool,p=>Series(p,12100000,224,7,true,true,null,true));
            int best=PolicySearch.Best(scores,s=>s.Wins*1000+s.Full*10-s.Losses);
            log.WriteLine("policy,full,wins,losses,cells,steps,pinks,value");
            for(int i=0;i<pool.Count;i++)log.WriteLine(pool[i].ToString().Replace(',','/')+","+scores[i].Full+","+scores[i]);
            File.WriteAllText(Path.Combine(folder,"bonus.csv"),boards[7].Open+","+pool[best]+Environment.NewLine);
            test.WriteLine("policy,full,wins,losses,cells,steps,pinks,value");
            var pair=new[]{policy,pool[best]};
            var results=PolicySearch.Evaluate(pair,p=>Series(p,12200000,1024,7,true,true,null,true));
            for(int i=0;i<2;i++){
                string line=(i==0?"previous":"candidate")+","+results[i].Full+","+results[i];
                Console.WriteLine(line);test.WriteLine(line);
            }
        }
    }
    public static void Bonus(string root,string folder){
        LoadMaps(root);
        var pool=new List<Planner>{new Planner(15,110,3)};
        foreach(int horizon in new[]{3,4,5})
        foreach(int danger in new[]{30,100})
        foreach(int pink in new[]{30,120})
        foreach(int hunt in new[]{0,100})
        foreach(int save in new[]{0,150})
            pool.Add(new Planner(25,danger,horizon,pink,1,hunt,0,save));
        var scores=PolicySearch.Evaluate(pool,p=>Series(p,8200000,80,7,true,true));
        int best=PolicySearch.Best(scores,s=>s.Wins*500+s.Cells*8-s.Losses*20);
        File.WriteAllText(Path.Combine(folder,"bonus.csv"),boards[7].Open+","+pool[best]+Environment.NewLine);
        using(var report=new StreamWriter(Path.Combine(folder,"test.csv"))){
            report.WriteLine("level,policy,wins,losses,cells,steps,pinks,value");
            foreach(int id in new[]{0,best}){
                string line="bonus,"+(id==0?"previous":"candidate")+","+Series(pool[id],8300000,512,7,true,true);
                report.WriteLine(line);Console.WriteLine(line);
            }
        }
    }
    public static void Endgame(string root,string folder){
        LoadMaps(root);
        var original=Planner.Load(Path.Combine(root,"results","reserve","candidate.csv"));
        using(var model=new StreamWriter(Path.Combine(folder,"candidate.csv")))
        using(var train=new StreamWriter(Path.Combine(folder,"train.csv")))
        using(var test=new StreamWriter(Path.Combine(folder,"test.csv"))){
            model.AutoFlush=true;train.AutoFlush=true;test.AutoFlush=true;
            model.WriteLine(original.ToString());
            train.WriteLine("level,policy,wins,losses,cells,steps,pinks,value");
            test.WriteLine("level,policy,wins,losses,cells,steps,pinks,value");
            for(int i=0;i<7;i++){
                var current=original.ForLayout(boards[i].Open);
                var pool=new List<Planner>{current};
                foreach(int limit in new[]{1,3})
                foreach(int safety in new[]{15,65,160})
                foreach(int horizon in new[]{3,5,6})pool.Add(current.Endgame(limit,safety,horizon));
                var scores=PolicySearch.Evaluate(pool,p=>Series(p,7100000,96,i,true,true));
                for(int j=0;j<pool.Count;j++)train.WriteLine((i+1)+","+pool[j].ToString().Replace(',','/')+","+scores[j]);
                int best=PolicySearch.Best(scores,s=>s.Wins*500+s.Value);
                var pair=new[]{current,pool[best]};
                for(int k=0;k<2;k++){
                    string line=(i+1)+","+(k==0?"previous":"candidate")+","+Series(pair[k],7200000,384,i,true,true);
                    test.WriteLine(line);Console.WriteLine(line);
                }
                model.WriteLine(boards[i].Open+","+pair[1]);
            }
        }
    }
    public static void Reserve(string root,string folder){
        LoadMaps(root);
        var original=Planner.Load(Path.Combine(root,"results","perimeter","candidate.csv"));
        using(var model=new StreamWriter(Path.Combine(folder,"candidate.csv")))
        using(var train=new StreamWriter(Path.Combine(folder,"train.csv")))
        using(var test=new StreamWriter(Path.Combine(folder,"test.csv"))){
            model.WriteLine(original.ToString());
            train.WriteLine("level,penalty,wins,losses,cells,steps,pinks,value");
            test.WriteLine("level,policy,wins,losses,cells,steps,pinks,value");
            for(int i=0;i<7;i++){
                var current=original.ForLayout(boards[i].Open);
                int powers=0;
                for(ulong m=boards[i].Pink;m!=0;m&=m-1)powers++;
                if(powers>=2){
                    int[] penalties={0,20,45,75,120,190,300,500};
                    var pool=Array.ConvertAll(penalties,n=>current.WithReserve(n));
                    var scores=PolicySearch.Evaluate(pool,p=>Series(p,6200000,384,i,true,true));
                    for(int j=0;j<pool.Length;j++)train.WriteLine((i+1)+","+penalties[j]+","+scores[j]);
                    int best=PolicySearch.Best(scores,s=>s.Wins*400+s.Value);
                    var pair=new[]{current,pool[best]};
                    for(int k=0;k<2;k++){
                        string line=(i+1)+","+(k==0?"previous":"candidate")+","+Series(pair[k],6400000,1024,i,true,true);
                        test.WriteLine(line);Console.WriteLine(line);
                    }
                    current=pair[1];
                }
                model.WriteLine(boards[i].Open+","+current);
            }
        }
    }
    public static void Train(string root,string folder,bool predict,bool hunt){
        LoadMaps(root);
        var grid=new List<Planner>();
        if(hunt){
            foreach(int speed in new[]{1,2})
            foreach(int danger in new[]{35,100})
            foreach(int depth in new[]{3,4,5})
            foreach(int pink in new[]{25,110})
            foreach(int capture in new[]{0,35,90})
                grid.Add(new Planner(35,danger,depth,pink,speed,capture));
        }else if(predict){
            foreach(int speed in new[]{1,2})
            foreach(int danger in new[]{30,70,130})
            foreach(int depth in new[]{3,4,5})
            foreach(int pink in new[]{10,60,130})
                grid.Add(new Planner(35,danger,depth,pink,speed));
        }else
        foreach(int finish in new[]{15,45})
        foreach(int danger in new[]{60,110,160})
        foreach(int depth in new[]{3,4,5})
        foreach(int pink in new[]{10,45,95,160})grid.Add(new Planner(finish,danger,depth,pink));
        var old=Planner.Load(Path.Combine(root,"results",hunt?"predict":predict?"levels":".","candidate.csv"));
        grid.Insert(0,old);
        var path=Path.Combine(folder,"candidate.csv");
        using(var model=new StreamWriter(path))
        using(var log=new StreamWriter(Path.Combine(folder,"train.csv"))){
            model.WriteLine(old.ToString());
            log.WriteLine("level,policy,wins,losses,cells,steps,pinks,value");
            for(int level=0;level<7;level++){
                grid[0]=old.ForLayout(boards[level].Open);
                var scores=PolicySearch.Evaluate(grid,p=>Series(p,hunt?6300:predict?4200:1000,hunt?80:predict?64:40,level,hunt));
                int best=PolicySearch.Best(scores,s=>s.Value);
                for(int i=0;i<grid.Count;i++)log.WriteLine((level+1)+","+grid[i].ToString().Replace(',','/')+","+scores[i]);
                model.WriteLine(boards[level].Open+","+grid[best]);
                Console.WriteLine("Level "+(level+1)+" selected "+grid[best]);
            }
        }
        var bestPolicy=Planner.Load(path);
        using(var log=new StreamWriter(Path.Combine(folder,"test.csv"))){
            log.WriteLine("level,policy,wins,losses,cells,steps,pinks,value");
            for(int i=0;i<7;i++)foreach(var agent in new[]{old,bestPolicy}){
                string line=(i+1)+","+(agent==old?"previous":"candidate")+","+Series(agent,hunt?57000:predict?48000:26000,hunt?320:predict?256:128,i,hunt);
                log.WriteLine(line);Console.WriteLine(line);
            }
        }
    }
}
