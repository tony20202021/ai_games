using System;
using System.IO;
using System.Collections.Generic;

public partial class Digger {
    // DOSBox drops held keyboard events on restore even when the key bitmap survives.
    static void RestoreInput(int previous){
        Core.RestoreDecision();
        if(previous==0)return;
        Core.Press(previous,false);
        Core.Press(previous,true);
    }
    public static bool TimingComplete;
    // Restore the same emulated state for each command. Stop the replay at
    // the fork: observations in the rest of the original recording no longer apply.
    public static void Probe(string root,string folder,string csv,int tick,int delay,int length,int repeats){
        var b=new Digger();
        if(tick<0 || tick%3!=0 || length<=0 || length%3!=0)throw new ArgumentException("Expected multiples of three");
        Core.Start(root,"DIGGER.COM",800);
        try{
            b.Tick(500+delay);
            b.Hold(32);b.Tick(6);b.Hold(0);b.Tick(65);
            using(var log=new StreamReader(csv)){
                string header=log.ReadLine();
                if(!header.StartsWith("frame,x,y,gems,enemies,goal,direction,fire,"))throw new InvalidDataException("Expected a Digger action log");
                for(int t=0;t<=tick;t+=3){
                    string s=log.ReadLine();
                    if(s==null)throw new InvalidDataException("Recording too short");
                    string[] v=s.Split(',');
                    if(int.Parse(v[0])!=t)throw new InvalidDataException("Timestamp mismatch");
                    b.Read();
                    int command=int.Parse(v[6]);
                    if(t==tick){
                        Core.Save(Path.Combine(folder,"fork.png"));
                        bool match=b.x==int.Parse(v[1]) && b.y==int.Parse(v[2]) && b.remaining==int.Parse(v[3])
                            && b.enemies.Count==int.Parse(v[4]) && b.Points()==int.Parse(v[13]);
                        Console.WriteLine("fork={0} position={1},{2} points={3} gems={4} enemies={5} match={6}",
                            t,b.x,b.y,b.Points(),b.remaining,b.enemies.Count,match);
                        File.WriteAllText(Path.Combine(folder,"origin.csv"),header+Environment.NewLine+s+Environment.NewLine);
                        if(!match)throw new InvalidDataException("Replay diverged before fork");
                        b.Branches(folder,length,repeats,command);
                        return;
                    }
                    if(b.x>=0){b.missing=0;b.Hold(keys[command]);}
                    else if(++b.missing>8)b.Hold(0);
                    if(v[7]=="1")Core.Press(Fire,true);
                    b.Tick(3);
                    if(v[7]=="1")Core.Press(Fire,false);
                }
            }
        }finally{Core.Close();}
    }
    // Compare the two headings alone. No replanning or firing after the fork.
    // The full game still needs separate tests because it replans every 3 ticks.
    public static void CollectFinishes(int limit){
        int next=0;
        Examine=delegate(Digger bot,int time,bool shoot,int cooldown){
            if(time<next || limit<=0 || shoot || bot.heading==bot.moving || bot.Points()<0)return;
            int target=bot.StraightTarget(Col(bot.x)+15*Row(bot.y));
            if(target<0)return;
            next=time+120;limit--;
            string dst=Path.Combine(bot.folder,"finish-"+time);
            Directory.CreateDirectory(dst);
            Core.Save(Path.Combine(dst,"fork.png"));
            Core.CaptureDecision();
            try{
                using(var log=new StreamWriter(Path.Combine(dst,"turns.csv"))){
                    log.WriteLine("frame,x,y,target,reason,repeat,order,straight,direction,grave,nextBoard,gain");
                    for(int i=0;i<4;i++){
                        bool straight=i==1 || i==2;
                        int d=straight?bot.moving:bot.heading;
                        RestoreInput(bot.held);
                        var b=new Digger{held=bot.held};
                        b.Hold(keys[d]);
                        int grave=-1,board=-1,score=bot.Points(),gain=0,last=-1;
                        for(int f=3;f<=480;f+=3){
                            b.Tick(3);b.Read();
                            int value=b.Points();
                            if(value==last && value>=0 && value%25==0)gain=Math.Max(gain,value-score);
                            last=value;
                            if(f==36 && i<2)Core.Save(Path.Combine(dst,"step-"+d+".png"));
                            if(Review.Grave(b.map)>=0){grave=f;break;}
                            if(b.remaining>=10 && Math.Abs(b.x-160)<=6 && Math.Abs(b.y-187)<=5){board=f;break;}
                        }
                        log.WriteLine(string.Join(",",time,bot.x,bot.y,target,bot.reason,i/2,i%2,straight?1:0,"RULD"[d],grave,board,gain));
                    }
                }
            }finally{RestoreInput(bot.held);}
        };
    }
    public static bool ShotControls;
    // Compare the same motion and identical continuation planner. A simulated
    // cooldown hides the shot from the planner without firing in the emulator.
    void ShotStudy(string dst){
        int score=Points();
        bool originalSkip=SkipAimLast;
        string[] names={"ordinary","fire","cooldown","hold","skipAim"};
        Core.CaptureDecision();
        try{
            using(var log=new StreamWriter(Path.Combine(dst,"shoot.csv"))){
                log.WriteLine("repeat,order,mode,x15,y15,x45,y45,grave,nextBoard,gain");
                for(int r=0;r<2;r++)for(int i=0;i<names.Length;i++){
                    int mode=r==0?i:names.Length-1-i;
                    SkipAimLast=mode==4;
                    RestoreInput(held);
                    var b=new Digger{held=held,w=w,heading=heading};
                    b.Hold(keys[heading]);
                    bool firing=mode==1;
                    if(firing)Core.Press(Fire,true);
                    int ready=mode==1 || mode==2?w[5]:0;
                    int x15=-1,y15=-1,x45=-1,y45=-1,grave=-1,board=-1,gain=0,prev=-1;
                    for(int t=3;t<=480;t+=3){
                        b.Tick(3);
                        if(firing){Core.Press(Fire,false);firing=false;}
                        b.Read();
                        if(t==15){x15=b.x;y15=b.y;}
                        if(t==45){x45=b.x;y45=b.y;}
                        int value=b.Points();
                        if(value>=0 && value==prev && value%25==0)gain=Math.Max(gain,value-score);
                        prev=value;
                        if(Review.Grave(b.map)>=0){grave=t;break;}
                        if(b.remaining>=10 && Math.Abs(b.x-160)<=6 && Math.Abs(b.y-187)<=5){board=t;break;}
                        if(b.x>=0)b.Track(t);
                        if(t<480 && t>=(mode==3?66:21))b.ContinuePlan(t,ref ready,ref firing);
                    }
                    log.WriteLine(string.Join(",",r,i,names[mode],x15,y15,x45,y45,grave,board,gain));
                }
            }
        }finally{SkipAimLast=originalSkip;RestoreInput(held);}
    }
    public static bool ApproachCases;
    // Same approach from a single image. Optionally turn left for 12 ticks before resuming the climb.
    public static void TimeShots(int tick,bool side){
        TimingComplete=false;
        Examine=delegate(Digger bot,int t,bool shoot,int cooldown){
            if(t!=tick)return;
            if(bot.heading!=1 || bot.moving!=1 || bot.x<0 || cooldown>0 || shoot || bot.Points()<0)
                throw new InvalidDataException("Expected upward motion with weapon ready");
            Core.Save(Path.Combine(bot.folder,"aim.png"));
            Core.CaptureDecision();
            int score=bot.Points();
            try{
                using(var log=new StreamWriter(Path.Combine(bot.folder,"timing.csv"))){
                    log.WriteLine("repeat,order,fireTick,x,y,shotX,shotY,grave,nextBoard,gain,turnTick");
                    int count=side?61:22;
                    for(int repeat=0;repeat<2;repeat++)for(int order=0;order<count;order++){
                        int option=repeat==0?order:count-1-order;
                        int turn=side && option!=0?3*((option-1)/5):-1;
                        int mode=(option-1)%5;
                        int delay=option==0?-1:side?(mode==0?-1:turn+3*(mode-1)):3*(option-1);
                        RestoreInput(bot.held);
                        var b=new Digger{held=bot.held};
                        b.Hold(keys[1]);
                        int sx=-1,sy=-1,grave=-1,next=-1,last=-1,gain=0;
                        for(int f=0;f<480;f+=3){
                            if(f==turn)b.Hold(keys[2]);
                            if(turn>=0 && f==turn+12)b.Hold(keys[1]);
                            if(f==delay){
                                sx=f==0?bot.x:b.x;sy=f==0?bot.y:b.y;
                                Core.Press(Fire,true);
                            }
                            b.Tick(3);
                            if(f==delay)Core.Press(Fire,false);
                            if(repeat==0 && order==0 && (f==33 || f==57))Core.Save(Path.Combine(bot.folder,"control-"+(f+3)+".png"));
                            b.Read();
                            int points=b.Points();
                            if(points>=0 && points==last && points%25==0)gain=Math.Max(gain,points-score);
                            last=points;
                            if(Review.Grave(b.map)>=0){grave=t+f+3;break;}
                            if(b.remaining>=10 && Math.Abs(b.x-160)<=6 && Math.Abs(b.y-187)<=5){next=t+f+3;break;}
                        }
                        log.WriteLine(string.Join(",",repeat,order,delay<0?-1:t+delay,bot.x,bot.y,sx,sy,grave,next,gain,turn<0?-1:t+turn));
                        log.Flush();
                    }
                }
                TimingComplete=true;
            }finally{RestoreInput(bot.held);}
        };
    }
    // Compare reactions at a vertical crossing against an enemy coming from the right.
    public static void RetreatTest(){
        TimingComplete=false;
        Examine=delegate(Digger bot,int t,bool shoot,int cooldown){
            if(TimingComplete || bot.moving!=1 || bot.heading!=1 || bot.y<141 || bot.y>150 || bot.Points()<0)return;
            int enemy=bot.enemies.Find(p=>p%320-bot.x>=40 && p%320-bot.x<=70 && bot.y-p/320>=40 && bot.y-p/320<=60);
            if(enemy==0)return;
            Core.Save(Path.Combine(bot.folder,"cross.png"));
            Core.CaptureDecision();
            try{
                using(var log=new StreamWriter(Path.Combine(bot.folder,"retreat.csv"))){
                    log.WriteLine("tick,x,y,enemyX,enemyY,repeat,delay,action,x39,y39,grave,gain");
                    for(int r=0;r<2;r++)for(int i=0;i<31;i++){
                        int option=r==0?i:30-i;
                        int d=option==0?1:new[]{3,2,0}[(option-1)%3];
                        int delay=option==0?0:3*((option-1)/3);
                        RestoreInput(bot.held);
                        var b=new Digger{held=bot.held,w=bot.w,heading=1};
                        b.Hold(keys[1]);
                        int grave=-1,gain=0,last=-1,x39=-1,y39=-1,ready=cooldown;
                        bool firing=false;
                        for(int f=0;f<240;f+=3){
                            if(f==delay){b.heading=d;b.Hold(keys[d]);}
                            b.Tick(3);
                            if(firing){Core.Press(Fire,false);firing=false;}
                            b.Read();
                            if(f==36){x39=b.x;y39=b.y;}
                            int value=b.Points();
                            if(value>=0 && value==last && value%25==0)gain=Math.Max(gain,value-bot.Points());
                            last=value;
                            if(Review.Grave(b.map)>=0){grave=f+3;break;}
                            if(f+3>=54 && f+3<240)b.ContinuePlan(f+3,ref ready,ref firing);
                        }
                        log.WriteLine(string.Join(",",t,bot.x,bot.y,enemy%320,enemy/320,r,delay,"RULD"[d],x39,y39,grave,gain));
                        log.Flush();
                    }
                }
                TimingComplete=true;
            }finally{RestoreInput(bot.held);}
        };
    }
    public static bool ContinueCases;
    // Keep the initial action for one crossing, then let the ordinary planner
    // react to the new observations. Start a fresh plan per alternative.
    void ContinuePlan(int elapsed,ref int readyAt,ref bool firing){
        if(x<0){
            if(++missing>8)Hold(0);
            return;
        }
        missing=0;
        int cell=Col(x)+Row(y)*15;
        int axis=heading%2==0?Math.Abs(x-20-Col(x)*20):Math.Abs(y-25-Row(y)*18);
        Strategy(cell,elapsed,elapsed>=readyAt);
        heading=Tactics(cell,elapsed,axis<=4 || blocked>=4,out firing);
        Hold(keys[heading]);
        if(firing){Core.Press(Fire,true);readyAt=elapsed+w[5];}
    }
    public static bool FlankCases,DescentCases,ExitCases,DropCases,CrowdCases,LeadCases,AdviceCases;
    public static void Collect(int limit,int length,int repeats){
        int next=0;
        var seen=new Dictionary<string,int>();
        Examine=delegate(Digger bot,int time,bool shoot,int cooldown){
            if(time<next || limit<=0 || bot.Points()<0)return;
            int cell=Col(bot.x)+15*Row(bot.y);
            int gem=bot.plan.aim==Aim.Emerald?bot.plan.target:-1;
            string type=null;
            if(FlankCases){
                if(!shoot || bot.plan.aim!=Aim.Shoot || bot.moving<0 ||
                   bot.moving%2==bot.heading%2 || bot.Crowd(cell,4)<2)return;
                type="flank";
            }
            else if(DescentCases){
                if(shoot || bot.DescentSide(cell,time)<0)return;
                type="descent";
            }
            else if(ExitCases){
                if(shoot || !bot.TurnBetweenBags())return;
                type="between";
            }
            else if(CrossCases){
                if(shoot || cooldown>0 || bot.held!=keys[bot.heading] || !bot.CrossingShot(cell,bot.heading))return;
                type="crossing";
            }
            else if(ApproachCases){
                if(ShotControls && (bot.moving!=0 && bot.moving!=2))return;
                if(bot.remaining!=1 || bot.moving<0 || bot.moving!=bot.heading || shoot || cooldown>0)return;
                int id=Array.IndexOf(bot.gems,true);
                int a=20+20*(id%15)-bot.x,b=25+18*(id/15)-bot.y;
                int ahead=a*dx[bot.moving]+b*dy[bot.moving];
                if(ahead<60 || ahead>95 || Math.Abs(a*dy[bot.moving]-b*dx[bot.moving])>5)return;
                type="approach_last";
            }
            else
            if(AdviceCases){
                if(bot.reason!=(ClearanceRisk?"clearance":"risk") || bot.beforeAdvice==bot.heading || shoot)return;
                type="advice";
            }
            else if(LeadCases){
                if(bot.reason!="keep_lead")return;
                type="lead";
            }
            else if(CrowdCases){
                if(bot.Crowd(cell,4)<2 || bot.Crowd(cell,3)<1 || bot.Crowd(cell,1)>0)return;
                type="crowd";
            }
            else if(DropCases){
                if(bot.reason!="drop_dodge" || bot.dodgeUntil!=time+21)return;
                type="drop";
            }
            else if(cell>=15 && bot.bags[cell-15] && Math.Abs(bot.x-20-20*(cell%15))<=8)type="shaft";
            else if(bot.Crowd(cell,3)>=2)type="group";
            else if(gem>=0 && bot.EnterGem(cell)>=0)type="turn";
            else if(shoot)type="shot";
            else if(bot.Crowd(cell,4)>0 && bot.Crowd(cell,2)==0)type="approach";
            if(type==null)return;
            int when;
            if(!AdviceCases && seen.TryGetValue(type,out when) && time-when<(ApproachCases?150:360))return;
            seen[type]=time;next=time+72;limit--;
            string dst=Path.Combine(bot.folder,type+"-"+time);
            Directory.CreateDirectory(dst);
            Core.Save(Path.Combine(dst,"fork.png"));
            var experiment=new Digger{held=bot.held,w=bot.w,memory=bot.memory};
            Array.Copy(bot.pixels,experiment.pixels,bot.pixels.Length);
            experiment.Read();
            string origin=string.Join(",",time,type,bot.x,bot.y,bot.Points(),bot.remaining,bot.plan.aim,bot.goal,
                bot.moving,bot.heading,shoot?1:0,bot.enemies.Count);
            File.WriteAllText(Path.Combine(dst,"case.csv"),
                "frame,type,x,y,points,gems,aim,goal,motion,direction,fire,enemies"+Environment.NewLine+origin+Environment.NewLine);
            if(ShotControls){bot.ShotStudy(dst);return;}
            using(var data=new StreamWriter(Path.Combine(dst,"features.csv"))){
                data.WriteLine("direction,available,forward,reverse,turn,enemyAhead,enemyLeft,enemyRight,enemyBehind,localDanger,group,bagAbove,bagAhead,gem,tunnel,distance,progress,selected,fire");
                for(int d=0;d<4;d++){
                    data.WriteLine("RULD"[d]+","+string.Join(",",bot.ActionInput(bot.TurnCell(cell,d),d))+","+(bot.heading==d?1:0)+","+(shoot?1:0));
                }
            }
            if(AdviceCases){
                using(var data=new StreamWriter(Path.Combine(dst,"advice.csv"))){
                    data.WriteLine("action,prior,selected,utility");
                    for(int d=0;d<4;d++){
                        double value=RiskEstimate(bot.RiskInput(cell,d));
                        data.WriteLine(string.Join(",","RULD"[d],d==bot.beforeAdvice?1:0,d==bot.heading?1:0,value.ToString("R",System.Globalization.CultureInfo.InvariantCulture)));
                    }
                }
            }
            if(Forecast || CrossCases){
                using(var data=new StreamWriter(Path.Combine(dst,"forecast.csv"))){
                    data.WriteLine("action,staticDistance,projectedDistance");
                    for(int d=0;d<4;d++)data.WriteLine(string.Join(",","RULD"[d],bot.Clearance(d,false),bot.Clearance(d,true)));
                }
                using(var data=new StreamWriter(Path.Combine(dst,"tracks.csv"))){
                    data.WriteLine("x,y,dx6,dy6");
                    for(int j=0;j<bot.enemies.Count;j++)data.WriteLine(string.Join(",",bot.enemies[j]%320,bot.enemies[j]/320,bot.velocityX[j],bot.velocityY[j]));
                }
            }
            if(ContinueCases)File.WriteAllText(Path.Combine(dst,"continuation.txt"),"21");
            experiment.Branches(dst,length,repeats,bot.heading,true,cooldown);
            RestoreInput(bot.held);
        };
    }
    void Branches(string folder,int length,int repeats,int original,bool testShot=false,int cooldown=0){
        int saved=held,points=Points(),count=remaining;
        Core.CaptureDecision();
        using(var log=new StreamWriter(Path.Combine(folder,"branches.csv"))){
            log.WriteLine("repeat,order,action,logged_direction,x15,y15,gain,gems_removed,grave,first_grave,fire");
            int actions=testShot?5:4;
            for(int r=0;r<repeats;r++)for(int i=0;i<actions;i++){
                int option=r%2==0?i:actions-1-i;
                bool fire=option==4;
                int d=fire?original:option;
                RestoreInput(saved);held=saved;
                int readyAt=fire && ContinueCases?w[5]:cooldown;
                bool firing=fire;
                if(ContinueCases){
                    plan=new Plan();heading=d;goal=ignoreBag=-1;retryAfter=missing=blocked=0;
                    seenAt=-100;moving=-1;escapeUntil=0;x=y=-1;
                }
                Hold(keys[d]);
                if(fire)Core.Press(Fire,true);
                int first=-1,gain=0,lo=count,last=-1,ex=-1,ey=-1;
                for(int f=3;f<=length;f+=3){
                    Tick(3);if(firing){Core.Press(Fire,false);firing=false;}
                    Read();
                    if(ContinueCases && f<length){
                        if(x>=0)Track(f);
                        if(f>=21)ContinuePlan(f,ref readyAt,ref firing);
                    }
                    int score=Points();
                    if(score==last && score>=0 && score%25==0)gain=Math.Max(gain,score-points);
                    last=score;
                    if(f==15){ex=x;ey=y;}
                    if(remaining>0 && x>=0)lo=Math.Min(lo,remaining);
                    if(first<0 && Review.Grave(map)>=0)first=f;
                    if(r==0 && (f==15 || f==45 || f==length))
                        Core.Save(Path.Combine(folder,"branch-"+option+"-"+f+".png"));
                }
                log.WriteLine(string.Join(",",r,i,"RULD"[d],d==original?1:0,ex,ey,gain,count-lo,first>=0?1:0,first,fire?1:0));
                log.Flush();
            }
        }
        Hold(0);
    }
}
