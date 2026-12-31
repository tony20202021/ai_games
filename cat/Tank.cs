using System;
using System.IO;
using System.Collections.Generic;

public partial class Cat {

    Motion motion;
    int[] tankPolicy;
    public int CatX {get{return x;}}
    public int CatY {get{return y;}}
    void LoadTank(){
        if(string.IsNullOrEmpty(Policies))return;
        string path=Path.Combine(Policies,"tank.txt");
        if(!File.Exists(path))return;
        var a=Array.ConvertAll(File.ReadAllText(path).Trim().Split(','),int.Parse);
        if(a.Length!=4 || a[0]<1 || a[0]>50 || a[1]<0 || a[1]>900 || a[2]<0 || a[2]>200 || a[3]<0 || a[3]>20)
            throw new InvalidDataException("Invalid tank policy");
        tankPolicy=a;
        LoadMotion();
    }
    static readonly int[] axisX={0,0,0,-1,1,-1,1,-1,1};
    static readonly int[] axisY={0,-1,1,0,0,-1,-1,1,1};
    int Plan(int tx,int ty,int[] a,List<int> danger){
        double cost=double.MaxValue;
        int choice=1;
        // Score all 64 pairs of short commands. Replan after the first six ticks.
        for(int first=1;first<=8;first++)for(int next=1;next<=8;next++){
            double vx=x-lastX,vy=y-lastY,px=x,py=y,score=0;
            int prevX=previousX,prevY=previousY;
            for(int step=0;step<4;step++){
                int k=step<2?first:next;
                vx=motion.Predict(0,vx,prevX,axisX[k]);
                vy=motion.Predict(1,vy,prevY,axisY[k]);
                prevX=axisX[k];prevY=axisY[k];
                px+=vx;py+=vy;
                if(px<4 || px>636 || py>394)score+=40;
                px=Math.Max(4,Math.Min(636,px));py=Math.Max(10,Math.Min(394,py));
                double near=a[2];
                foreach(int point in danger){
                    double dist=Math.Abs(point%640-px)+Math.Abs(point/640-py)*2;
                    if(dist<near)near=dist;
                }
                score+=(a[2]-near)*a[3]*0.5;
                score+=(Math.Abs(tx-px)+Math.Abs(ty-py)*a[0]/10.0)*(step==3?1:0.35);
                if(score>=cost)break;
            }
            if(score<cost){choice=first;cost=score;}
        }
        return choice;
    }
    int lastX,lastY,previousX,previousY;
    int breath,fishInk;
    void LoadMotion(){
        if(string.IsNullOrEmpty(Policies))return;
        string path=Path.Combine(Policies,"motion.txt");
        if(File.Exists(path)){motion=new Motion();motion.Load(path);}
    }
    bool surface;
    public int[] Dive(int t,int[] a){
        if(t==0){surface=false;breath=0;lastX=320;lastY=14;previousX=previousY=0;}
        int[] basic=Swim(t);
        fishInk=0;
        var danger=new List<int>();
        int tx=320,ty=0,best=int.MaxValue;
        for(int j=18;j<400;j+=2)for(int i=0;i<640;i+=2){
            int c=Color(i,j);
            if(c==0xaa00aa && (Math.Abs(i-x)>24 || Math.Abs(j-y)>13)){
                fishInk++;
                int d=Math.Abs(i-x)+Math.Abs(j-y)*a[0]/10;
                if(d<best){best=d;tx=i;ty=j;}
            }else if(c==0xaaaaaa || c==0xffffff ||
                     ((c==0 || c==0xaa) && (Math.Abs(i-x)>26 || Math.Abs(j-y)>16))){
                if(Math.Abs(i-x)<140 && Math.Abs(j-y)<100)danger.Add(j*640+i);
            }
        }
        if(a[1]==0 || x<0)return basic;
        if(y<21){breath=t;surface=false;}
        if(t-breath>=a[1])surface=true;
        if(surface){tx=x;ty=0;}
        if(t==0){lastX=x;lastY=y;previousX=previousY=0;}
        int cost=int.MaxValue,action=1;
        if(motion!=null)action=Plan(tx,ty,a,danger);
        else for(int k=1;k<=8;k++){
            int dx=axisX[k];
            int dy=axisY[k];
            int nx=x+dx*32,ny=y+dy*24;
            int score=Math.Abs(tx-nx)+Math.Abs(ty-ny)*a[0]/10;
            if(nx<6 || nx>634 || ny>394)score+=50;
            int near=int.MaxValue;
            foreach(int point in danger){
                int dist=Math.Abs(point%640-nx)+Math.Abs(point/640-ny)*2;
                near=Math.Min(near,dist);
            }
            if(near<a[2])score+=(a[2]-near)*a[3];
            if(score<cost){cost=score;action=k;}
        }
        lastX=x;lastY=y;
        previousX=axisX[action];
        previousY=axisY[action];
        return directions[action];
    }
    public static void ReplayDive(string local,string folder,string checkpoint,string path){
        var bot=new Cat{folder=folder};
        string[] lines=File.ReadAllLines(path);
        if(lines.Length<2 || lines.Length>1001 || lines[0]!="dx,dy")throw new InvalidDataException("Invalid route");
        Core.Start(local,"CAT.EXE",3000);
        try{
            bot.Step(300);
            Core.LoadPractice(checkpoint);
            bot.Step(6);
            if(bot.Observe(bot.pixels)!="aquarium")throw new InvalidDataException("Expected aquarium");
            bot.Save("start");
            int streak=0;
            using(var log=new StreamWriter(Path.Combine(folder,"replay.csv"))){
                log.WriteLine("t,scene,x,y,action");
                for(int i=1;i<lines.Length+80;i++){
                    string scene=bot.Observe(bot.pixels);
                    if(scene=="aquarium")bot.Swim((i-1)*6);
                    int action=0;
                    if(i<lines.Length){
                        action=-1;
                        for(int k=0;k<9;k++)if(lines[i]==axisX[k]+","+axisY[k])action=k;
                        if(action<0)throw new InvalidDataException("Unknown direction");
                    }
                    log.WriteLine(string.Join(",",(i-1)*6,scene,bot.x,bot.y,action));
                    streak=scene=="tally" || scene=="hearts"?streak+1:0;
                    if(streak>=4){bot.Save("success");Console.WriteLine("Win at tick "+(i-1)*6);return;}
                    if(i%30==0)bot.Save("step-"+(i-1)*6);
                    bot.Step(6,directions[action]);
                }
            }
            bot.Save("end");Console.WriteLine("No confirmed win");
        }finally{Core.Close();}
    }
    public static void TrainTank(string local,string folder,string checkpoint,int rounds,int seed,bool compare){
        var bot=new Cat{folder=folder};
        if(compare){
            bot.LoadTank();
            if(bot.tankPolicy==null)throw new FileNotFoundException("No tank.txt in policies folder");
        }else bot.LoadMotion();
        Core.Start(local,"CAT.EXE",3000);
        try{
            bot.Step(300);
            Core.LoadPractice(checkpoint);
            bot.Step(6);
            if(bot.Observe(bot.pixels)!="aquarium")throw new InvalidDataException("Expected aquarium");
            bot.Save("start");
            var rng=new Random(seed);
            using(var trace=new StreamWriter(Path.Combine(folder,"motion.csv")))
            using(var log=new StreamWriter(Path.Combine(folder,"dives.csv"))){
                trace.WriteLine("trial,t,x,y,dx,dy");
                File.WriteAllText(Path.Combine(folder,"speed.csv"),"trial,frames,emulation_ms,vision_ms,hz"+Environment.NewLine);
                log.AutoFlush=true;
                log.WriteLine("trial,weight,air,radius,penalty,frames,ink,score,win");
                int high=-1;
                bool finish=!compare && Path.GetFileName(checkpoint).StartsWith("last-");
                if(finish)File.WriteAllText(Path.Combine(folder,"prefix.csv"),"trial,action,duration,begin"+Environment.NewLine);
                for(int trial=0;rounds==0 || trial<rounds;trial++){
                    if(File.Exists(Path.Combine(folder,"STOP")))break;
                    int[] a=trial==0?new[]{10,0,0,0}:new[]{rng.Next(6,22),rng.Next(20,61)*6,rng.Next(4,14)*8,rng.Next(1,9)};
                    if(compare)a=trial%2==0?new[]{10,0,0,0}:bot.tankPolicy;
                    int opening=0,delay=0,begin=0;
                    if(finish){
                        opening=trial%9;
                        begin=42+((trial/9)%7)*6;
                        delay=trial==0?0:(trial/63%6+1)*6;
                        File.AppendAllText(Path.Combine(folder,"prefix.csv"),string.Join(",",trial,opening,delay,begin)+Environment.NewLine);
                    }
                    Core.RestoreDecision();
                    bot.Step(6);

                    int t=0,ink=1000,peak=0;
                    var emu=new System.Diagnostics.Stopwatch();
                    var vision=new System.Diagnostics.Stopwatch();
                    for(;t<3000;t+=6){
                        vision.Start();
                        if(bot.Observe(bot.pixels)!="aquarium")break;
                        int[] cmd=bot.Dive(t,a);
                        if(t>=begin && t<begin+delay)cmd=directions[opening];
                        if(bot.x<0 && t>=24)break;
                        vision.Stop();
                        int dx=Array.IndexOf(cmd,Right)>=0?1:Array.IndexOf(cmd,Left)>=0?-1:0;
                        int dy=Array.IndexOf(cmd,Down)>=0?1:Array.IndexOf(cmd,Up)>=0?-1:0;
                        trace.WriteLine(string.Join(",",trial,t,bot.x,bot.y,dx,dy));
                        peak=Math.Max(peak,bot.fishInk);
                        if(t%60==54){
                            if(!compare && bot.x>=0 && peak>=24 && peak<=32 && ink>32 && !Path.GetFileName(checkpoint).StartsWith("last-")){
                                string name="last-"+trial+"-"+t;
                                Core.SavePractice(Path.Combine(folder,name+".gz"));
                                bot.Save(name);
                            }
                            if(peak<ink){
                                ink=peak;
                                if(Math.Max(0,320-ink)*80+3000>high)bot.Save("progress");
                            }
                            peak=0;
                        }
                        emu.Start();bot.Step(6,cmd);emu.Stop();
                    }
                    int win=0,streak=0;
                    if(trial==0)bot.Save("exit");
                    if(t<3000 && (finish || ink<=100)){
                        for(int post=0;post<480;post+=6){
                            string scene=bot.Observe(bot.pixels);
                            if(scene=="street" || scene=="title")break;
                            streak=scene=="tally" || scene=="hearts"?streak+1:0;
                            if(streak>=4){
                                win=1;
                                if(!File.Exists(Path.Combine(folder,"success.png")))bot.Save("success");
                                break;
                            }
                            bot.Step(6);
                        }
                    }
                    trace.Flush();
                    File.AppendAllText(Path.Combine(folder,"speed.csv"),string.Join(",",trial,t,emu.ElapsedMilliseconds,vision.ElapsedMilliseconds,Core.Fps.ToString("F2",System.Globalization.CultureInfo.InvariantCulture))+Environment.NewLine);
                    int score=win==1?50000-t:Math.Max(0,320-ink)*80+t;
                    log.WriteLine(string.Join(",",trial,string.Join(",",a),t,ink,score,win));
                    if(score>high && (win!=0 || ink<1000)){
                        if(finish)File.WriteAllText(Path.Combine(folder,"opening.txt"),opening+","+delay+","+begin+Environment.NewLine);
                        high=score;
                        File.WriteAllText(Path.Combine(folder,"tank.txt"),string.Join(",",a)+Environment.NewLine);
                        File.Copy(Path.Combine(folder,win==1?"success.png":"progress.png"),Path.Combine(folder,"best.png"),true);
                    }
                }
            }
        }finally{Core.Close();}
    }
}
