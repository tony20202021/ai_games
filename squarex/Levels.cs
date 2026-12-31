using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Collections.Generic;

public static class Levels {
    static Board[] boards=new Board[7];
    static void LoadMaps(string root){
        int[] counts={9,18,19,18,16,9,12};
        for(int i=0;i<7;i++){
            int[] p=new int[640*400];
            using(var bmp=new Bitmap(Path.Combine(root,"levels","map"+(i+1)+".png"))){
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
        public int Wins,Losses,Cells,Steps,Pinks;
        public int Value {get{return Wins*150-Losses*60+Cells*8-Steps/6;}}
        public override string ToString(){return string.Join(",",Wins,Losses,Cells,Steps,Pinks,Value);}
    }
    static Score Series(Planner policy,int seed,int cases,int only,bool shieldMode){
        var total=new Score();
        for(int n=0;n<cases;n++){
            int level=only<0?n%7:only;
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
            int player=0,last=-1,shield=0;
            var enemies=shieldMode?new List<int>():b.Enemies;
            enemies.Add(35);
            if(level>=3)enemies.Add(35);
            var rng=new Random(seed+n+level*10000);
            for(int turn=0;turn<150;turn++){
                if(turn!=0 && turn%42==0)enemies.Add(35);
                if(shieldMode){
                    b.Blue=0;b.Enemies.Clear();
                    foreach(int e in enemies){
                        if(shield>0)b.Blue|=1UL<<e;
                        else if(!b.Enemies.Contains(e))b.Enemies.Add(e);
                    }
                }
                int dir=shieldMode && turn==0?1:policy.Choose(b,player,last);
                if((Board.Road[player,dir]&b.Allowed)==0)throw new Exception("Illegal turn");
                b.Visit(player,dir);player+=Board.Step[dir];last=dir;total.Steps++;
                if((b.Pink&(1UL<<player))!=0){
                    b.Pink&=~(1UL<<player);shield=20;total.Pinks++;
                }
                if(b.Open==0){total.Wins++;break;}
                if(shield>0)enemies.RemoveAll(e=>e==player);
                if(enemies.Contains(player)){total.Losses++;break;}
                if(turn%2==1 || (level>=4 && n%2==0)){
                    for(int i=0;i<enemies.Count;i++){
                        int e=enemies[i],next=e,best=int.MaxValue;
                        for(int d=0;d<4;d++)if((Board.Road[e,d]&b.Allowed)!=0){
                            int q=e+Board.Step[d];
                            if((b.Pink&(1UL<<q))!=0)continue;
                            int cost=Board.Distance(q,player)*(shieldMode && shield>0?-6:10)+rng.Next(24);
                            if(cost<best){best=cost;next=q;}
                        }
                        enemies[i]=next;
                    }
                    if(shield>0)enemies.RemoveAll(e=>e==player);
                    if(enemies.Contains(player)){total.Losses++;break;}
                }
                if(shield>0)shield--;
            }
            total.Cells+=Board.Count(map.Open)-Board.Count(b.Open);
        }
        return total;
    }
    // Each promotion must survive a second batch, independent of the search batch.
    public static void Evolve(string root,string folder,int generations){
        LoadMaps(root);
        var original=Planner.Load(Path.Combine(root,"results","hunt","candidate.csv"));
        var active=new Planner[7];
        for(int i=0;i<7;i++)active[i]=original.ForLayout(boards[i].Open);
        var rng=new Random(2157);
        using(var log=new StreamWriter(Path.Combine(folder,"evolution.csv"))){
            log.AutoFlush=true;
            log.WriteLine("generation,level,trial,oldWins,newWins,accepted");
            for(int g=1;g<=generations;g++){
                var rows=new List<string>{original.ToString()};
                for(int i=0;i<7;i++){
                    var pool=new List<Planner>{active[i]};
                    var seen=new HashSet<string>{active[i].ToString()};
                    while(pool.Count<13){
                        var proposal=active[i].Mutate(rng);
                        if(seen.Add(proposal.ToString()))pool.Add(proposal);
                    }
                    int seed=900000+g*1000;
                    var scores=PolicySearch.Evaluate(pool,p=>Series(p,seed,48,i,true));
                    int best=PolicySearch.Best(scores,s=>s.Wins*400+s.Value);
                    if(best>0){
                        var pair=new[]{active[i],pool[best]};
                        var val=PolicySearch.Evaluate(pair,p=>Series(p,seed+200,128,i,true));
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
                var policies=new[]{original.ForLayout(boards[i].Open),active[i]};
                for(int k=0;k<2;k++)output.WriteLine((i+1)+","+(k==0?"previous":"candidate")+","+Series(policies[k],780000,512,i,true));
            }
        }
        File.WriteAllLines(Path.Combine(folder,"candidate.csv"),finalRows);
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
