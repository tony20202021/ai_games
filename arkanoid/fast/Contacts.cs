using System;
using System.IO;

public static partial class FastRunner {
    sealed class Decision {
        public Tracker View;
        public int Direction,Baseline;
        public bool Fire;
        public long Time,Due;
    }
    static void Contacts(string folder,string weights,string reference,int train,int tests,int seconds,int seed,int step,string csv,bool finishThird){
        string path=Path.Combine(folder,"contact.bin");
        var model=new ShotPolicy(path,true,seed);
        string report=Path.Combine(folder,"contacts.csv");
        File.WriteAllText(report,"Seed,Phase,Time,X,Y,VX,VY,Paddle,Target,Bricks,Reserves,Offset,Reward,Episode,Layout\n");
        int[] offsets={-15,-5,0,5,15};
        int episode=0;
        for(int i=0;i<train+tests;i++){
            int id=seed+i;
            var fork=new Decision();
            Play(folder,weights,reference,"Strategy",0,20,id,step,csv,3,129,fork);
            Tracker t=fork.View;
            double[] rewards=new double[5];
            bool training=i<train;
            int baseline=Array.IndexOf(offsets,fork.Baseline),candidate=-1;
            if(!training){
                var frozen=new ShotPolicy(path,false,id);
                frozen.Steer(0,0,t.X,t.Y,t.VX,t.VY,t.Paddle,t.Width,t.Target,t.Layout,true);
                if(frozen.Decisions!=1)throw new Exception("Invalid decision frame");
                candidate=Array.IndexOf(offsets,frozen.Offset);
            }
            int previous=-1;
            for(int j=0;j<(training?5:2);j++){
                bool control=(i+j)%2==0;
                int action=training?(i+j)%5:control?baseline:candidate;
                // Identical actions share one rollout so emulator noise cannot credit the model.
                if(action!=previous){
                    rewards[action]=Play(folder,weights,reference,"Strategy",++episode,seconds,id,step,csv,3,0,fork,action,finishThird);
                    previous=action;
                }
                File.AppendAllText(report,string.Join(",",id,training?"train":control?"reference":"candidate",
                    fork.Time,t.X,t.Y,t.VX,t.VY,t.Paddle,t.Target,t.Bricks,t.Reserves,offsets[action],rewards[action],episode,t.Layout)+"\n");
            }
            if(training){
                model.Compare(t.Layout,t.Target,t.VX,rewards);
                model.SaveCheckpoint(path);
            }
        }
    }
}
