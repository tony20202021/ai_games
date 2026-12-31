using System;
using System.IO;
using System.Globalization;
public static class Drills {
    static PracticeWorld RandomWorld(int seed){
        var rng=new Random(seed);
        int kind=rng.Next(6);
        string map=PracticeWorld.Generate(rng,kind);
        int x=rng.Next(90,420),y=rng.Next(228,325);
        double speed=rng.Next(260,475);
        double slope=new double[]{.25,1,3}[rng.Next(3)];
        double vy=speed/Math.Sqrt(1+slope*slope);
        double vx=vy*slope*(rng.Next(2)==0?-1:1);
        bool moving=(y>295 || y<250) && rng.Next(4)==0;
        if(rng.Next(3)==0)vy=-vy;
        int pad=rng.Next(104,409);
        if(vy>0 && y>280)pad=Math.Max(104,Math.Min(408,x+rng.Next(-38,39)));
        return new PracticeWorld(map,x,y,vx,vy,pad,moving);
    }
    public static void Run(string folder,int count,int seed,int seconds,string weights,PracticeWorld custom,bool practiceShots){
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        bool training=String.IsNullOrEmpty(weights);
        var policy=new Policy();
        if(!training)policy.Load(weights);
        var file=Path.Combine(folder,"decisions.csv");
        using(var log=new StreamWriter(file))
        using(var summary=new StreamWriter(Path.Combine(folder,"drills.csv"))){
            log.WriteLine("ms,x,y,vx,vy,paddle,target,arrow,hits,episode");
            summary.WriteLine("Episode,Seed,Map,X,Y,VX,VY,Paddle,Steps,Returns,Removed,Deflections,Miss,AboveMs");
            for(int i=0;i<count;i++){
                var world=custom==null?RandomWorld(seed+i):custom.Reset();
                var shotFile=Path.Combine(folder,"shots.bin");
                var shot=practiceShots?new ShotPolicy(shotFile,true,seed+i):null;
                int credited=0;
                string start=String.Join(",",i+1,seed+i,world.Map,world.X,world.Y,world.VX,world.VY,world.Paddle);
                var t=new Tracker{Practice=true};
                int step=0,above=0;
                for(;step<seconds*35 && !world.Miss && world.Remaining>0;step++){
                    int ms=(int)Math.Round(step*1000.0/35);
                    world.Render(t.FramePixels);t.Analyze(ms);
                    if(step==0 && i<6)world.Save(t.FramePixels,Path.Combine(folder,"start-"+(i+1)+".png"));
                    if(step==0 && t.Bricks!=world.Remaining)throw new Exception("Practice board mismatch");
                    if(t.X<0 || t.Paddle<0){world.Advance(0,1.0/35);continue;}
                    int first=t.Layout.IndexOf('1');
                    if(first>=0 && t.Y<18+16*(first/11))above++;
                    int action=training?t.Direction:policy.Choose(t.X,t.Y,t.VX,t.VY,t.Paddle);
                    if(practiceShots){
                        shot.Observe(ms,1,t.Removed-credited,t.Y,false);
                        credited=t.Removed;
                        action=shot.Steer(ms,action,t.X,t.Y,t.VX,t.VY,t.Paddle,t.Width,t.Target,t.Layout,true);
                    }
                    log.WriteLine(String.Join(",",ms,t.X,t.Y,(int)t.VX,(int)t.VY,t.Paddle,t.Target,action,t.Hits,i+1));
                    world.Advance(action,1.0/35);
                }
                if(practiceShots){
                    // The environment supplies terminal reward only after the final action.
                    shot.Observe(step*1000/35,1,world.Removed-credited-(world.Miss?5:0)+(world.Remaining==0?10:0),-1,false);
                    shot.Finish(shotFile,Path.Combine(folder,(i+1)+"-shots.csv"));
                }
                summary.WriteLine(String.Join(",",start,step,world.Hits,world.Removed,world.Deflections,world.Miss,above*1000/35));
            }
        }
        if(training)policy.Train(file,Path.Combine(folder,"base.bin"));
    }
}
