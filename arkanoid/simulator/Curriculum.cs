using System;
using System.IO;
using System.Globalization;
public static class Curriculum {
    static readonly string[] Names={"target","gap","thin","stairs","moving"};
    static readonly int[] Kinds={4,3,0,1,2};
    static bool barriers;
    static PracticeWorld Barriers(int seed,int id){
        var rng=new Random(seed);
        char[] map=new string('0',165).ToCharArray();
        for(int r=4;r<=14;r+=2)for(int col=0;col<11;col++){
            bool fixedCell=((r==6||r==14)&&col>=3)||(r==10&&col<8);
            map[r*11+col]=fixedCell?'2':rng.NextDouble()<0.15*(id%5)?'0':'1';
        }
        double x=rng.Next(110,406),y=278,vy=rng.Next(255,370);
        double vx=vy*(rng.Next(2)==0?-1:1)*0.25;
        int pad=(int)Math.Max(104,Math.Min(408,x+(347-y)*vx/vy+rng.Next(-12,13)));
        return new PracticeWorld(new string(map),x,y,vx,vy,pad,false);
    }
    static PracticeWorld Scenario(int stage,int id,int seed,bool advanced){
        if(barriers && stage==3)return Barriers(seed,id);
        if(advanced && stage==3)return Staircase(seed,id);
        var rng=new Random(seed);
        string map=PracticeWorld.Generate(rng,Kinds[stage]);
        if(stage==3){
            char[] cells=map.ToCharArray();
            if((cells[22]=='1')!=(id%2==0))
                for(int r=0;r<15;r++)Array.Reverse(cells,r*11,11);
            map=new string(cells);
        }
        // Start on a descending approach with room for a deliberate contact.
        double x=rng.Next(130,382),y=stage==4?297:241;
        double vy=rng.Next(265,365),vx=(id%2==0?-1:1)*vy*(rng.Next(3)==0?0.65:0.25);
        int pad=(int)Math.Max(104,Math.Min(408,x+(347-y)*vx/vy+rng.Next(-12,13)));
        return new PracticeWorld(map,x,y,vx,vy,pad,stage==4);
    }
    static PracticeWorld Staircase(int seed,int id){
        // Paired left/right layouts, independently varied ball direction.
        var rng=new Random(seed-id%2);
        char[] map=PracticeWorld.Generate(rng,1).ToCharArray();
        if(map[22]!='1')for(int r=0;r<15;r++)Array.Reverse(map,r*11,11);
        double erosion=(id/2%4)*0.16;
        for(int i=0;i<map.Length;i++)if(map[i]=='1' && rng.NextDouble()<erosion)map[i]='0';
        double x=rng.Next(110,403),y=rng.Next(230,268),vy=rng.Next(225,390);
        double vx=vy*(rng.Next(2)==0?-1:1)*(rng.Next(3)==0?0.65:0.25);
        int pad=(int)Math.Max(104,Math.Min(408,x+(347-y)*vx/vy+rng.Next(-12,13)));
        if(id%2==1){
            for(int r=0;r<15;r++)Array.Reverse(map,r*11,11);
            x=512-x;vx=-vx;pad=512-pad;
        }
        return new PracticeWorld(new string(map),x,y,vx,vy,pad,false);
    }
    static int Play(PracticeWorld start,Policy policy,ShotPolicy shot,int force,int seconds,StreamWriter log,string phase,int stage,int id){
        var w=start.Reset();
        var t=new Tracker{Practice=true};
        shot.BeginTrial(force);
        int above=0,firstOffset=99;
        for(int frame=0;frame<seconds*35 && !w.Miss && w.Remaining>0;frame++){
            int ms=(frame*1000+17)/35;
            w.Render(t.FramePixels);t.Analyze(ms);
            int action=policy.Choose(t.X,t.Y,t.VX,t.VY,t.Paddle);
            shot.Observe(ms,1,0,t.Y,false);
            string map=t.Layout;
            int top=map.IndexOf('1');
            if(t.Y>0 && top>=0 && t.Y<18+16*(top/11))above++;
            // Wait for velocity estimates before choosing the first shot.
            if(frame>0){
                action=shot.Steer(ms,action,t.X,t.Y,t.VX,t.VY,t.Paddle,t.Width,t.Target,map,true);
                if(shot.Decisions==1)firstOffset=shot.Offset;
            }
            w.Advance(action,1.0/35);
        }
        if(shot.Decisions==0) throw new Exception("No shot decision for "+Names[stage]);
        int reward=w.Removed+(w.Remaining==0?10:0)-(w.Miss?5:0);
        log.WriteLine(string.Join(",",phase,Names[stage],id,firstOffset,shot.FirstTarget,reward,w.Removed,w.Hits,
            w.Miss?1:0,above*1000/35,w.Deflections));
        return reward;
    }
    public static void Run(string root,string folder,int cases,int tests,int seconds,bool advanced,bool fixedBlocks){
        barriers=fixedBlocks;
        if(barriers){advanced=true;Names[3]="barriers";}
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        var policy=new Policy();policy.Load(Path.Combine(root,"rl.bin"));
        string initial=Path.Combine(root,"strategy","shots.bin");
        if(barriers)initial=Path.Combine(root,"results","curriculum","candidate.bin");
        var baseline=new ShotPolicy(initial,false,1);
        string startWeights=advanced?Path.Combine(root,"results","curriculum","candidate.bin"):initial;
        if(barriers){
            startWeights=Path.Combine(folder,"barriers-initial.bin");
            File.WriteAllBytes(startWeights,new byte[new FileInfo(initial).Length]);
        }
        var learner=new ShotPolicy(startWeights,false,1);
        using(var log=new StreamWriter(Path.Combine(folder,"trials.csv"))){
            log.WriteLine("phase,stage,id,offset,target,reward,bricks,hits,miss,aboveMs,deflections");
            for(int stage=0;stage<Names.Length;stage++){
                if(advanced && stage!=3)continue;
                int varied=0;
                for(int id=0;id<cases;id++){
                    var world=Scenario(stage,id,1000+stage*100000+id,advanced);
                    var returns=new double[5];
                    int target=0;
                    for(int i=0;i<5;i++){
                        returns[i]=Play(world,policy,learner,i,seconds,log,"train",stage,id);
                        if(i==0)target=learner.FirstTarget;
                        if(learner.FirstTarget!=target)throw new Exception("Divergent initial observations");
                    }
                    if(Array.Exists(returns,v=>v!=returns[0]))varied++;
                    learner.Compare(world.Map,target,learner.FirstVX,returns);
                }
                learner.SaveCheckpoint(Path.Combine(folder,Names[stage]+".bin"));
                log.Flush();
                Console.WriteLine("{0}: {1}/{2} initial positions produced different rewards",Names[stage],varied,cases);
            }
            for(int stage=0;stage<Names.Length;stage++){
                for(int id=0;id<tests;id++){
                    var world=Scenario(stage,id,900000+stage*100000+id,advanced);
                    Play(world,policy,baseline,-1,seconds,log,"baseline",stage,id);
                    Play(world,policy,learner,-1,seconds,log,"candidate",stage,id);
                }
                log.Flush();
            }
            learner.SaveCheckpoint(Path.Combine(folder,"candidate.bin"));
        }
    }
}
