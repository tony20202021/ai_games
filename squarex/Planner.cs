using System;
using System.Collections.Generic;

public sealed class Board {
    // Up, right, down, left. The 60 undirected edges fit in one word.
    public static readonly int[] Keys={273,275,274,276};
    public static readonly int[] Step={-6,1,6,-1};
    public static readonly ulong[] Borders=new ulong[25];
    public static readonly ulong[,] Road=new ulong[36,4];
    public ulong Trail,Allowed=ulong.MaxValue;
    public int Open;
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
    readonly int finish,avoid,depth;
    readonly int[] risk=new int[36];
    public Planner(int finishBonus,int safety,int horizon){finish=finishBonus;avoid=safety;depth=horizon;}
    public override string ToString(){return string.Join(",",finish,avoid,depth);}
    public static Planner Load(string path){
        var a=Array.ConvertAll(System.IO.File.ReadAllText(path).Trim().Split(','),int.Parse);
        if(a.Length!=3 || a[2]<1 || a[2]>8)throw new FormatException("Invalid route weights");
        return new Planner(a[0],a[1],a[2]);
    }
    ulong wanted,allowed;
    int targets;
    int Search(int p,ulong trail,int left,int reverse,out int best){
        int score=int.MinValue;
        best=0;
        for(int d=0;d<4;d++){
            ulong edge=Board.Road[p,d];
            if((edge&allowed)==0)continue;
            int q=p+Board.Step[d];
            int now=(d==reverse?-14:0)+risk[q]*left/depth;
            if((trail&edge)==0 && (wanted&edge)!=0){
                now+=22;
                for(int i=0;i<25;i++){
                    if((targets&(1<<i))==0 || (Board.Borders[i]&edge)==0)continue;
                    now+=6;
                    if(((trail|edge)&Board.Borders[i])==Board.Borders[i])now+=finish;
                }
            }
            if(left>1){
                int unused;
                now+=Search(q,trail|edge,left-1,(d+2)%4,out unused)*8/10;
            }
            if(now>score){best=d;score=now;}
        }
        return score;
    }
    public int Choose(Board b,int p,int previous){
        wanted=0;targets=b.Open;allowed=b.Allowed;
        for(int i=0;i<25;i++)if((targets&(1<<i))!=0)wanted|=Board.Borders[i];
        for(int q=0;q<36;q++){
            risk[q]=0;
            foreach(int enemy in b.Enemies){
                int distance=Board.Distance(q,enemy);
                risk[q]-=distance==0?avoid*5:distance==1?avoid:distance==2?avoid/7:0;
            }
            // Guide the search even when the last unmarked edge is beyond the horizon.
            int nearest=12;
            for(int j=0;j<36;j++)for(int d=1;d<=2;d++)
                if((Board.Road[j,d]&wanted&~b.Trail)!=0)
                    nearest=Math.Min(nearest,Math.Min(Board.Distance(q,j),Board.Distance(q,j+Board.Step[d])));
            risk[q]-=nearest*4;
        }
        int best;
        Search(p,b.Trail,depth,previous<0?-1:(previous+2)%4,out best);
        return best;
    }
}
