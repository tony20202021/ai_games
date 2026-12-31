using System;
using System.IO;

public partial class Cat {
    static int[] Mutate(int[] current,Random rng,int round,string scene){
        int[] a=(int[])current.Clone();
        if(scene=="shelf" && a.Length==9 && round%2==1){
            a[8]=(a[8]+1+rng.Next(7))%8;
            return a;
        }
        if(round%4==0){
            a=Proposal(rng,a,round);
        }else{
            int field=rng.Next(a.Length);
            if(field==0){
                a[0]=Math.Min(180,Math.Max(30,a[0]+rng.Next(-4,5)*6));
                a[1]=Math.Min(a[0],a[1]);
            }else if(field==1)a[1]=rng.Next(1,a[0]/6+1)*6;
            else if(field<4)a[field]=rng.Next(9);
            else if(field<6)a[field]=1-a[field];
            else if(scene=="shelf")a[field]=field==6?rng.Next(34,43)*10:field==7?rng.Next(49,60)*10:rng.Next(8);
            else if(scene=="hearts")a[field]=field==6?rng.Next(9,15)*10:field==7?rng.Next(6,15)*10:rng.Next(9)*4;
            else a[field]=field==6?rng.Next(6):field==7?rng.Next(-4,6)*10:rng.Next(2);
        }
        if(scene=="shelf" && a.Length==9 && (round%4==0 || round%5==2))Array.Resize(ref a,6);
        if(scene=="shelf" && round%3==1 && a.Length==6 && round%4!=0){
            Array.Resize(ref a,9);
            a[6]=rng.Next(34,43)*10;a[7]=rng.Next(49,60)*10;a[8]=rng.Next(8);
        }
        if(scene=="hearts" && round%3==1){
            if(a.Length==9)Array.Resize(ref a,6);
            else {
                Array.Resize(ref a,9);
                a[6]=rng.Next(9,15)*10;a[7]=rng.Next(6,15)*10;a[8]=rng.Next(9)*4;
            }
        }
        return a;
    }
    public static void Series(string local,string folder,string[] paths,string scene,int rounds,int seed,bool compare){
        var bot=new Cat{folder=folder};
        bot.LoadPolicy(scene);
        if(!bot.policies.ContainsKey(scene))throw new FileNotFoundException(scene+".txt");
        int[] candidate=bot.policies[scene];
        int[] best=candidate;
        if(compare){
            var original=new Cat();
            string selected=Policies;
            try{
                Policies=Path.GetFullPath(Path.Combine(local,"..","results","rooms"));
                original.LoadPolicy(scene);best=original.policies[scene];
            }finally{Policies=selected;}
        }
        var rng=new Random(seed);
        Core.Start(local,"CAT.EXE",3000);
        try{
            bot.Step(300);
            using(var log=new StreamWriter(Path.Combine(folder,"series.csv")))
            using(var rank=new StreamWriter(Path.Combine(folder,"rounds.csv"))){
                log.AutoFlush=rank.AutoFlush=true;
                log.WriteLine("round,start,variant,scene,policy,win,progress,frames,score");
                rank.WriteLine("round,incumbent,challenger,old_wins,new_wins,old_ticks,new_ticks,accepted");
                for(int r=0;rounds==0 || r<rounds;r++){
                    int[] next=compare?candidate:Mutate(best,rng,r+1,scene);
                    if(!compare && string.Join(",",next)==string.Join(",",best))next[5]=1-next[5];
                    int[] wins={0,0},ticks={0,0},progress={0,0};
                    for(int i=0;i<paths.Length;i++){
                        if(File.Exists(Path.Combine(folder,"STOP")))return;
                        string path=paths[(i+r)%paths.Length];
                        Core.LoadPractice(path);
                        bot.Step(18);
                        if(bot.Observe(bot.pixels)!=scene)throw new InvalidDataException("Unexpected scene in "+path);
                        string name=new DirectoryInfo(Path.GetDirectoryName(path)).Name+"/"+Path.GetFileNameWithoutExtension(path);
                        for(int j=0;j<2;j++){
                            int k=(i+r+j)%2;
                            bot.testTracks=!compare || k==1;
                            int score=bot.Attempt(scene,k==0?best:next,scene=="hearts"?2600:4600,r+","+name+","+k,log);
                            if(score>=15000){wins[k]++;ticks[k]+=20000-score;}
                            else progress[k]+=score;
                        }
                    }
                    bool accept=!compare && (wins[1]>wins[0] || (wins[1]==wins[0] &&
                        (wins[1]>0?ticks[1]<ticks[0]:progress[1]>progress[0])));
                    rank.WriteLine(string.Join(",",r,string.Join("/",best),string.Join("/",next),wins[0],wins[1],ticks[0],ticks[1],accept?1:0));
                    if(accept)best=next;
                    File.WriteAllText(Path.Combine(folder,scene+".txt"),string.Join(",",compare?candidate:best)+Environment.NewLine);
                }
            }
        }finally{Core.Close();}
    }
}
