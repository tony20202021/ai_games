using System;
using System.IO;
using System.Threading.Tasks;
public static partial class EdgeTrials {
    sealed class Trial {
        public int offset,bricks,miss,safe,hits;
        public int Score { get {return 4*bricks+3*safe-12*miss;} }
    }
    static Trial Follow(string line,bool mirror,int fps,int offset,bool once,bool[] moves,string root){
        var w=Load(line,mirror);
        var t=new Tracker{Practice=true};
        var policy=new Policy();policy.Load(Path.Combine(root,"rl.bin"));
        var shot=new ShotPolicy(Path.Combine(root,"results","curriculum","candidate.bin"),false,1);
        int previous=(int)w.Paddle,stage=0;
        bool enabled=false,crossed=false;
        for(int frame=0;frame<fps*5 && !w.Miss && w.Remaining>0;frame++){
            int ms=frame*1000/fps;
            w.Render(t.FramePixels);t.Analyze(ms);
            int action=policy.Choose(t.X,t.Y,t.VX,t.VY,t.Paddle);
            if(frame==1)enabled=moves[Bucket(t,mirror)];
            if(enabled){
                if(stage==0 && t.VY<0)stage=1;
                else if(stage==1 && t.VY>0)stage=2;
                else if(stage==2 && t.VY<0)stage=3;
                else if(stage==3 && t.VY>0 && t.Y>=209)stage=4;
                else if(stage==4 && t.VY<0)stage=5;
                int desired=once && stage>=5?-6:offset;
                int shift=stage<3?0:(mirror?-desired:desired);
                action=stage==0?(frame==1?(mirror?-1:1):0):Recover(t,previous,fps,shift);
            }else{
                shot.Observe(ms,1,0,t.Y,false);
                if(frame>0)action=shot.Steer(ms,action,t.X,t.Y,t.VX,t.VY,t.Paddle,t.Width,t.Target,t.Layout,true);
            }
            previous=t.Paddle;
            w.Advance(t.Assist(action),1.0/fps);
            if(w.Hits>0 && (mirror?512-w.X:w.X)>145)crossed=true;
        }
        return new Trial{offset=offset,bricks=w.Removed,miss=w.Miss?1:0,safe=crossed&&!w.Miss?1:0,hits=w.Hits};
    }
    public static void Search(string root,string folder,string input,int count,bool evaluate,int selected,bool once){
        var lines=File.ReadAllLines(input);
        if(count>lines.Length)throw new ArgumentException("Insufficient samples");
        var moves=new bool[6];
        var table=File.ReadAllLines(Path.Combine(root,"results","edge26","edgeRecover","pulse.csv"));
        for(int i=1;i<table.Length;i++){
            var fields=table[i].Split(',');
            moves[int.Parse(fields[0])]=fields[3]=="1";
        }
        int[] offsets=evaluate?new[]{0,selected}:once?new[]{-6,-10,0,6,10,14,18}:new[]{0,-6,6,-10,10,-14,14};
        var output=new Trial[count*offsets.Length];
        Parallel.For(0,output.Length,new ParallelOptions{MaxDegreeOfParallelism=3},index=>{
            int id=index/offsets.Length;
            output[index]=Follow(lines[id],id%2==1,(id/2)%2==0?35:30,offsets[index%offsets.Length],once && (!evaluate || index%2!=0),moves,root);
            if(index%60==0)Console.WriteLine("Trial "+index);
        });
        int[] score=new int[offsets.Length],lost=new int[offsets.Length],removed=new int[offsets.Length];
        using(var log=new StreamWriter(Path.Combine(folder,"trials.csv"))){
            log.WriteLine("id,ms,mirror,fps,offset,bricks,miss,safe,hits,score");
            for(int i=0;i<output.Length;i++){
                var a=output[i];int id=i/offsets.Length,k=i%offsets.Length;
                log.WriteLine(string.Join(",",id,lines[id].Split(',')[0],id%2,(id/2)%2==0?35:30,a.offset,a.bricks,a.miss,a.safe,a.hits,a.Score));
                score[k]+=a.Score;lost[k]+=a.miss;removed[k]+=a.bricks;
            }
        }
        int best=0;
        for(int k=0;k<offsets.Length;k++){
            Console.WriteLine("Offset {0}: {1} bricks, {2} misses, score {3}",offsets[k],removed[k],lost[k],score[k]);
            if(lost[k]<=lost[0] && score[k]>score[best])best=k;
        }
        if(!evaluate)File.WriteAllText(Path.Combine(folder,"offset.txt"),offsets[best].ToString());
    }
}
