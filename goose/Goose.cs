using System;
using System.IO;

public static partial class Goose {
    static int[] frame = new int[640*400];
    static int Color(int x,int y){return frame[y*640+x]&0xffffff;}
    // Bright blue hull with a light cyan cockpit immediately above it.
    static int Ship(int previous){
        int best=0, center=-1;
        for(int x=84;x<=556;x+=4){
            int matches=0;
            for(int y=180;y<=316;y+=2){
                if(Color(x,y)==0x5555ff && Color(x,y-8)==0x55ffff &&
                   (!Manage || (Count(x-10,y-18,22,14,0x55ffff)>=24 &&
                    Count(x-14,y-6,30,14,0x5555ff)>=12)))matches++;
            }
            int score=matches*20-Math.Min(Map!=null?35:640,Math.Abs(x-previous));
            if(matches>=2 && score>best){best=score;center=x;}
        }
        return center;
    }
    // A broad yellow patch distinguishes the collectible from bullets.
    static int Yellow(){
        for(int y=230;y>=24;y-=4)
            for(int x=80;x<=560;x+=4){
                if(Color(x,y)!=0xffff55)continue;
                int n=0;
                for(int dy=-6;dy<=6;dy+=2)
                    for(int dx=-10;dx<=10;dx+=2)
                        if(Color(x+dx,y+dy)==0xffff55)n++;
                if(n>=52)return x+4;
            }
        return -1;
    }
    // Each collected icon is replaced by a dark blue outline.
    static readonly int[] ink={0xffff55,0xff55ff,0xff5555,0x5555ff,0x55ff55,0x55ffff};
    static int Collected(){
        int mask=0;
        for(int i=0;i<6;i++){
            int n=0;
            for(int y=354+16*(i/2);y<366+16*(i/2);y+=2)
                for(int x=34+48*(i%2);x<60+48*(i%2);x+=2)
                    if(Color(x,y)==0x0000aa)n++;
            // The blue gem itself has a dark blue shadow.
            if(n>=10 && (i!=3 || Count(82,370,26,12,ink[i])<10))mask|=1<<i;
        }
        return mask;
    }
    static int Count(int x,int y,int w,int h,int color){
        int n=0;
        for(int j=y;j<y+h;j+=2)for(int i=x;i<x+w;i+=2)
            if(Color(i,j)==color)n++;
        return n;
    }
    // The viewer may have a diagnostic PNG open when another run ends.
    static void Diagnostic(string path){
        try{Core.Save(path);}
        catch(System.Runtime.InteropServices.ExternalException e){Console.Error.WriteLine("Screenshot skipped: "+e.Message);}
    }
    // Compare the playfield, excluding HUD and score. Allow the entrance to scroll between samples.
    public static bool SameEntrance(int[] first,int[] next){
        if(first==null)return false;
        for(int dy=-24;dy<=24;dy+=2){
            int matches=0;
            for(int y=48;y<300;y+=8)
                for(int x=80;x<560;x+=14)
                    if(first[y*640+x]==next[(y+dy)*640+x])matches++;
            if(matches>=1064)return true; // 95% of 1120
        }
        return false;
    }
    public static bool Unlimited,FreezeFuel;
    static int resets;
    static bool depleted;
    // The reserve icons never change in practice. Detect a new ship by the simultaneous HUD refill.
    static void CheckRefill(int t,int stage,int mask,StreamWriter trace){
        int fuel=Count(130,354,108,12,0xff5555),ammo=Count(130,370,108,12,0x55ff55);
        int shield=Count(130,386,108,12,0x5555ff);
        int stock=0;
        for(int i=0;i<6;i++)if(Count(402+32*i,354,30,24,0xffffff)>15)stock++;
        if((fuel<80 || FreezeFuel) && (ammo<103 || shield<120 || stock<6))depleted=true;
        if(depleted && fuel==84 && ammo==106 && shield==131 && stock==6){
            depleted=false;resets++;
            if(trace!=null){trace.WriteLine(string.Join(",",t,stage,mask,resets,Lives()));trace.Flush();}
        }
    }
    static int LifeIndex(){return Unlimited?3-resets:Lives();}
    static int Lives(){
        int n=0;
        for(int x=258;x<=354;x+=48)if(Count(x,354,30,26,0xffffff)>5)n++;
        return n;
    }
    static int Gem(int mask,out int kind){
        kind=-1;
        for(int y=204;y>=30;y-=4)for(int x=82;x<=558;x+=4){
            int c=Color(x,y);
            if(c==0xffffff && Color(x+2,y)==c){
                for(int k=0;k<6;k++){
                    if((mask&(1<<k))!=0)continue;
                    int a=ink[k];
                    int cx=x;
                    int n=Count(cx-14,y-10,30,22,a);
                    if(n<(k==0?62:42))continue;
                    if((k==3 || k==5) && (Count(cx-22,y-18,46,38,a)-n>28 || Count(cx-20,y-16,42,34,0xffffff)>23))continue;
                    if(Count(cx-14,y-10,30,22,0xffffff)<5)continue;
                    kind=k;return cx;
                }
            }
        }
        return -1;
    }
    static int Bits(int mask){int n=0;while(mask>0){n+=mask&1;mask>>=1;}return n;}
    public static bool Study;
    static void StudyExit(string dir){
        using(var file=new StreamWriter(Path.Combine(dir,"branches.csv"))){
            file.WriteLine("start,direction,speed,missile,mask,lives,x");
            Core.Press(32,false);Core.Press(273,false);
            Core.Snapshot();
            foreach(int start in new[]{0,24,48,66,78})
            foreach(int direction in new[]{276,0,275})
            foreach(int speed in new[]{274,0,273})
            foreach(int missile in new[]{0,109}){
                Core.Restore();
                Core.Press(32,true);
                if(speed!=0)Core.Press(speed,true);
                Core.Tick(start);
                if(direction!=0)Core.Press(direction,true);
                if(missile!=0){Core.Tap(missile,6);Core.Tick(6);Core.Tap(missile,6);Core.Tick(15);}
                else Core.Tick(33);
                if(direction!=0)Core.Press(direction,false);
                Core.Tick(180-start-33);
                Core.Copy(frame);
                int m=Collected(),l=Lives();
                file.WriteLine("{0},{1},{2},{3},{4},{5},{6}",start,direction,speed,missile,m,l,Ship(320));
                file.Flush();
                if(l>=3 || Bits(m)>2)Core.Save(Path.Combine(dir,start+"-"+direction+"-"+speed+"-"+missile+".png"));
            }
        }
    }
    public static string Policy="220,420,220,420,220,420,420,3,80";
    public static int Delay;
    public static int TraceAt;
    public static bool SaveLevels,UntilLoss;
    public static string LoadSecond;
    public static bool Legacy, Quiet, Supply;
    public static int Boost, Sprint;

    public static void Run(string root,string dir,int frames,bool watch,bool straight){
        Core.Start(root,"GOOSE.EXE",3000);
        try{
            Core.Tick(150+Delay);
            int[] p=Array.ConvertAll(Policy.Split(','),int.Parse);
            if(p.Length!=9)throw new ArgumentException("Expected 9 policy parameters");
            int mask=0,lives=3,best=0,first=frames,kind=-1,candidate=0,repeat=0;
            if(LoadSecond!=null){
                // DOSBox needs the game and level assets resident before restoring an in-game state.
                Core.Tap(32,12);Core.Tick(480);
                Core.LoadPractice(LoadSecond);
            }
            Core.Press(32,true);
            using(var window=watch?new FrameWindow("Star Goose - pilot"):null)
            using(var teacher=Labels && !watch?new Teacher(dir):null)
            using(var resetsLog=Unlimited && !watch?new StreamWriter(Path.Combine(dir,"respawns.csv")):null)
            using(var hud=watch || !Manage?null:new StreamWriter(Path.Combine(dir,"hud.csv")))
            using(var log=watch?null:new StreamWriter(Path.Combine(dir,"pilot.csv"))){
                if(log!=null)log.WriteLine("frame,x,goal,steer,mask,lives,kind,stage");
                resets=0;depleted=false;
                if(resetsLog!=null)resetsLog.WriteLine("frame,stage,mask,respawns,reserves");
                var resource=new Resources(hud);
                var sectionPilot=SectionPlan==null?null:new SectionPilot(SectionPlan);
                var beyond=BeyondPlan==null?null:new SectionPilot(BeyondPlan);
                int priorLives=-1;
                int[] entrance=null;
                var link=LinkPlan==null?null:new Link(File.ReadAllLines(LinkPlan)[1]);
                var chart=Chart && !watch?new Cartographer():null;
                int stage=LoadSecond==null?1:2,connector=0,saved=stage;
                var route=new Route(stage);
                var surveyed=new System.Collections.Generic.HashSet<string>();
                int lostGrid=0,tube=0,exited=0,entries=0;bool rocket=false,gas=false;
                int prev=320,goal=320,until=0,steer=0;
                for(int t=0;watch || t<frames;t++){
                    Core.Run();
                    if(watch || t%3==0)Core.Copy(frame);
                    if(watch && !window.Present(frame))break;
                    if((LoadSecond==null && t<120) || t%3!=0)continue;
                    if(Bridge && t==840){TryBridge(dir,prev,steer,resource);return;}
                    if(Study && t==1098){StudyExit(dir);return;}
                    if(Supply || Manage){
                        bool inside=Count(110,90,420,150,0x000000)>(Manage && tube>=36?6800:12000);
                        if(Manage){
                            int lines=Count(64,20,508,200,0x00aa00)+Count(64,20,508,200,0x0000aa)+Count(64,20,508,200,0xaa0000);
                            inside=lines>450 && Count(64,20,508,200,0x000000)>13000;
                            lostGrid=inside?0:lostGrid+3;
                            if(tube>=36 && lostGrid<=18)inside=true;
                        }
                        if(inside){
                            if(tube==45)entries++;
                            tube+=3;
                        }else if(tube>0){if(tube>=48)exited=t;tube=0;}
                        bool shoot=(tube>=150 && tube<162) || (tube>=186 && tube<198);
                        if(!Manage && rocket!=shoot){Core.Press(110,shoot);rocket=shoot;}
                        bool fast=(exited>0 && t-exited<Boost && !inside) || (Sprint>0 && t<Sprint) || route.Accelerate(t) || (link!=null && link.Boost(t));
                        if(gas!=fast){Core.Press(273,fast);gas=fast;}
                    }
                    int x=Ship(prev);
                    int delta=x<0?0:Math.Max(-18,Math.Min(18,x-prev));
                    if(x>=0)prev=x;
                    int yellow=Legacy?Yellow():-1;
                    if(t%12==0 && Color(62,14)==0xffffff){
                        int observed=Collected();
                        if(LoadSecond!=null && entrance==null)entrance=(int[])frame.Clone();
                        // A fresh fleet after the final ship is a restart, even if a supply tunnel looked like a connector.
                        if(!Unlimited && lives==0 && Lives()==3 && observed==0 && mask!=0 && !watch)break;
                        if(mask==63 && Count(64,20,508,200,0x000000)>13000 && Count(64,20,508,200,0x00aaaa)>450)connector++;
                        repeat=observed==candidate?repeat+1:1;
                        candidate=observed;
                        if(repeat>=3 && observed==0 && mask==63 && connector>=3 && Count(34,354,26,12,0xffff55)>20){
                            if(SameEntrance(entrance,frame)){
                                if(!watch)break;
                                connector=0;continue;
                            }
                            entrance=(int[])frame.Clone();
                            stage++;mask=0;best=0;first=frames;entries=0;connector=0;exited=0;until=0;
                            route=new Route(stage);
                            if(!watch)Diagnostic(Path.Combine(dir,"level"+stage+".png"));
                        }
                        if(repeat>=3 && Bits(observed)>=Bits(mask)){
                            if(stage==2 && observed==63 && mask!=63 && !watch)Diagnostic(Path.Combine(dir,"six.png"));
                            if(Bits(observed)>best){best=Bits(observed);first=t;until=0;}
                            mask=observed;
                        }
                        lives=Math.Min(lives,Lives());
                        if(Unlimited)CheckRefill(t,stage,mask,resetsLog);
                    }
                    if(teacher!=null){
                        if(teacher.recorder!=null && t%6==0)teacher.recorder.Capture();
                        bool trace=TraceAt>0 && t>=TraceAt-120 && t<=TraceAt+60;
                        if(trace || t%(TraceLoss?6:36)==0)teacher.Sample(t,stage,mask,x,tube);
                        if(trace)Diagnostic(Path.Combine(dir,"trace"+t+".png"));
                    }
                    if(chart!=null)chart.Sample(t,stage,Unlimited?LifeIndex():lives,tube,x,mask);
                    if(SaveLevels && stage>saved && steer==0 && !gas && resource.Idle){
                        string checkpoint=Path.Combine(dir,"level"+stage+".gz");
                        Core.SavePractice(checkpoint);
                        if(Unlimited){
                            using(var sha=System.Security.Cryptography.SHA256.Create())
                            using(var stream=File.OpenRead(checkpoint))
                                File.WriteAllText(checkpoint+".unlimited",BitConverter.ToString(sha.ComputeHash(stream)).Replace("-",""));
                        }
                        saved=stage;
                    }
                    if(Legacy || straight){
                        if(!straight && yellow>=0){goal=yellow;until=t+90;}
                        if(t>=until)goal=320;
                    }else{
                        if(t%6==0 && Count(80,40,480,156,0x000000)<16000){
                            int gem=Gem(mask,out kind);
                            if(gem>=0){goal=gem;until=t+p[8];}
                        }
                        if(t>=until)goal=p[best];
                    }
                    // Allow for lateral inertia after releasing a direction.
                    if(Supply || Manage){
                        if(tube>=48 || (best==2 && entries<2))goal=320;
                        if(exited>0 && t-exited<120 && entries>=2)goal=p[2];
                        if(tube>=48)until=0;
                        if(Manage && exited>0 && t-exited<630 && (entries==1 || exited-first<900))goal=320;
                    }
                    int predicted=x+delta*(Legacy?3:p[7]);
                    int key=(Supply && tube>=48) || x<0 || Math.Abs(goal-predicted)<15?0:(goal<predicted?276:275);
                    if(Manage){
                        if(Survey || Map!=null){
                            string area=route.Observe(t,tube);
                            if(area!=null && area!="unknown" && Survey && surveyed.Add(area))
                                Compare(dir,area,t,prev,steer,mask,resource,route);
                        }
                        resource.Update(t,x,delta,tube,mask,ref goal,ref key,stage);
                        route.Steer(t,tube,x,delta,ref goal,ref key,lostGrid);
                        if(chart!=null && Guide!=null)chart.Navigate(x,delta,tube,mask,ref goal,ref key);
                        if(stage==2 && sectionPilot!=null)sectionPilot.Update(t,Unlimited?LifeIndex():lives,mask,x,delta,tube,ref goal,ref key);
                        if(stage==2 && link!=null)link.Update(t,mask,Unlimited?LifeIndex():lives,x,delta,tube,ref goal,ref key);
                        if(stage==2 && beyond!=null)beyond.Update(t,Unlimited?LifeIndex():lives,mask,x,delta,tube,ref goal,ref key);
                    }
                    if(key!=steer){
                        if(steer!=0)Core.Press(steer,false);
                        if(key!=0)Core.Press(key,true);
                        steer=key;
                    }
                    bool earlySix=Section=="finish" && mask==23 && tube==0 && t%12==0 && lives==priorLives && Collected()==31;
                    if(stage==2 && Section!=null && (earlySix || Trigger(Section,mask,lives,priorLives,tube))){
                        if(Section=="link")ExploreLink(dir,t,prev,steer,gas,lives,resource,route);
                        else Explore(dir,t,prev,steer,gas,mask,lives,resource,route);
                        return;
                    }
                    priorLives=lives;
                    if(log!=null){
                        log.WriteLine("{0},{1},{2},{3},{4},{5},{6},{7}",t,x,goal,key,mask,lives,kind,stage);
                        if(UntilLoss && lives<3)break;
                        if(!Quiet && (t%150==0 || (stage==2 && (mask&7)==7 && tube==0 && t%30==0) || (LoadSecond!=null && t>=840 && t<=1230 && t%15==0) || (Map!=null && t>5340 && t<5860 && t%30==0)))Core.Save(Path.Combine(dir,"step"+t+".png"));
                    }
                }
                if(!watch){
                    if(chart!=null){
                        try{chart.Save(dir);}
                        catch(IOException err){Console.Error.WriteLine("Map write failed: "+err.Message);}
                    }
                    Diagnostic(Path.Combine(dir,"end.png"));
                    File.WriteAllText(Path.Combine(dir,"result.csv"),"gems,mask,lives,first,stage,total\n"+best+","+mask+","+lives+","+first+","+stage+","+((stage-1)*6+best)+"\n");
                }
            }
        }finally{Core.Close();}
    }
}
