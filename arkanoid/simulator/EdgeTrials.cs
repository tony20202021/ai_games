using System;
using System.IO;
using System.Globalization;

public static partial class EdgeTrials {
    // Tentative wall labels for the outer ring seen on round 26.
    static string Ring(bool mirror){
        var rows=new[]{"00000000000","00000000000","00000000000","00000000000",
            "00211120000","02000002000","20011100200","20111110200",
            "20111110200","20011100200","02000002000","00222220000",
            "00000000000","00000000000","00000000000"};
        if(mirror)for(int i=0;i<rows.Length;i++){
            char[] row=rows[i].ToCharArray();Array.Reverse(row);rows[i]=new string(row);
        }
        return string.Join("",rows);
    }
    static PracticeWorld Load(string line,bool mirror){
        var a=Array.ConvertAll(line.Split(','),int.Parse);
        double speed=Math.Min(760,Math.Max(400,a[4]));
        // Short-window velocity estimates are noisy. Use the measured steep bounce category.
        return new PracticeWorld(Ring(mirror),mirror?512-a[1]:a[1],a[2],
            (mirror?1:-1)*speed/4,speed,mirror?512-a[5]:a[5],false);
    }
    static int Play(PracticeWorld start,Policy policy,ShotPolicy normal,ShotPolicy shot,int force,
                    StreamWriter log,string phase,int id,bool mirror,int fps){
        var world=start.Reset();
        var t=new Tracker{Practice=true};
        normal.BeginTrial(-1);shot.BeginTrial(force);
        bool done=false,escaped=false;
        int offset=99;
        for(int frame=0;frame<fps*5 && !world.Miss && world.Remaining>0;frame++){
            int ms=frame*1000/fps;
            world.Render(t.FramePixels);t.Analyze(ms);
            int action=policy.Choose(t.X,t.Y,t.VX,t.VY,t.Paddle);
            var active=done?normal:shot;
            active.Observe(ms,1,0,t.Y,false);
            if(frame>0){
                action=active.Steer(ms,action,t.X,t.Y,t.VX,t.VY,t.Paddle,t.Width,t.Target,t.Layout,true);
                if(!done && shot.Decisions>0)offset=shot.Offset;
            }
            world.Advance(t.Assist(action),1.0/fps);
            if(world.Hits>0)done=true;
            if(done && (mirror?512-world.X:world.X)>145)escaped=true;
        }
        if(shot.Decisions==0)throw new Exception("No first contact "+id);
        int score=(escaped?3:0)+world.Removed*4-(world.Miss?12:0);
        log.WriteLine(string.Join(",",phase,id,mirror?1:0,fps,shot.FirstTarget,offset,
            escaped?1:0,world.Removed,world.Miss?1:0,score));
        return score;
    }
    public static void Run(string root,string folder,string input){
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        string[] lines=File.ReadAllLines(input);
        string file=Path.Combine(root,"results","curriculum","candidate.bin");
        var policy=new Policy();policy.Load(Path.Combine(root,"rl.bin"));
        var normal=new ShotPolicy(file,false,1);
        var baseline=new ShotPolicy(file,false,1);
        string path=Path.Combine(folder,"edge.bin");
        File.WriteAllBytes(path,new byte[new FileInfo(file).Length]);
        var model=new ShotPolicy(path,false,1);
        using(var log=new StreamWriter(Path.Combine(folder,"trials.csv"))){
            log.WriteLine("phase,id,mirror,fps,target,offset,escaped,removed,miss,score");
            for(int id=0;id<lines.Length;id++){
                bool mirror=id%2==1;
                var w=Load(lines[id],mirror);
                if(id<lines.Length*2/3){
                    double[] rewards=new double[5];
                    for(int i=0;i<5;i++)
                        rewards[i]=Play(w,policy,normal,model,i,log,"train",id,mirror,35);
                    model.Compare(w.Map,model.FirstTarget,model.FirstVX,rewards);
                }else{
                    foreach(int fps in new[]{35,30}){
                        Play(w,policy,normal,baseline,-1,log,"baseline",id,mirror,fps);
                        Play(w,policy,normal,model,-1,log,"candidate",id,mirror,fps);
                    }
                }
                if(id%20==0){log.Flush();Console.WriteLine("Approach "+id);}
                if(id+1==lines.Length*2/3)model.SaveCheckpoint(path);
            }
        }
    }
    // After an edge shot, lead the ball and brake before the projected interception.
    static int Recover(Tracker t,int previous,int fps,int offset=0){
        if(t.X<0 || t.Paddle<0)return 0;
        double vx=t.VX,vy=t.VY;
        double aim=t.Target;
        if(vy<0)aim=t.X+0.12*vx;
        else if(vy>0 && t.Y>=209){
            double slope=Math.Abs(vx/vy);
            double angle=slope<0.55?0.25:slope<1.8?1:3;
            aim=t.X+Math.Sign(vx)*angle*(347-t.Y);
        }
        double folded=Math.Abs(aim-83)%692;
        aim=83+Math.Min(folded,692-folded);
        if(vy>0 && t.Y>=209)aim-=offset;
        aim=Math.Max(104,Math.Min(408,aim));
        double speed=Math.Max(-820,Math.Min(820,(t.Paddle-previous)*fps));
        double error=aim-t.Paddle-speed*Math.Abs(speed)/20000-speed*0.5/fps;
        return Math.Abs(error)<6?0:Math.Sign(error);
    }
    // Learn the value of one short inward movement; release before contact.
    static int Pulse(PracticeWorld start,Policy policy,ShotPolicy normal,bool move,StreamWriter log,
                     string phase,int id,bool mirror,int fps,bool recover,out int bin){
        var w=start.Reset();
        var t=new Tracker{Practice=true};
        normal.BeginTrial(-1);
        bool crossed=false;
        int previous=(int)w.Paddle;
        bin=-1;
        for(int frame=0;frame<fps*3 && !w.Miss && w.Hits<2;frame++){
            int ms=frame*1000/fps;
            w.Render(t.FramePixels);t.Analyze(ms);
            int action=policy.Choose(t.X,t.Y,t.VX,t.VY,t.Paddle);
            normal.Observe(ms,1,0,t.Y,false);
            action=normal.Steer(ms,action,t.X,t.Y,t.VX,t.VY,t.Paddle,t.Width,t.Target,t.Layout,true);
            if(frame==1)bin=Bucket(t,mirror);
            if(move && w.Hits==0)action=frame==1?(mirror?-1:1):0;
            if(move && recover && w.Hits==1)action=Recover(t,previous,fps);
            previous=t.Paddle;
            w.Advance(t.Assist(action),1.0/fps);
            if(w.Hits==1 && (mirror?512-w.X:w.X)>145)crossed=true;
        }
        bool success=crossed && w.Hits==2;
        int score=(success?1:0)-(w.Miss?8:0);
        log.WriteLine(string.Join(",",phase,id,mirror?1:0,fps,bin,move?1:0,
            success?1:0,w.Removed,w.Miss?1:0,score));
        return score;
    }
    public static void LearnPulse(string root,string folder,string input,bool recover){
        var lines=File.ReadAllLines(input);
        var policy=new Policy();policy.Load(Path.Combine(root,"rl.bin"));
        var normal=new ShotPolicy(Path.Combine(root,"results","curriculum","candidate.bin"),false,1);
        int[] gain=new int[6],count=new int[6];
        int split=lines.Length*2/3;
        using(var log=new StreamWriter(Path.Combine(folder,"trials.csv"))){
            log.WriteLine("phase,id,mirror,fps,bin,move,escaped,removed,miss,score");
            for(int id=0;id<lines.Length;id++){
                bool mirror=id%2==1;
                var w=Load(lines[id],mirror);
                if(id<split){
                    int a,b;
                    int old=Pulse(w,policy,normal,false,log,"train",id,mirror,35,recover,out a);
                    int next=Pulse(w,policy,normal,true,log,"train",id,mirror,35,recover,out b);
                    if(a!=b)throw new Exception("Different observations");
                    gain[a]+=next-old;count[a]++;
                }else{
                    foreach(int fps in new[]{35,30}){
                        int a,b;
                        Pulse(w,policy,normal,false,log,"baseline",id,mirror,fps,recover,out a);
                        Pulse(w,policy,normal,count[a]>=8 && gain[a]>0,log,"candidate",id,mirror,fps,recover,out b);
                        if(a!=b)throw new Exception("Test observation changed");
                    }
                }
                if(id+1==split){
                    using(var file=new StreamWriter(Path.Combine(folder,"pulse.csv"))){
                        file.WriteLine("bin,count,gain,move");
                        for(int k=0;k<6;k++)file.WriteLine(string.Join(",",k,count[k],gain[k],count[k]>=8 && gain[k]>0?1:0));
                    }
                }
                if(id%40==0){log.Flush();Console.WriteLine("Approach "+id);}
            }
        }
    }
    // Longer replay uses only tracker observations for the two control transitions.
    public static void Replay(string root,string folder,string input,string model,bool sustained){
        var lines=File.ReadAllLines(input);
        var policy=new Policy();policy.Load(Path.Combine(root,"rl.bin"));
        var normal=new ShotPolicy(Path.Combine(root,"results","curriculum","candidate.bin"),false,1);
        bool[] move=new bool[6];
        var table=File.ReadAllLines(model);
        for(int i=1;i<table.Length;i++){
            var fields=table[i].Split(',');
            move[int.Parse(fields[0])]=fields[3]=="1";
        }
        using(var log=new StreamWriter(Path.Combine(folder,"trials.csv"))){
            log.WriteLine("phase,id,mirror,fps,bin,move,escaped,removed,miss,score");
            for(int id=lines.Length*2/3;id<lines.Length;id++){
                bool mirror=id%2==1;
                foreach(int fps in new[]{35,30}){
                    var w=Load(lines[id],mirror);
                    var t=new Tracker{Practice=true};
                    normal.BeginTrial(-1);
                    bool crossed=false,enabled=false;
                    int previous=(int)w.Paddle,bin=-1,stage=0;
                    for(int frame=0;frame<fps*5 && !w.Miss && w.Remaining>0;frame++){
                        int ms=frame*1000/fps;
                        w.Render(t.FramePixels);t.Analyze(ms);
                        int action=policy.Choose(t.X,t.Y,t.VX,t.VY,t.Paddle);
                        normal.Observe(ms,1,0,t.Y,false);
                        if(frame>0)action=normal.Steer(ms,action,t.X,t.Y,t.VX,t.VY,t.Paddle,t.Width,t.Target,t.Layout,true);
                        if(frame==1){bin=Bucket(t,mirror);enabled=move[bin];}
                        if(enabled){
                            if(stage==0 && t.VY<0)stage=1;
                            else if(stage==1 && t.VY>0)stage=2;
                            else if(stage==2 && t.VY<0)stage=3;
                            if(stage==0)action=frame==1?(mirror?-1:1):0;
                            else if(stage<3 || sustained)action=Recover(t,previous,fps);
                        }
                        previous=t.Paddle;
                        w.Advance(t.Assist(action),1.0/fps);
                        if(w.Hits>0 && (mirror?512-w.X:w.X)>145)crossed=true;
                    }
                    int score=(crossed?3:0)+w.Removed*4-(w.Miss?12:0);
                    log.WriteLine(string.Join(",","replay",id,mirror?1:0,fps,bin,enabled?1:0,
                        crossed?1:0,w.Removed,w.Miss?1:0,score));
                }
                if(id%20==0){log.Flush();Console.WriteLine("Replay "+id);}
            }
        }
    }
    static int Bucket(Tracker t,bool mirror){
        int distance=(mirror?512-t.X:t.X)-83;
        return Math.Max(0,Math.Min(5,(int)Math.Floor(((347-t.Y)/4.0-distance)/4)));
    }
}
