using System;
using System.IO;
using System.Collections.Generic;

public partial class Cat {
    public static string Policies;
    readonly Dictionary<string,int[]> policies=new Dictionary<string,int[]>();
    void LoadPolicy(string name){
        if(string.IsNullOrEmpty(Policies))return;
        string path=Path.Combine(Policies,name+".txt");
        if(!File.Exists(path))return;
        var a=Array.ConvertAll(File.ReadAllText(path).Trim().Split(','),int.Parse);
        if((a.Length!=6 && !((name=="bird" || name=="hearts" || name=="shelf") && a.Length==9)) || a[0]<30 || a[0]>180 || a[1]<0 || a[1]>a[0] ||
            a[2]<0 || a[2]>8 || a[3]<0 || a[3]>8 || a[4]<0 || a[4]>1 || a[5]<0 || a[5]>1)
            throw new InvalidDataException("Invalid "+name+" policy");
        if(a.Length==9 && name=="shelf" && (a[6]<330 || a[6]>430 || a[7]<480 || a[7]>600 || a[8]<0 || a[8]>7))
            throw new InvalidDataException("Invalid shelf limits");
        if(a.Length==9 && name=="hearts" && (a[6]<70 || a[6]>142 || a[7]<50 || a[7]>160 || a[8]<0 || a[8]>48))
            throw new InvalidDataException("Invalid approach");
        if(a.Length==9 && name=="bird" && (a[6]<0 || a[6]>6 || a[7]<-50 || a[7]>50 || a[8]<0 || a[8]>1))
            throw new InvalidDataException("Invalid pursuit");
        policies[name]=a;
    }
    static int[] Command(int[] a,int t){
        int leg=t/a[0];
        bool right=((leg+a[4])%2)!=0;
        int choice=t%a[0]<a[1]?5:a[2+leg%2];
        if(right && choice>=3)choice+=(choice%2==1?1:-1);
        var keys=directions[choice];
        if(a[5]==0)return keys;
        var result=new int[keys.Length+1];
        keys.CopyTo(result,0);result[keys.Length]=Alt;
        return result;
    }
    int emptyFrames;
    bool chasing;
    int[] RoomMove(string scene,int t){
        int[] policy;
        if(scene=="shelf" && t<36){BeginClimb();return new[]{Down};}
        if(scene=="shelf" && !policies.ContainsKey(scene))return Command(shelfStart,t);
        if(t==0){priorBirdX=-1;emptyFrames=0;chasing=false;}
        if(t>=36 && policies.TryGetValue(scene,out policy)){
            var cmd=Command(policy,t);
            if(scene=="shelf" && (policy.Length==9 || RoutesFile!=null)){
                if(t>36 || RoutesFile==null)ClimbHeight();
                if(policy.Length==9)cmd=Climb(cmd,policy[6],policy[7],policy[8]);
                cmd=RouteMove(t-36,cmd);
            }
            if(scene=="hearts" && policy.Length==9)return Approach(cmd,policy[6],policy[7],policy[8]);
            if(scene=="bird" && policy.Length==9){
                emptyFrames=EmptyTable()?emptyFrames+1:0;
                if(emptyFrames>=5)chasing=true;
                if(chasing)return Pursue(cmd,policy[6],policy[7],policy[8]);
            }
            if(RoomHold>0 && HasBroom(scene))return t==36?directions[0]:FromWall(t-42,cmd);
            if(Tracks>0 && HasBroom(scene))return t==36?directions[0]:LeaveTracks(t-42,cmd);
            return cmd;
        }
        return new[]{(t/110)%2==0?Left:Right,Up,Alt};
    }
    bool EmptyTable(){
        int dark=0;
        for(int j=268;j<298;j+=2)for(int i=228;i<388;i+=2)
            if(Color(i,j)==0)dark++;
        return dark<40;
    }
    public int Caught(){
        int n=0;
        for(int i=0;i<8;i++){
            int ink=0;
            for(int j=6;j<24;j+=2)for(int k=46;k<66;k+=2)
                if(Color(k+32*i,j)==0)ink++;
            if(ink<14 || ink>60)break;
            n++;
        }
        return n;
    }
    static readonly int[] shelfStart={150,120,4,3,1,1};
    static readonly int[] standard={110,110,5,5,0,1};
    public static bool RecordMoves;
    bool testTracks=true;
    int Attempt(string scene,int[] a,int limit,string caption,StreamWriter log){
        Core.RestoreDecision();
        ResetEvasion();
        int catches=0,streak=0,won=0,outside=0,spent=0;
        string goal=scene=="hearts"?"bonus":"tally";
        var history=RecordMoves && scene=="shelf"?new List<string>():null;
        int empty=0,height=0;
        BeginClimb();
        priorBirdX=-1;
        for(int t=0;t<limit;t+=6){
            int[] cmd=Command(a,t+36);
            if(scene=="bird" && catches!=0 && a.Length==9)cmd=Pursue(cmd,a[6],a[7],a[8]);
            if(scene=="shelf" && a.Length==9)cmd=Climb(cmd,a[6],a[7],a[8]);
            if(scene=="hearts" && a.Length==9 && t>0)cmd=Approach(cmd,a[6],a[7],a[8]);
            if(scene=="shelf" && testTracks)cmd=RouteMove(t,cmd);
            if(RoomHold>0 && testTracks && HasBroom(scene))cmd=t==0?directions[0]:FromWall(t-6,cmd);
            if(Tracks>0 && testTracks && HasBroom(scene)){
                cmd=t==0?directions[0]:LeaveTracks(t-6,cmd);
            }
            if(t>0 && testTracks && HasBroom(scene))cmd=EvadeIfNeeded(cmd,false);
            int px=climbX,py=climbY,spider=SpiderX;
            Step(6,cmd);
            spent=t+6;
            string current=Observe(pixels);
            if(current=="cheese" && scene=="cheese"){
                int count=Caught();
                if(count>catches && count<=5)catches=count;
            }
            if(current=="hearts" && scene=="hearts" && LocatePair()){
                catches=Math.Max(catches,Math.Max(0,500-Math.Abs(x-PartnerX)-Math.Abs(y-82)));
                if(y<=94 && !File.Exists(Path.Combine(folder,"top.png"))){
                    Save("top");
                    Core.SavePractice(Path.Combine(folder,"top.gz"));
                }
            }
            if(current=="shelf" && scene=="shelf"){
                height=Math.Max(height,ClimbHeight());
                if(history!=null && px>=0 && py>=0){
                    ReadFloor();
                    history.Add(string.Join(",",t,px,py,spider,string.Join("+",cmd),climbX,climbY,BroomX,Prints,height));
                }
                if(caption=="candidate" && !File.Exists(Path.Combine(folder,"candidate.png"))){
                    var trace=Path.Combine(folder,"shelf.csv");
                    if(t==0)File.WriteAllText(trace,"t,x,y,spider,cmd,peak"+Environment.NewLine);
                    File.AppendAllText(trace,string.Join(",",t+6,climbX,climbY,SpiderX,string.Join("+",cmd),height)+Environment.NewLine);
                }
                if((caption=="0" || caption=="candidate") && t%60==0 && t<900 && !File.Exists(Path.Combine(folder,"climb-"+t+".png")))Save("climb-"+t);
                int left=0;
                for(int i=400;i<=528;i+=64){
                    int cyan=0;
                    for(int j=48;j<=62;j+=2)for(int k=i-16;k<i+16;k+=2)
                        if(Color(k,j)==0x00aaaa)cyan++;
                    if(cyan>12)left++;
                }
                if(3-left>catches){
                    catches=3-left;
                    if(!File.Exists(Path.Combine(folder,"vases-"+catches+".png")))Save("vases-"+catches);
                }
            }
            if(current=="bird" && scene=="bird"){
                empty=EmptyTable()?empty+1:0;
                if(empty==5){
                    catches=1;
                    if(!File.Exists(Path.Combine(folder,"released.png"))){
                        Save("released");
                        Core.SavePractice(Path.Combine(folder,"released.gz"));
                    }
                }
            }
            if(scene=="bird" && catches==1 && empty%30==15 && empty<200 && caption=="0")Save("flight-"+empty);
            streak=current==goal || (scene!="hearts" && current=="hearts")?streak+1:0;
            outside=current=="street" || current=="title"?outside+1:0;
            if(streak>=4){won=1;break;}
            if(current=="dogs" && scene!="dogs"){
                if(!File.Exists(Path.Combine(folder,"dogs.gz"))){
                    Step(24);
                    if(Observe(pixels)=="dogs"){
                        Save("dogs");Core.SavePractice(Path.Combine(folder,"dogs.gz"));
                    }
                }
                break;
            }
            if(outside>=5)break;
        }
        int value=won!=0?20000-spent:scene=="hearts"?catches:500*catches+height;
        if(history!=null){
            string moves=Path.Combine(folder,"moves.csv");
            if(!File.Exists(moves))File.WriteAllText(moves,"round,start,variant,t,x,y,spider,cmd,nx,ny,broomAfter,printsAfter,peak,win,missing,frames"+Environment.NewLine);
            using(var output=new StreamWriter(moves,true)){
                foreach(var row in history)output.WriteLine(string.Join(",",caption,row,won,catches,spent));
            }
        }
        log.WriteLine(string.Join(",",caption,scene,string.Join("/",a),won,catches,spent,value));
        if(won!=0 && !File.Exists(Path.Combine(folder,"success.png")))Save("success");
        return value;
    }
    static int[] Proposal(Random rng,int[] best,int round){
        int[] a=(int[])best.Clone();
        if(round%3==1 || rng.Next(4)==0)a[0]=rng.Next(10,26)*6;
        a[1]=rng.Next(1,a[0]/6)*6;
        a[2]=rng.Next(9);a[3]=rng.Next(9);
        if(round%3==1)a[4]=rng.Next(2);
        a[5]=rng.Next(2);
        return a;
    }
    public static void Learn(string local,string folder,string checkpoint,string scene,int rounds,int seed,bool compare){
        var bot=new Cat{folder=folder};
        Core.Start(local,"CAT.EXE",3000);
        try{
            bot.Step(300);
            Core.LoadPractice(checkpoint);
            bot.Step(18);
            if(bot.Observe(bot.pixels)!=scene)throw new Exception("Practice scene mismatch: "+bot.Observe(bot.pixels));
            bot.Save("start");
            // LoadPractice already captured the checkpoint before the preview ticks.
            var rng=new Random(seed);
            int[] initial=scene=="shelf"?shelfStart:scene=="hearts"?new[]{90,78,5,8,0,1}:standard;
            int[] best=initial;
            int limit=scene=="hearts"?2600:4600;
            using(var log=new StreamWriter(Path.Combine(folder,"trials.csv"))){
                log.AutoFlush=true;log.WriteLine("trial,scene,policy,win,"+(scene=="bird"?"released":scene=="shelf"?"missing":scene=="hearts"?"proximity":"mice")+",frames,score");
                if(compare){
                    bot.LoadPolicy(scene);
                    if(!bot.policies.ContainsKey(scene))throw new FileNotFoundException(scene+".txt");
                    for(int i=0;rounds==0 || i<rounds;i++){
                        if(File.Exists(Path.Combine(folder,"STOP")))break;
                        bool baseline=i%2==0;
                        bot.testTracks=!baseline;
                        string label=baseline?"baseline":"candidate";
                        bot.Attempt(scene,baseline?initial:bot.policies[scene],limit,label,log);
                        bot.Save(label);
                    }
                    return;
                }
                int high=int.MinValue;
                for(int i=0;rounds==0 || i<rounds;i++){
                    if(File.Exists(Path.Combine(folder,"STOP")))break;
                    var a=i==0?initial:Proposal(rng,best,i);
                    if(scene=="shelf" && i%4!=0){
                        a=new[]{150,120,4,3,1,1,rng.Next(34,43)*10,rng.Next(49,60)*10,rng.Next(8)};
                    }else if(scene=="hearts" && i%4!=0){
                        a=new[]{90,78,5,8,0,1,rng.Next(9,15)*10,rng.Next(6,15)*10,rng.Next(0,9)*4};
                    }else if(scene=="bird" && i%4!=0){
                        a=new[]{110,110,5,5,0,1,rng.Next(0,6),rng.Next(-4,6)*10,rng.Next(2)};
                    }else if(a.Length==9)Array.Resize(ref a,6);
                    int value=bot.Attempt(scene,a,limit,i.ToString(),log);
                    if(value>high){
                        high=value;best=a;
                        File.WriteAllText(Path.Combine(folder,scene+".txt"),string.Join(",",best)+Environment.NewLine);
                        bot.Save("best");
                    }
                }
            }
        }finally{Core.Close();}
    }
}
