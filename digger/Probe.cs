using System;
using System.IO;
using System.Collections.Generic;

public partial class Digger {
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
    public static bool DropCases,CrowdCases,LeadCases,AdviceCases;
    public static void Collect(int limit,int length,int repeats){
        int next=0;
        var seen=new Dictionary<string,int>();
        Examine=delegate(Digger bot,int time,bool shoot,int cooldown){
            if(time<next || limit<=0 || bot.Points()<0)return;
            int cell=Col(bot.x)+15*Row(bot.y);
            int gem=bot.plan.aim==Aim.Emerald?bot.plan.target:-1;
            string type=null;
            if(AdviceCases){
                if(bot.reason!="risk" || bot.beforeAdvice==bot.heading || shoot)return;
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
            if(!AdviceCases && seen.TryGetValue(type,out when) && time-when<360)return;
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
            using(var data=new StreamWriter(Path.Combine(dst,"features.csv"))){
                data.WriteLine("direction,available,forward,reverse,turn,enemyAhead,enemyLeft,enemyRight,enemyBehind,localDanger,group,bagAbove,bagAhead,gem,tunnel,distance,progress,selected,fire");
                for(int d=0;d<4;d++){
                    data.WriteLine("RULD"[d]+","+string.Join(",",bot.ActionInput(cell,d))+","+(bot.heading==d?1:0)+","+(shoot?1:0));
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
            if(Forecast){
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
            Core.RestoreDecision();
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
                Core.RestoreDecision();held=saved;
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
