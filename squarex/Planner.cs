using System;
using System.Collections.Generic;

public sealed class Board {
    // Up, right, down, left. The 60 undirected edges fit in one word.
    public static readonly int[] Keys={273,275,274,276};
    public static readonly int[] Step={-6,1,6,-1};
    public static readonly ulong[] Borders=new ulong[25];
    public static readonly ulong[,] Road=new ulong[36,4];
    public TurnHistory History;
    public ulong Trail,Allowed=ulong.MaxValue;
    public int Open,Layout,WithoutNet,Prize;
    public int FirstPink=-1;
    public int NearestPink(){
        int node=-1;
        for(int p=0;p<36;p++)if((Pink&(1UL<<p))!=0 && (node<0 || Distance(0,p)<Distance(0,node)))node=p;
        return node;
    }
    public ulong Pink,Blue;
    public readonly List<int> Enemies=new List<int>();
    public static int Distance(int a,int b){return Math.Abs(a%6-b%6)+Math.Abs(a/6-b/6);}
    static Board(){
        for(int p=0;p<36;p++){
            if(p%6<5)Road[p,1]=Road[p+1,3]=1UL<<(p/6*5+p%6);
            if(p<30)Road[p,2]=Road[p+6,0]=1UL<<(30+p);
        }
        for(int i=0;i<25;i++){
            int p=i/5*6+i%5;
            Borders[i]=Road[p,1]|Road[p,2]|Road[p+1,2]|Road[p+6,1];
        }
    }
    public void Visit(int p,int d){
        Trail|=Road[p,d];
        for(int i=0;i<25;i++)if((Trail&Borders[i])==Borders[i])Open&=~(1<<i);
    }
    public static int Count(int mask){int n=0;while(mask!=0){n++;mask&=mask-1;}return n;}
}

public sealed class Planner {
    readonly int finish,avoid,depth,power,forecast,hunt,rim,reserve;
    bool protecting;
    Planner late;
    RiskNet network;
    int strength;
    readonly int[] penalty=new int[4];
    public void UseNetworkOf(Planner route){
        // Each candidate needs its own activation buffer for parallel evaluations.
        Attach(route.network.Copy(),route.strength);
    }
    public void Attach(RiskNet net,int scale){
        network=net;strength=scale;
        foreach(var child in routes.Values)child.Attach(net,scale);
        foreach(var child in starts.Values)child.Attach(net,scale);
        if(late!=null)late.Attach(net,scale);
    }
    int threshold,prizeWeight;
    public void ValuePrize(int weight){
        prizeWeight=weight;
        foreach(var route in routes.Values)route.ValuePrize(weight);
        foreach(var route in starts.Values)route.ValuePrize(weight);
        if(late!=null)late.ValuePrize(weight);
    }
    int clearBonus=-1;
    public void FinishAtClear(int reward){
        clearBonus=reward;
        foreach(var route in routes.Values)route.FinishAtClear(reward);
        foreach(var route in starts.Values)route.FinishAtClear(reward);
        if(late!=null)late.FinishAtClear(reward);
    }
    readonly int[] dangerDistance=new int[36];
    ulong powers;
    readonly int[] queue=new int[36],distance=new int[36];
    readonly int[] bonus=new int[36];
    readonly Dictionary<int,Planner> routes=new Dictionary<int,Planner>();
    readonly int[] risk=new int[36];
    public Planner(int finishBonus,int safety,int horizon,int pink=0,int speed=0,int capture=0,int outer=0,int save=0){reserve=save;rim=outer;hunt=capture;forecast=speed;power=pink;finish=finishBonus;avoid=safety;depth=horizon;}
    public void LoadNetwork(string folder){
        var net=RiskNet.Load(System.IO.Path.Combine(folder,"risk.txt"));
        int value=int.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(folder,"strength.txt")));
        Attach(net,value);
        string overrides=System.IO.Path.Combine(folder,"by-layout.csv");
        if(!System.IO.File.Exists(overrides))return;
        foreach(var line in System.IO.File.ReadAllLines(overrides)){
            var parts=line.Split(',');
            int layout=int.Parse(parts[0]),weight=int.Parse(parts[1]);
            var selected=parts.Length>2?RiskNet.Load(System.IO.Path.Combine(folder,parts[2])):net;
            Planner child;
            if(routes.TryGetValue(layout,out child))child.Attach(selected,weight);
            foreach(var pair in starts)if((pair.Key>>6)==layout)pair.Value.Attach(selected,weight);
        }
    }
    public override string ToString(){
        int[] values={finish,avoid,depth,power,forecast,hunt,rim,reserve};
        int length=values.Length;
        while(length>3 && values[length-1]==0)length--;
        string row=string.Join(",",Array.ConvertAll(values,x=>x.ToString()),0,length);
        return late==null?row:row+"|"+(threshold<0?"empty":threshold.ToString())+"|"+late;
    }
    public Planner SwitchAt(int cells,Planner other){
        if(cells==0)return Parse(ToString());
        if(cells<1 || cells>25 || late!=null || other.late!=null)
            throw new ArgumentException("Expected a single switch between two routes");
        return Parse(ToString()+"|"+cells+"|"+other);
    }
    public Planner AfterPower(Planner other){
        if(late!=null || other.late!=null)throw new ArgumentException("Expected two plain routes");
        return Parse(ToString()+"|empty|"+other);
    }
    public Planner Endgame(int cells,int safety,int horizon){
        var start=new Planner(finish,avoid,depth,power,forecast,hunt,rim,reserve);
        start.late=new Planner(60,safety,horizon,power,forecast,0,0,0);
        start.threshold=cells;
        return start;
    }
    public static Planner Load(string path){
        var lines=System.IO.File.ReadAllLines(path);
        var fallback=Parse(lines[0]);
        for(int i=1;i<lines.Length;i++){
            int split=lines[i].IndexOf(',');
            fallback.routes.Add(int.Parse(lines[i].Substring(0,split)),Parse(lines[i].Substring(split+1)));
        }
        return fallback;
    }
    static Planner Parse(string row){
        var parts=row.Split('|');
        if(parts.Length==3){
            var start=Parse(parts[0]);
            start.threshold=parts[1]=="empty"?-1:int.Parse(parts[1]);
            if(parts[1]!="empty" && (start.threshold<1 || start.threshold>25))throw new FormatException("Invalid endgame threshold");
            start.late=Parse(parts[2]);
            return start;
        }
        var a=Array.ConvertAll(row.Split(','),int.Parse);
        if((a.Length<3 || a.Length>8) || a[2]<1 || a[2]>8)throw new FormatException("Invalid route weights");
        return new Planner(a[0],a[1],a[2],a.Length>=4?a[3]:0,a.Length>=5?a[4]:0,a.Length>=6?a[5]:0,a.Length>=7?a[6]:0,a.Length>=8?a[7]:0);
    }
    ulong wanted,allowed;
    int targets,unassisted;
    int Search(int p,ulong trail,int left,int reverse,bool safe,ulong blue,int prize,out int best){
        int score=int.MinValue,raw=int.MinValue;
        best=0;
        for(int d=0;d<4;d++){
            ulong edge=Board.Road[p,d];
            if((edge&allowed)==0)continue;
            int q=p+Board.Step[d];
            bool pickup=!safe && (powers&(1UL<<q))!=0;
            int value=risk[q];
            if(forecast>0){
                int arrival=depth-left+1;
                int margin=dangerDistance[q]*2-arrival*forecast;
                int danger=margin<0?5*avoid:margin==0?avoid*2:margin<=2?avoid/2:0;
                value=bonus[q]+(pickup?power:safe?0:-danger);
            }
            if(reserve>0 && (safe || protecting) && (powers&(1UL<<q))!=0)value-=reserve;
            if((blue&(1UL<<q))!=0)value+=hunt;
            int now=(d==reverse?-14:0)+value*left/depth;
            int nextPrize=prize;
            if((trail&edge)==0 && (wanted&edge)!=0){
                now+=22;
                // Bias unfinished perimeter roads without rewarding repeated laps.
                if(rim!=0 && (d%2==1?(p/6==0 || p/6==5):(p%6==0 || p%6==5)))now+=rim;
                for(int i=0;i<25;i++){
                    if((targets&(1<<i))==0 || (Board.Borders[i]&edge)==0)continue;
                    now+=6;
                    bool special=(prize&(1<<i))!=0;
                    if(special)now+=prizeWeight;
                    if(((trail|edge)&Board.Borders[i])==Board.Borders[i]){
                        now+=finish+(special?2*prizeWeight:0);
                        nextPrize=0;
                    }
                }
            }
            // No enemy can catch us on a hypothetical turn after the board is cleared.
            if(clearBonus>=0 && (edge&wanted&~trail)!=0 && (wanted&~(trail|edge))==0)
                now+=clearBonus;
            else if(left>1){
                int unused;
                now+=Search(q,trail|edge,left-1,(d+2)%4,safe || pickup,blue&~(1UL<<q),nextPrize,out unused)*8/10;
            }
            if(left==depth){
                if(now>raw){raw=now;unassisted=d;}
                now-=penalty[d];
            }
            if(now>score){best=d;score=now;}
        }
        return score;
    }
    // Multi-source shortest paths through the roads visible on this board.
    void Guide(Board b,bool pink){
        int count=0;
        for(int p=0;p<36;p++){
            bool source=pink?(b.Pink&(1UL<<p))!=0:false;
            if(!pink)for(int d=0;d<4;d++)if((Board.Road[p,d]&wanted&allowed&~b.Trail)!=0)source=true;
            distance[p]=source?0:99;
            if(source)queue[count++]=p;
        }
        for(int i=0;i<count;i++){
            int p=queue[i];
            for(int d=0;d<4;d++)if((Board.Road[p,d]&allowed)!=0){
                int q=p+Board.Step[d];
                if(distance[q]<=distance[p]+1)continue;
                distance[q]=distance[p]+1;queue[count++]=q;
            }
        }
        for(int p=0;p<36;p++){
            if(!pink)bonus[p]=-Math.Min(12,distance[p])*9;
            else if(distance[p]<5)bonus[p]+=power*(5-distance[p])/5;
        }
    }
    public Planner MutateBonus(Random rng){
        if(late==null)throw new InvalidOperationException("Bonus strategy needs an endgame");
        var start=new Planner(finish,avoid,depth,power,forecast,hunt,rim,reserve);
        var end=late;
        int cut=threshold;
        switch(rng.Next(5)){
            case 0:cut=rng.Next(1,7);break;
            case 1:end=late.Mutate(rng,true,true);break;
            case 2:cut=rng.Next(1,7);end=late.Mutate(rng,true,true);break;
            default:start=start.Mutate(rng,true,true);break;
        }
        return start.SwitchAt(cut,end);
    }
    public Planner WithReserve(int penalty){
        return new Planner(finish,avoid,depth,power,forecast,hunt,rim,penalty);
    }
    public Planner Mutate(Random random,bool perimeter,bool evolveReserve=false){
        int[] a={finish,avoid,depth,Math.Max(1,power),Math.Max(1,forecast),hunt,rim,evolveReserve?reserve:0};
        int[] min={0,10,3,1,1,0,-20,0},max={140,220,5,220,2,300,120,240};
        for(int i=random.Next(1,4);i>0;i--){
            int j=evolveReserve?random.Next(8):perimeter && random.Next(3)==0?6:random.Next(6);
            int delta=j==2 || j==4?1:random.Next(5,61);
            a[j]=Math.Min(max[j],Math.Max(min[j],a[j]+(random.Next(2)==0?delta:-delta)));
        }
        return new Planner(a[0],a[1],a[2],a[3],a[4],a[5],a[6],a[7]);
    }
    readonly Dictionary<long,Planner> starts=new Dictionary<long,Planner>();
    public void AddOpenings(string path){
        foreach(var line in System.IO.File.ReadAllLines(path)){
            var a=line.Split(new[]{','},3);
            starts.Add((long.Parse(a[0])<<6)+int.Parse(a[1]),Parse(a[2]));
        }
    }
    public void AddBonus(string path){
        var line=System.IO.File.ReadAllLines(path)[0];
        int split=line.IndexOf(',');
        routes[int.Parse(line.Substring(0,split))]=Parse(line.Substring(split+1));
    }
    public bool HasLevelTable {get{return routes.Count>=7;}}
    public Planner ForLayout(int layout){
        Planner route;
        return routes.TryGetValue(layout,out route)?route:this;
    }
    void Predict(Board b){
        int count=0;
        for(int p=0;p<36;p++)dangerDistance[p]=99;
        foreach(int e in b.Enemies)if(dangerDistance[e]!=0){
            dangerDistance[e]=0;queue[count++]=e;
        }
        for(int i=0;i<count;i++){
            int p=queue[i];
            for(int d=0;d<4;d++)if((Board.Road[p,d]&allowed)!=0){
                int q=p+Board.Step[d];
                if((powers&(1UL<<q))!=0 || dangerDistance[q]!=99)continue;
                dangerDistance[q]=dangerDistance[p]+1;queue[count++]=q;
            }
        }
    }
    public int Choose(Board b,int p,int previous){
        Planner route;
        if(b.FirstPink>=0 && starts.TryGetValue(((long)b.Layout<<6)+b.FirstPink,out route))return route.Choose(b,p,previous);
        if(routes.TryGetValue(b.Layout,out route))return route.Choose(b,p,previous);
        if(late!=null && (threshold<0?b.Pink==0 && b.Blue==0:Board.Count(b.Open)<=threshold))return late.Choose(b,p,previous);
        protecting=b.Blue!=0 && b.Enemies.Count==0;
        powers=b.Pink;wanted=0;targets=b.Open;allowed=b.Allowed;
        for(int i=0;i<25;i++)if((targets&(1<<i))!=0)wanted|=Board.Borders[i];
        if(power>0){
            Guide(b,false);
            if(b.Pink!=0 && b.Enemies.Count>0)Guide(b,true);
        }
        if(forecast>0)Predict(b);
        else for(int q=0;q<36;q++){
            risk[q]=0;
            foreach(int enemy in b.Enemies){
                int distance=Board.Distance(q,enemy);
                risk[q]-=distance==0?avoid*5:distance==1?avoid:distance==2?avoid/7:0;
            }
            if(power>0){
                risk[q]+=bonus[q];
                if((b.Pink&(1UL<<q))!=0)risk[q]=power;
                continue;
            }
            // Guide the search even when the last unmarked edge is beyond the horizon.
            int nearest=12;
            for(int j=0;j<36;j++)for(int d=1;d<=2;d++)
                if((Board.Road[j,d]&wanted&~b.Trail)!=0)
                    nearest=Math.Min(nearest,Math.Min(Board.Distance(q,j),Board.Distance(q,j+Board.Step[d])));
            risk[q]-=nearest*4;
        }
        if(network!=null)for(int d=0;d<4;d++)if((Board.Road[p,d]&allowed)!=0)
        {
            var features=RiskNet.Features(b,p,d);
            double riskValue=network.Predict(features);
            if(b.History!=null)riskValue=b.History.Predict(riskValue,features);
            penalty[d]=(int)Math.Round(strength*riskValue);
        }
        int best;
        Search(p,b.Trail,depth,previous<0?-1:(previous+2)%4,false,b.Blue,b.Prize,out best);
        b.WithoutNet=unassisted;
        return best;
    }
}
