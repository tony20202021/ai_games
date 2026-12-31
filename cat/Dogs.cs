using System;
using System.IO;
public partial class Cat {
    static readonly int[] defaultDogs={18,48,4,0,0};
    int[] dogPolicy=defaultDogs;
    int dishX,dishY,holdUntil,restUntil;
    int visible;
    void LoadDogs(){
        if(string.IsNullOrEmpty(Policies))return;
        string path=Path.Combine(Policies,"dogs.txt");
        if(!File.Exists(path))return;
        var a=Array.ConvertAll(File.ReadAllText(path).Trim().Split(','),int.Parse);
        if(a.Length!=5 || a[0]<4 || a[0]>40 || a[1]<6 || a[1]>180 || a[2]<1 || a[2]>10 ||
            a[3]<0 || a[3]>60 || a[4]<0 || a[4]>1)throw new InvalidDataException("Invalid dog controls");
        dogPolicy=a;
    }
    public int Bowls(){
        Array.Clear(sums,60*321,321);
        // Locate the densest cluster of black pixels, excluding furniture edges.
        for(int j=60;j<196;j++){
            int n=0;
            for(int i=0;i<320;i++){
                if(j!=112 && !(j<72 && i>=56 && i<88) && !(j<137 && i>=269 && i<=299) && Color(2*i,2*j)==0)n++;
                int k=j*321+i+1;
                sums[k+321]=sums[k]+n;
            }
        }
        int best=48;
        for(int j=60;j<184;j++)for(int i=0;i<=300;i++){
            int k=j*321+i;
            int n=sums[k+3872]-sums[k+3852]-sums[k+20]+sums[k];
            if(n<=best)continue;
            best=n;x=i*2+20;y=j*2+12;
        }
        int bowls=0,distance=int.MaxValue;
        for(int row=0;row<3;row++){
            int cy=296+32*row;
            for(int cx=16;cx<=624;cx+=16){
                if(Color(cx,cy+4)!=0x00aaaa || Color(cx+6,cy+4)!=0x00aaaa ||
                   Color(cx-6,cy+4)!=0x00aaaa)continue;
                bowls++;
                int cost=Math.Abs(cx-x)+Math.Abs(cy-12-y)*dogPolicy[2];
                if(cost<distance){distance=cost;dishX=cx;dishY=cy-12;}
            }
        }
        visible=bowls;return bowls;
    }
    int[] DogMove(int t){
        if(t==0){holdUntil=restUntil=0;}
        int left=Bowls();
        if(x<0 || y<266 || left==0)return new[]{Down};
        if(t<holdUntil)return new[]{Alt};
        if(t<restUntil)return directions[0];
        int dx=dishX-x,dy=dishY-y;
        if(Math.Abs(dx)<=dogPolicy[0] && Math.Abs(dy)<17){
            holdUntil=t+dogPolicy[1];restUntil=holdUntil+dogPolicy[3];
            return new[]{Alt};
        }

        if(Math.Abs(dx)<14)return new[]{dy>0?Down:Up};
        if(Math.Abs(dy)<18 || dogPolicy[4]==1)return new[]{dx>0?Right:Left};
        return new[]{dx>0?Right:Left,dy>0?Down:Up};
    }
    public static void StudyDogs(string local,string folder,string checkpoint,int rounds,int seed,bool compare){
        var bot=new Cat{folder=folder};
        Core.Start(local,"CAT.EXE",3000);
        try{
            bot.Step(300);
            Core.LoadPractice(checkpoint);
            bot.Step(6);
            if(bot.Observe(bot.pixels)!="dogs")throw new InvalidOperationException("Expected dogs");
            bot.Save("start");
            var rng=new Random(seed);
            if(compare)bot.LoadDogs();
            int[] chosen=bot.dogPolicy;
            int high=-1;
            using(var log=new StreamWriter(Path.Combine(folder,"dogs.csv"))){
                log.WriteLine("trial,policy,win,cleared,ticks,score");
                log.AutoFlush=true;
                for(int trial=0;rounds==0 || trial<rounds;trial++){
                    if(File.Exists(Path.Combine(folder,"STOP")))break;
                    Core.RestoreDecision();bot.Step(6);
                    bot.dogPolicy=trial==0?defaultDogs:compare?(trial%2==1?chosen:defaultDogs):
                        new[]{rng.Next(4,14)*2,rng.Next(3,19)*6,rng.Next(1,9),rng.Next(4)*6,rng.Next(2)};
                    int peak=0,cleared=0,streak=0,win=0,t=0,outside=0;
                    for(;t<3600;t+=6){
                        string scene=bot.Observe(bot.pixels);
                        streak=scene=="tally" || scene=="hearts"?streak+1:0;
                        if(streak>=4){win=1;break;}
                        outside=scene=="street" || scene=="title"?outside+1:0;
                        if(outside>=4)break;
                        if(scene!="dogs"){bot.Step(6);continue;}
                        var cmd=bot.DogMove(t);
                        peak=Math.Max(peak,bot.visible);
                        if(t%90==84){
                            if(peak>0 && 12-peak>cleared){
                                cleared=12-peak;
                                if(cleared*4000+3600>high)bot.Save("progress");
                            }
                            peak=0;
                        }
                        if(trial==0 && t%180==0)bot.Save("probe-"+t);
                        bot.Step(6,cmd);
                    }
                    int score=win==1?100000-t:cleared*4000+t;
                    log.WriteLine(string.Join(",",trial,string.Join("/",bot.dogPolicy),win,cleared,t,score));
                    if(score>high){
                        high=score;
                        File.WriteAllText(Path.Combine(folder,"dogs.txt"),string.Join(",",bot.dogPolicy)+Environment.NewLine);
                        if(win==1)bot.Save("success");
                        else if(cleared>0)File.Copy(Path.Combine(folder,"progress.png"),Path.Combine(folder,"best.png"),true);
                    }
                }
            }
        }finally{Core.Close();}
    }
}
