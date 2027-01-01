using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
public static partial class Goose {
    public static string PracticeMap,SectionPlan,Section,BeyondPlan;
    public static int Attempts=48,Seed=47;
    sealed class Maneuver {
        public int first,start,change,second,brake,release;
        public string mode;
        public bool Early { get {return mode=="finish" && early;} }
        public bool early;
        bool slowing;
        public int pushAt=240,outer=392,hold=100,back=320;
        int surfaced=-1,gotSix=-1;
        public void AtGate(int dt){gotSix=dt;}
        public string Extra(){return string.Join(",",pushAt,outer,hold,back,early?1:0);}
        public void FinishTurn(int dt,int mask,int tube,int x,int v,ref int goal,ref int key){
            if(mask!=63 || pushAt==1800)return;
            if(gotSix<0)gotSix=dt;
            if(surfaced<0 && tube>=36){
                if(dt-gotSix>=pushAt){goal=outer;key=outer<320?276:275;}
                return;
            }
            if(tube>0)return;
            if(surfaced<0 && dt-gotSix<45)return;
            if(surfaced<0)surfaced=dt;
            goal=dt-surfaced<hold?outer:back;
            int stop=x+3*v;
            key=x<0 || Math.Abs(stop-goal)<14?0:stop>goal?276:275;
        }
        public Maneuver(string line){
            string[] c=line.Split(',');
            mode=c[0];first=int.Parse(c[1]);start=int.Parse(c[2]);change=int.Parse(c[3]);
            second=int.Parse(c[4]);brake=int.Parse(c[5]);release=int.Parse(c[6]);
            if(mode=="finish" && c.Length>=20){
                early=c.Length>22 && c[20]=="1";
                pushAt=int.Parse(c[16]);outer=int.Parse(c[17]);hold=int.Parse(c[18]);back=int.Parse(c[19]);
            }
        }
        public override string ToString(){return string.Join(",",mode,first,start,change,second,brake,release);}
        public void Move(int dt,int x,int v,int tube,ref int goal,ref int key){
            bool slow=dt>=brake && dt<release && tube==0;
            if(slow!=slowing){Core.Press(274,slow);slowing=slow;}
            if(tube>0 || dt<start || dt>(mode=="pair"?390:540))return;
            goal=dt<change?first:second;
            int stop=x+3*v;
            key=x<0 || Math.Abs(stop-goal)<14?0:stop>goal?276:275;
        }
        public void Finish(){if(slowing)Core.Press(274,false);slowing=false;}
    }
    sealed class SectionPilot {
        int begin=-1,stock=-1,lastMask=-1;
        Maneuver plan;
        public SectionPilot(string path){plan=new Maneuver(File.ReadLines(path).Skip(1).First());}
        public void Update(int t,int lives,int mask,int x,int v,int tube,ref int goal,ref int key){
            if(begin>=0 && (stock!=lives || (plan.mode=="finish"?t-begin>1800:tube>=36 || t-begin>540))){
                plan.Finish();begin=-1;
            }
            if(begin>=0){
                plan.Move(t-begin,x,v,tube,ref goal,ref key);
                if(plan.mode=="finish")plan.FinishTurn(t-begin,mask,tube,x,v,ref goal,ref key);
            }
            bool ready=Trigger(plan.mode,mask,lives,stock,tube);
            if(plan.Early && mask==23 && t%12==0 && tube==0 && stock==lives && Collected()==31)ready=true;
            if(begin<0 && (plan.mode=="return" || lastMask!=mask || (plan.Early && mask==23)) && ready)begin=t;
            stock=lives;lastMask=mask;
        }
    }
    static bool Trigger(string mode,int mask,int lives,int last,int tube){
        if(tube!=0 || (last<0 && !Unlimited))return false;
        if(mode=="beyond" || mode=="finish")return mask==31 && lives==last;
        if(mode=="link")return mask==23 && lives==last;
        return mode=="pair"?mask==5 && lives==last && lives<3:mask==15 && lives<last;
    }
    static int Anchor(string[] map,string[] names,int pass=1){
        foreach(var name in names){
            var xs=(from line in map where line.StartsWith("2,retry,"+pass+",")
                    from m in line.Split(',')[6].Split(' ')
                    where m.StartsWith(name,StringComparison.Ordinal) && m.Contains(":")
                    select int.Parse(m.Split(':')[0].Substring(name.Length).TrimEnd('~'))).ToList();
            if(xs.Count>0)return xs.GroupBy(x=>x).OrderByDescending(g=>g.Count()).First().Key;
        }
        throw new InvalidDataException("Missing anchor "+names[0]);
    }
    static int BridgeCenter(string[] map){
        var roads=map.Where(l=>l.StartsWith("2,retry,0,")).Select(l=>l.Split(',')[5])
            .Where(s=>s.Count(c=>c=='#')>=6 && s.Contains("..")).ToArray();
        if(roads.Length==0)throw new InvalidDataException("Missing bridge");
        var common=roads.GroupBy(s=>s).OrderByDescending(g=>g.Count()).First().Key;
        return 104+24*(common.IndexOf('.')+common.LastIndexOf('.'));
    }
    static void Explore(string dir,int t0,int prev,int held,bool gas,int mask,int lives,Resources resource,Route route){
        var map=File.ReadAllLines(PracticeMap);
        bool pair=Section=="pair",finish=Section=="finish",beyond=Section=="beyond" || finish;
        int left=pair?Anchor(map,new[]{"+G","g"}):beyond?200:BridgeCenter(map);
        int right=pair?Anchor(map,new[]{"+P"}):beyond?392:left;
        if(beyond){
            var road=map.Where(l=>l.StartsWith("2,retry,2,")).Select(l=>l.Split(','))
                .Where(c=>int.Parse(c[3])>=640 && int.Parse(c[4])>=2)
                .Select(c=>c[5]).FirstOrDefault(s=>s.StartsWith("#") && s.EndsWith("#") &&
                    s.IndexOf('.')>=0 && s.LastIndexOf('.')-s.IndexOf('.')>=3 &&
                    s.Substring(s.IndexOf('.'),s.LastIndexOf('.')-s.IndexOf('.')).Contains("#"));
            if(road!=null){left=104+48*road.IndexOf('.');right=104+48*road.LastIndexOf('.');}
        }
        var random=new Random(Seed);
        Core.CaptureDecision();
        Core.Save(Path.Combine(dir,"decision.png"));
        using(var log=new StreamWriter(Path.Combine(dir,"search.csv"))){
            string head="mode,first,start,change,second,brake,release,trial,frame,initial,reserve,mask,elapsed,shield,tunnel,score";
            if(finish)head+=",pushAt,outer,hold,back,early,sixAt,exitAt,reused";
            int gateAt=-1,pickupAt=-1,gateTube=0,gateGap=0,gateShield=0;
            string prefix=null;
            log.WriteLine(head);
            int best=-1;
            for(int i=0;i<Attempts;i++){
                Core.RestoreDecision();
                var pilot=resource.Fork();var path=route.Clone();
                int start=pair?3*random.Next(1,32):3;
                int change=pair?3*random.Next(40,109):3*random.Next(93,126);
                int a=pair?left+4*random.Next(-5,6):left+4*random.Next(12,46);
                int b=pair?right+4*random.Next(-5,6):right+4*random.Next(-3,4);
                int brake=pair?3*random.Next(1,51):0;
                int release=pair && i%4!=0?brake+3*random.Next(10,65):0;
                if(beyond){
                    a=(i%2==0?left:right)+4*random.Next(-6,7);
                    start=3;change=random.Next(5,34)*3;
                    b=left+4*random.Next(0,(right-left)/4+1);
                }
                if(i==0){start=600;release=0;}
                if(i==1 && pair){start=3;change=180;a=left;b=right;brake=60;release=225;}
                if(finish){
                    a=440;start=3;change=24;b=328;
                    if(i%3==2){a+=4*random.Next(-5,6);change+=3*random.Next(-3,4);b+=4*random.Next(-4,5);}
                    if(i%3==1){change=3*random.Next(6,13);b=320+4*random.Next(-4,7);}
                    if(i>0 && i%4==0){brake=3;release=3*random.Next(4,24);}
                }
                bool early=finish && mask==23;
                if(early){
                    start=i==0?27:3*random.Next(1,10);
                    change+=start-3;
                    if(release>0){brake+=start-3;release+=start-3;}
                }
                if(early && i==1){a=440;start=18;change=39;b=328;}
                if(early && i==2){a=432;start=15;change=36;b=328;}
                bool reused=gateAt>=0;
                var plan=new Maneuver(prefix ?? string.Join(",",Section,a,start,change,b,brake,release));
                start=plan.start;
                plan.early=early;
                int sixAt=-1,exitAt=-1;
                if(finish){
                    plan.pushAt=i==0?1800:i==1?156:3*random.Next(45,102);
                    plan.outer=i%4==3?232:392+4*random.Next(-6,7);
                    plan.hold=3*random.Next(9,48);plan.back=320+8*random.Next(-5,6);
                    if(i==1){plan.outer=388;plan.hold=63;plan.back=320;}
                }
                int last=prev,steer=held,tube=0,gap=0,seen=mask,reps=0,confirmed=mask,shield=0,dt=0;
                bool fast=gas;
                if(early){seen=31;reps=1;}
                int horizon=finish?1800:pair?390:600;
                if(reused){
                    plan.AtGate(pickupAt);sixAt=pickupAt;tube=gateTube;gap=gateGap;shield=gateShield;
                    seen=confirmed=63;reps=3;
                }
                for(dt=reused?gateAt+3:3;dt<=horizon;dt+=3){
                    Core.Tick(3);Core.Copy(frame);
                    int t=t0+dt;
                    if(t%12==0 && Color(62,14)!=0xffffff && lives==0)break;
                    if(t%12==0 && Color(62,14)==0xffffff){
                        if(Lives()!=lives)break;
                        int m=Collected();
                        reps=m==seen?reps+1:1;seen=m;
                        if(reps>=3 && (m&mask)==mask)confirmed=m;
                        shield=Count(130,386,108,12,0x5555ff);
                    }
                    tube=Grid(tube,ref gap);
                    if(finish){
                        if(confirmed==63 && sixAt<0)sixAt=dt;
                        if(sixAt>=0 && tube==0 && dt-sixAt>45 && exitAt<0)exitAt=dt;
                        if((sixAt<0 && dt>=360) || (exitAt>=0 && tube>=60))break;
                    }else if(tube>=60 || (beyond && confirmed==63))break;
                    bool speed=path.Accelerate(t);
                    if(speed!=fast){Core.Press(273,speed);fast=speed;}
                    int x=Ship(last),v=x<0?0:Math.Max(-18,Math.Min(18,x-last));
                    if(x>=0)last=x;
                    int goal=320,key=0;
                    path.Observe(t,tube);
                    pilot.Update(t,x,v,tube,confirmed,ref goal,ref key,2);
                    path.Steer(t,tube,x,v,ref goal,ref key,gap);
                    if(early && dt<start && tube==0){
                        goal=268;int stop=x+3*v;
                        key=x<0 || Math.Abs(stop-goal)<14?0:stop>goal?276:275;
                    }
                    plan.Move(dt,x,v,tube,ref goal,ref key);
                    if(finish && i>0)plan.FinishTurn(dt,confirmed,tube,x,v,ref goal,ref key);
                    if(key!=steer){
                        if(steer!=0)Core.Press(steer,false);
                        if(key!=0)Core.Press(key,true);
                        steer=key;
                    }
                    if(finish && gateAt<0 && confirmed==63 && tube>=36){
                        // Continue all remaining branches from the same tunnel entry.
                        Core.CaptureDecision();
                        gateAt=dt;pickupAt=sixAt;gateTube=tube;gateGap=gap;gateShield=shield;
                        prev=last;held=steer;gas=fast;resource=pilot.Fork();route=path.Clone();
                        prefix=plan.ToString();
                        Diagnostic(Path.Combine(dir,"gate.png"));
                    }
                }
                int score=100000*Bits(confirmed)+(pair && (confirmed&16)!=0?5000:0)+(tube>=60?10000:0)+Math.Min(dt,horizon)+shield;
                if(finish)score=(sixAt>=0?1000000:0)+(exitAt>=0?100000+Math.Min(dt,horizon)-exitAt:0)+(exitAt>=0 && tube>=60?10000:0)+shield;
                string row=string.Join(",",plan,i,t0,mask,lives,confirmed,Math.Min(dt,horizon),shield,tube,score);
                if(finish)row+=","+plan.Extra()+","+sixAt+","+exitAt+","+(reused?1:0);
                log.WriteLine(row);log.Flush();
                if(score>best){
                    best=score;
                    File.WriteAllLines(Path.Combine(dir,"winner.csv"),new[]{head,row});
                    Core.Save(Path.Combine(dir,"winner.png"));
                }
            }
        }
    }
    public static string LinkPlan;
    sealed class Link {
        readonly int fuel,blue,delay,duration;
        int begin=-1;
        bool entered,done;
        int exitAt=-1,hold,outside;
        public Link(int a,int b,int wait,int ticks,int span,int side){
            fuel=a;blue=b;delay=wait;duration=ticks;hold=span;outside=side;
        }
        public Link(string line){
            string[] c=line.Split(',');
            fuel=int.Parse(c[0]);blue=int.Parse(c[1]);delay=int.Parse(c[2]);duration=int.Parse(c[3]);
            if(c.Length>=14){hold=int.Parse(c[12]);outside=int.Parse(c[13]);}
        }
        public bool Boost(int t){return begin>=0 && t-begin>=delay && t-begin<delay+duration;}
        public void Update(int t,int mask,int lives,int x,int v,int tube,ref int goal,ref int key){
            if(done)return;
            if(begin<0 && mask==23){begin=t;reserve=lives;}
            if(begin<0)return;
            if(lives!=reserve || mask!=23 || t-begin>1500){begin=-1;done=true;return;}
            if(tube>=36)entered=true;
            if(tube>0 || begin==t)return;
            if(entered && exitAt<0)exitAt=t;
            goal=!entered?fuel:t-exitAt<hold?outside:blue;
            int stop=x+3*v;
            key=x<0 || Math.Abs(stop-goal)<14?0:stop>goal?276:275;
        }
        int reserve;
    }
    static void ExploreLink(string dir,int t0,int prev,int held,bool gas,int lives,Resources resource,Route route){
        var map=File.ReadAllLines(PracticeMap);
        int fuel=Anchor(map,new[]{"F"});
        int blue=Anchor(map,new[]{"+B"},2);
        var random=new Random(Seed);
        Core.CaptureDecision();
        Core.Save(Path.Combine(dir,"decision.png"));
        using(var log=new StreamWriter(Path.Combine(dir,"search.csv"))){
            string head="fuel,blue,delay,duration,trial,frame,reserve,mask,elapsed,shield,exit,score,hold,outside";
            log.WriteLine(head);
            int best=-1;
            for(int i=0;i<Attempts;i++){
                Core.RestoreDecision();
                var pilot=resource.Fork();var path=route.Clone();
                int a=fuel-4*random.Next(0,10),b=blue+4*random.Next(-10,6);
                int delay=3*random.Next(1,30),duration=3*random.Next(40,251);
                if(i==0){a=432;b=268;duration=0;}
                if(i==1){a=fuel-24;b=blue-24;delay=3;duration=600;}

                int hold=i<2?0:3*random.Next(10,33);
                int outside=i%3==0?208:416;
                if(i==2){a=452;b=268;delay=18;duration=147;hold=0;}
                if(i==3){a=440;b=284;delay=3;duration=690;hold=66;}
                var link=new Link(a,b,delay,duration,hold,outside);
                int last=prev,steer=held,tube=0,gap=0,seen=23,reps=0,confirmed=23,shield=0,dt=0,goal=0,key=0,exit=0;
                bool fast=gas;
                link.Update(t0,23,lives,last,0,0,ref goal,ref key);
                for(dt=3;dt<=1500;dt+=3){
                    Core.Tick(3);Core.Copy(frame);
                    int t=t0+dt;
                    if(t%12==0 && Color(62,14)!=0xffffff && lives==0)break;
                    if(t%12==0 && Color(62,14)==0xffffff){
                        if(Lives()!=lives)break;
                        int m=Collected();
                        reps=m==seen?reps+1:1;seen=m;
                        if(reps>=3 && (m&23)==23)confirmed=m;
                        shield=Count(130,386,108,12,0x5555ff);
                        if(confirmed==31)break;
                    }
                    int prior=tube;
                    tube=Grid(tube,ref gap);
                    if(prior>=36 && tube==0)exit=dt;
                    bool speed=path.Accelerate(t) || link.Boost(t);
                    if(speed!=fast){Core.Press(273,speed);fast=speed;}
                    int x=Ship(last),v=x<0?0:Math.Max(-18,Math.Min(18,x-last));
                    if(x>=0)last=x;
                    goal=320;key=0;
                    path.Observe(t,tube);
                    pilot.Update(t,x,v,tube,confirmed,ref goal,ref key,2);
                    path.Steer(t,tube,x,v,ref goal,ref key,gap);
                    link.Update(t,confirmed,lives,x,v,tube,ref goal,ref key);
                    if(key!=steer){
                        if(steer!=0)Core.Press(steer,false);
                        if(key!=0)Core.Press(key,true);
                        steer=key;
                    }
                }
                int score=(confirmed==31?1000000:0)+(exit>0?10000:0)+shield*10+(confirmed==31?1500-dt:Math.Min(1500,dt));
                string row=string.Join(",",a,b,delay,duration,i,t0,lives,confirmed,Math.Min(dt,1500),shield,exit,score,hold,outside);
                log.WriteLine(row);log.Flush();
                if(score>best){
                    best=score;
                    File.WriteAllLines(Path.Combine(dir,"winner.csv"),new[]{head,row});
                    Core.Save(Path.Combine(dir,"winner.png"));
                }
            }
        }
    }
}
