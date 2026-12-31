using System;
using System.IO;
using System.Collections.Generic;
public sealed class SquareAgent {
    public readonly Board Map=new Board();
    public int X=-1,Y=-1,Turns,Green;
    public bool Dodge,Bonus,Motion;
    public int Projections;
    // SQUARES reads 21 even when the award banner hides completed cells.
    public static bool ExtraEarned(int[] p){
        return Pixel(p,564,122)==0xffffff && Pixel(p,573,128)==0xffffff &&
            Pixel(p,561,140)==0xffffff && Pixel(p,573,144)==0xffffff &&
            Pixel(p,586,122)==0xffffff && Pixel(p,586,138)==0xffffff &&
            Pixel(p,581,138)!=0xffffff && Pixel(p,593,138)!=0xffffff &&
            Pixel(p,590,144)==0xffffff;
    }
    public int LaunchDirection=-1;
    public int StartKey(int[] ready){
        Read(ready);
        int target=Map.NearestPink();
        LaunchDirection=target>=0 && target/6>target%6 && (Board.Road[0,2]&Map.Allowed)!=0?2:1;
        X=Y=-1;
        return Board.Keys[LaunchDirection];
    }
    // Index each half of a road separately. A sprite approaching the junction
    // stays at its nearest node. Project only departures observed twice.
    int[] previous=new int[144],current=new int[144];
    public void BeginSample(){
        var swap=previous;previous=current;current=swap;
        Array.Clear(current,0,current.Length);
    }
    public int Project(int node,int dx,int dy){
        int offset=Math.Max(Math.Abs(dx),Math.Abs(dy));
        if(offset<=5)return node;
        int d=Math.Abs(dx)>Math.Abs(dy)?(dx>0?1:3):(dy>0?2:0);
        if(Board.Road[node,d]==0)return node;
        int key=node*4+d;
        current[key]=Math.Max(current[key],offset);
        int lastOffset=Math.Abs(previous[key]);
        if(offset<20 || lastOffset==0 || offset-lastOffset>18 ||
           (offset<=lastOffset && !(offset==lastOffset && previous[key]<0)))return node;
        current[key]=-offset;
        return node+Board.Step[d];
    }
    public bool Occupied(int node,int d){return (traffic&Board.Road[node,d])!=0;}
    public bool Approaching(int node,int d){
        // Is an enemy moving toward node along its d-th road?
        int from=node+Board.Step[d];
        int far=from*4+(d+2)%4;
        int near=node*4+d;
        int now=Math.Abs(current[near]),before=Math.Abs(previous[near]);
        return current[far]<0 || (now>0 && before>now && before-now<=18);
    }
    public RiskTrace Trace;
    public long Frame;
    public int Detours;
    ulong traffic;
    int last=-1,dir=-1,still=0;
    public static int CX(int c){return 103+84*c;}
    public static int CY(int r){return (int)Math.Round(13+66*8.0/7*r);}
    static int Pixel(int[] p,int x,int y){return p[y*640+x]&0xffffff;}
    public static bool ScoreBoard(int[] p){
        return Pixel(p,108,150)==0xaa0000 && Pixel(p,520,110)==0xaa0000 &&
               Pixel(p,159,14)==0xaa0000 && Pixel(p,510,390)==0xaa0000;
    }
    public static bool NewGamePrompt(int[] p){
        return Pixel(p,195,175)==0xffff55 && Pixel(p,428,227)==0xffff55 &&
               Pixel(p,196,176)==0x5555ff && Pixel(p,427,226)==0x5555ff;
    }
    public static bool RepeatPractice(int[] p){
        if(Pixel(p,184,160)!=0xffffff || Pixel(p,442,243)!=0xffffff ||
           Pixel(p,442,200)!=0xffffff || Pixel(p,440,242)!=0)return false;
        int blue=0;
        for(int y=207;y<=221;y+=2)for(int x=225;x<=405;x+=2)
            if(Pixel(p,x,y)==0x5555ff)blue++;
        return blue>100;
    }
    public static bool ContinuePrompt(int[] p){
        return Pixel(p,108,150)==0xffffff && Pixel(p,252,26)==0xaa0000 &&
               Pixel(p,274,42)==0xffffaa && Pixel(p,273,300)==0xffffaa &&
               Pixel(p,325,341)==0xaaaaaa && Pixel(p,465,341)==0xaaaaaa;
    }
    public static bool Initials(int[] p){
        if(!ScoreBoard(p))return false;
        int n=0;
        for(int y=231;y<=245;y+=2)for(int x=226;x<397;x+=2)
            if(Pixel(p,x,y)==0xffff55)n++;
        if(n<180)return false;
        // The hall of fame has a yellow heading that is absent during initials entry.
        for(int y=75;y<=100;y+=2)for(int x=210;x<=390;x+=2)
            if(Pixel(p,x,y)==0xffff55)return false;
        return true;
    }
    public static bool Ready(int[] p){return Pixel(p,97,7)==0x5555ff && Pixel(p,202,180)==0x00aa00;}
    public void Read(int[] p){
        if(Motion)BeginSample();
        traffic=0;Map.Blue=0;Map.Enemies.Clear();X=Y=-1;
        for(int y=10;y<=393;y+=2)for(int x=100;x<=525;x+=2){
            int c=Pixel(p,x,y);
            if(c!=0xffff55 && c!=0xff5555 && c!=0x0000ff)continue;
            if(Pixel(p,x+3,y+3)!=c || Pixel(p,x+3,y)!=c || Pixel(p,x,y+3)!=c)continue;
            int xx=x+2,yy=y+2;
            if(Math.Abs(xx-CX((xx-61)/84))>4 && Math.Abs(yy-CY((yy+25)/75))>4)continue;
            if(c==0xffff55){X=xx;Y=yy;}
            else {
                int node=(xx-61)/84+6*((yy+25)/75);
                if(c==0x0000ff)Map.Blue|=1UL<<node;
                else {
                    int dx=xx-CX(node%6),dy=yy-CY(node/6);
                    int target=Motion?Project(node,dx,dy):node;
                    if(target!=node)Projections++;
                    if(!Map.Enemies.Contains(target))Map.Enemies.Add(target);
                    if(Math.Abs(dx)>5)traffic|=Board.Road[node,dx>0?1:3];
                    if(Math.Abs(dy)>5)traffic|=Board.Road[node,dy>0?2:0];
                }
            }
        }
        int yellow=0;
        for(int y=242;y<=255;y++)for(int x=544;x<=612;x++)if(Pixel(p,x,y)==0xffff55)yellow++;
        Bonus=yellow>400;
        Map.Layout=0;Map.Open=0;Map.Trail=0;Map.Allowed=0;Map.Pink=0;Green=0;
        for(int v=0;v<36;v++)if(Pixel(p,CX(v%6),CY(v/6))==0xff55ff)Map.Pink|=1UL<<v;
        for(int i=0;i<25;i++){
            int x=CX(i%5)+20,y=CY(i/5)+20;
            if(Pixel(p,x,y)==0x55ff55){Green++;Map.Layout|=1<<i;}
            if(Pixel(p,x,y)==0xaaaaaa || (Bonus && Pixel(p,x,y)==0))Map.Open|=1<<i;
        }
        Map.Prize=0;
        if(!Bonus && Green==0)for(int i=0;i<25;i++){
            if((Map.Open&(1<<i))==0)continue;
            int x=CX(i%5),y=CY(i/5),cyan=0,gold=0;
            for(int j=20;j<60;j+=3)for(int k=12;k<72;k+=3){
                int c=Pixel(p,x+k,y+j);
                if(c==0x55ffff)cyan++;
                if(c==0xffff55)gold++;
            }
            if(cyan>=5 && gold>=5){Map.Prize=1<<i;break;}
        }
        Map.Layout|=Map.Open;
        // The extra cube can appear in a previously blue corner or at the center.
        // Keep the original route family while allowing the new target in Open.
        if(Bonus)Map.Layout=((1<<25)-1)&~((1<<0)|(1<<4)|(1<<12)|(1<<20)|(1<<24));
        for(int v=0;v<36;v++)for(int d=1;d<=2;d++){
            if(Board.Road[v,d]==0)continue;
            int mid=Pixel(p,CX(v%6)+(d==1?42:0),CY(v/6)+(d==2?38:0));
            if(mid!=0x0000aa)Map.Allowed|=Board.Road[v,d];
            int n=0;
            for(int k=9;k<65;k+=3){
                int x=CX(v%6)+(d==1?k:0),y=CY(v/6)+(d==2?k:0);
                if(Pixel(p,x,y)==0xaa0000 || Pixel(p,x-1,y)==0xaa0000 || Pixel(p,x,y-1)==0xaa0000)n++;
            }
            if(n>=8)Map.Trail|=Board.Road[v,d];
        }
    }
    int restartLayout,startSamples;
    long restartFrame;
    public void AwaitRestart(int layout){
        Reset();still=0;restartLayout=layout;restartFrame=Frame;
    }
    public bool ResumeAtStart(){
        if(restartLayout==0)return true;
        bool atStart=X>=100 && X<=130 && Y>=10 && Y<=25 && Green==0 && Map.Trail==0;
        // Pink pickups can appear one refresh later than the player.
        startSamples=atStart?startSamples+1:0;
        if(startSamples<2 && Frame-restartFrame<420)return false;
        int expected=restartLayout;
        Reset();still=0;
        if(atStart && Map.Layout!=0 && (Map.Layout&~expected)==0 && Board.Count(expected^Map.Layout)<=2){
            Map.Open=Map.Layout=expected;
        }
        return true;
    }
    public int Next(int[] pixels,Planner planner){
        int oldX=X,oldY=Y;
        Read(pixels);
        return Decide(planner,oldX,oldY);
    }
    public int Decide(Planner planner,int oldX,int oldY){
        if(!ResumeAtStart())return -1;
        if(X<0 || Map.Open==0){if(X<0)still=0;return -1;}
        if(Map.Trail==0 && X<=145 && Y<25)Map.FirstPink=Map.NearestPink();
        still=(X==oldX && Y==oldY)?still+1:0;
        if(still>=6){Reset();still=0;}
        int col=(X-61)/84,row=(Y+25)/75;
        int node=col+row*6;
        int dx=Math.Abs(X-CX(col)),dy=Math.Abs(Y-CY(row));
        if(node==last || dx+dy>27)return -1;
        if(dir>=0 && node!=last+Board.Step[dir] && dx+dy>4)return -1;
        ulong trail=Map.Trail;
        int open=Map.Open;
        if(last>=0 && node==last+Board.Step[dir])Map.Visit(last,dir);
        int move=planner.Choose(Map,node,dir);
        if(LaunchDirection>=0 && Turns==0 && node==0){
            // The practice prompt already consumed the first arrow.
            move=dx>4?1:dy>4?2:LaunchDirection;
        }
        if(Dodge && (traffic&Board.Road[node,move])!=0){
            ulong clear=Map.Allowed&~traffic;
            for(int d=0;d<4;d++)if((Board.Road[node,d]&clear)!=0){
                ulong original=Map.Allowed;
                Map.Allowed=clear;
                move=planner.Choose(Map,node,dir);
                Map.Allowed=original;
                Detours++;
                break;
            }
        }
        if(!Bonus && still==0 && (X!=oldX || Y!=oldY)){
            if(Trace!=null)Trace.Record(Frame,Map,node,move);
            if(Map.History!=null)Map.History.Remember(RiskNet.Features(Map,node,move));
        }
        Map.Trail=trail;Map.Open=open;
        last=node;dir=move;Turns++;
        return move;
    }
    public int DecisionNode {get{return last;}}
    public SquareAgent AfterAction(int action){
        // Used only by the headless training probe, with the ordinary planner.
        var clone=new SquareAgent{X=X,Y=Y,Turns=Turns,last=last,dir=action,still=still};
        clone.Map.FirstPink=Map.FirstPink;
        return clone;
    }
    public void ClearHistory(){if(Map.History!=null)Map.History.Reset();}
    public void Reset(){restartLayout=startSamples=0;ClearHistory();last=dir=-1;Map.FirstPink=-1;if(Motion)Array.Clear(current,0,current.Length);}
}

// A single refresh can temporarily hide part or all of the reserve icons.
public sealed class LifeCounter {
    public int Count {get;private set;}
    int pending,frames;
    public LifeCounter(){Count=pending=4;}
    // The four cube icons saturate. The CUBES and LEVEL labels share a font.
    static readonly int[][] digits={
        new[]{112,496,112,112,112,508,508},new[]{508,14,14,508,448,448,254},
        new[]{508,14,14,254,14,14,508},new[]{14,56,224,463,511,14,14},
        new[]{254,448,448,254,14,14,508},new[]{252,448,508,462,462,462,252},
        new[]{508,14,14,14,14,14,14}
    };
    public static int Digit(int[] p,int x,int y,int color){
        int options=(1<<digits.Length)-1;
        for(int i=0;i<7 && options!=0;i++){
            int row=0;
            for(int j=0;j<9;j++)row=row*2+((p[(y+2*i)*640+x+j]&0xffffff)==color?1:0);
            for(int d=0;d<digits.Length;d++)if(digits[d][i]!=row)options&=~(1<<d);
        }
        for(int d=0;d<digits.Length;d++)if(options==(1<<d))return d+1;
        return -1;
    }
    public static int Read(int[] p){
        int label=Digit(p,73,362,0x5555ff);
        if(label>0)return label;
        int icons=0;
        for(int i=0;i<4;i++)if((p[390*640+10+i*23]&0xffffff)==0xffff55)icons++;
        return icons;
    }
    public bool Update(int visible){
        if(pending!=visible){pending=visible;frames=0;}
        if(++frames<(visible==0?30:5) || visible==Count)return false;
        if(visible==Count-1){Count=visible;return true;}
        if(visible>Count)Count=visible;
        return false;
    }
}

// With unlimited cubes the reserve icons never signal a lost attempt.
// The same board restarts at the top left with every road unmarked.
public sealed class RestartDetector {
    bool armed,waiting;
    public static bool Lost(int[] p){
        return (p[180*640+197]&0xffffff)==0xaa0000 && (p[180*640+426]&0xffffff)==0xaa0000 &&
               (p[224*640+197]&0xffffff)==0xaa0000 && (p[224*640+426]&0xffffff)==0xaa0000;
    }
    public bool Update(SquareAgent a,int layout,bool banner=false){
        if(layout==0 || a.Bonus){armed=waiting=false;return false;}
        if(waiting){
            if(!banner && a.Map.Trail==0)waiting=false;
            return false;
        }
        if(banner && armed){armed=false;waiting=true;return true;}
        if(a.Map.Trail!=0 && a.Map.Layout==layout && a.X>=0)armed=true;
        if(!armed || a.X<100 || a.X>132 || a.Y<10 || a.Y>35 ||
            a.Map.Trail!=0 || a.Green!=0 || a.Map.Layout!=layout)return false;
        armed=false;
        return true;
    }
}
