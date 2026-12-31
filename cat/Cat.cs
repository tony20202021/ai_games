using System;
using System.IO;


public partial class Cat {
    public static bool Collect,Compact;
    const int Up=273,Right=275,Left=276,Alt=308;
    readonly int[] pixels=new int[640*400];
    readonly int[] sums=new int[321*201];
    FrameWindow view;
    string folder;
    int x,y,windows,side;
    bool stopped;
    int Color(int a,int b){return pixels[b*640+a]&0xffffff;}
    public string Observe(int[] frame){
        if(frame!=pixels)Array.Copy(frame,pixels,pixels.Length);
        int purple=0,cyan=0,room=0;
        for(int j=0;j<400;j+=8)for(int i=0;i<640;i+=12){
            int c=Color(i,j);
            if(c==0xaa00aa)purple++;
            if(c==0x00aaaa)cyan++;
            if(c==0xaa0000 || c==0x00aa00 || c==0xaaaa00)room++;
        }
        windows=0;x=y=-1;side=0;
        if(purple>1150 && cyan>50){
            int wall=0;
            for(int i=72;i<592;i+=40){
                if(Color(i,32)==0)wall++;
                if(Color(i,224)==0)wall++;
            }
            if(wall>=19)return "dogs";
        }
        bool walls=Color(32,120)==0 && Color(606,120)==0 && Color(600,112)==0;
        if(walls && purple>1150 && cyan>50){
            int rows=0;
            for(int j=80;j<=336;j+=16)if(Color(336,j)==0x00aaaa || Color(590,j)==0x00aaaa)rows++;
            return rows>=10?"shelf":"fishbowl";
        }
        if(cyan<100 && purple<900 && (purple>30 || room>1200)){
            int icons=0;
            for(int j=8;j<380;j+=32)for(int col=0;col<4;col++){
                int color=Color(new[]{68,148,492,572}[col],j);
                if(color==0xaaaaaa || color==0xaa00aa)icons++;
            }
            if(icons>=34)return "tally";
        }
        if(room>500 || cyan>900){
            int red=0,magenta=0,green=0;
            for(int j=0;j<42;j+=2)for(int i=0;i<640;i+=6){
                int c=Color(i,j);
                if(c==0xaa0000)red++;
                if(c==0xaa00aa)magenta++;
                if(c==0x00aa00)green++;
            }
            int grass=0,water=0;
            for(int i=100;i<=540;i+=110){
                if(Color(i,56)==0x00aa00)grass++;
                if(Color(i,56)==0x00aaaa)water++;
            }
            if(red>350 && green>300 && grass>=3)return "hearts";
            if(magenta>350 && magenta<1000 && cyan>900 && cyan<2100 && water>=3){
                int hearts=0;
                for(int j=100;j<400;j+=48)for(int i=78;i<580;i+=32)
                    if(Color(i,j)==0xaa00aa)hearts++;
                return hearts>=10?"bonus":"aquarium";
            }
        }
        if(room>500 && walls){
            int lamp=0;
            for(int j=226;j<252;j+=4)for(int i=34;i<80;i+=4)
                if(Color(i,j)==0x00aa00)lamp++;
            if(lamp>32 && Color(320,150)==0xaa0000)return "bird";
            int wedge=0;
            for(int j=130;j<320;j+=10)for(int i=56;i<302;i+=10)
                if(Color(i,j)==0x00aa00)wedge++;
            if(wedge>280)return "cheese";
        }
        if(room>500)return "room";
        if(cyan>2100)return "aquarium";
        if(purple>1150 && cyan<650)return "title";
        if(purple<600 || cyan<500)return "other";
        for(int row=0;row<3;row++)for(int col=0;col<4;col++){
            int dark=0;
            for(int i=54;i<110;i+=6)for(int j=52;j<80;j+=4)
                if(Color(i+col*160,j+row*64)==0)dark++;
            if(dark>54)windows|=1<<(row*4+col);
        }
        // Integral image of the black silhouette, at native CGA resolution.
        for(int j=0;j<200;j++){
            int n=0;
            for(int i=0;i<320;i++){
                if(Color(i*2,j*2)==0)n++;
                int k=j*321+i+1;
                sums[k+321]=sums[k]+n;
            }
        }
        int best=72;
        for(int j=0;j<=190;j++)for(int i=0;i<=308;i++){
            int k=j*321+i;
            int n=sums[k+3222]-sums[k+3210]-sums[k+12]+sums[k];
            if(n<=best)continue;
            int cx=i*2+12,cy=j*2+10;
            // A mouse on a clothesline fits almost entirely between the line and the row 8 px above its centre.
            if(cy<=146){
                int line=8+64*(cy/64);
                if(Math.Abs(cy-line)<=7){
                    int lo=Math.Max(0,i-1),hi=Math.Min(320,i+14);
                    int top=Math.Max(0,line/2-8),bottom=Math.Max(0,line/2-4);
                    int above=sums[321*bottom+hi]-sums[321*bottom+lo]-sums[321*top+hi]+sums[321*top+lo];
                    int below=sums[321*(line/2+10)+hi]-sums[321*(line/2+10)+lo]
                        -sums[321*(line/2+6)+hi]+sums[321*(line/2+6)+lo];
                    if(above<9 && below<9)continue;
                }
            }
            bool hole=false;
            for(int w=0;w<12;w++)if((windows&(1<<w))!=0 && Math.Abs(cx-80-w%4*160)<44 && Math.Abs(cy-64-w/4*64)<25)hole=true;
            if(hole)continue;
            best=n;x=cx;y=cy;
        }
        if(y>=350 && (x<46 || x>594))side=x<320?1:-1;
        return "street";
    }
    void Step(int frames,params int[] keys){
        foreach(int key in keys)Core.Press(key,true);
        if(view==null)Core.Tick(frames);
        else for(int i=0;i<frames && !stopped;i++){
            Core.Run();Core.Copy(pixels);stopped=!view.Present(pixels);
        }
        foreach(int key in keys)Core.Press(key,false);
        Core.Copy(pixels);
    }
    void Save(string name){Core.Save(Path.Combine(folder,name+".png"));}
    void Train(int trials){
        Core.Snapshot();
        int[] walks={0,14,17,20,17},jumps={0,90,100,110,125};
        int[] scores=new int[walks.Length];
        using(var log=new StreamWriter(Path.Combine(folder,"search.csv"))){
            log.AutoFlush=true;
            log.WriteLine("trial,walk,jump,side,height,room,score");
            for(int t=0;t<trials;t++){
                Core.Restore();Step(9+17*t);Step(5,32);Step(60);
                if(Observe(pixels)!="street")throw new Exception("Street not found");
                int dir=side<0?Left:Right;
                Save("start-"+t);Core.CaptureDecision();
                for(int a=0;a<walks.Length;a++){
                    Core.RestoreDecision();
                    int height=0,inside=0;
                    long start=Core.Frames;
                    if(walks[a]>0)Step(walks[a],dir);
                    if(jumps[a]>0)Step(jumps[a],Up);
                    while(Core.Frames-start<520){
                        int elapsed=(int)(Core.Frames-start);
                        if(elapsed<310)Step(12,dir,Up);else Step(12,Up);
                        string scene=Observe(pixels);
                        if(scene=="street" && y>=0 && 380-y>height){
                            height=380-y;
                            if(height>=200 && height<240)Save("climb-"+t+"-"+a);
                        }
                        inside=scene=="room" || scene=="dogs" || scene=="shelf" || scene=="bird" || scene=="cheese" || scene=="hearts" || scene=="fishbowl" || scene=="aquarium"?inside+1:0;
                        if(inside>=4){Save("room-"+t+"-"+a);break;}
                    }
                    int score=(inside>=4?1000:0)+Math.Min(250,height);
                    scores[a]+=score;
                    log.WriteLine(string.Join(",",t,walks[a],jumps[a],dir,height,inside>=4,score));
                }
            }
        }
        int best=Array.IndexOf(scores,Max(scores));
        File.WriteAllText(Path.Combine(folder,"opening.txt"),walks[best]+","+jumps[best]+Environment.NewLine);
    }
    static int Max(int[] a){int n=0;foreach(int v in a)n=Math.Max(n,v);return n;}
    long descendUntil;
    public int[] WindowMove(int dx,int dy){
        if(Core.Frames<descendUntil)return new int[0];
        if(dy>=34 && Math.Abs(dx)<44){
            descendUntil=Core.Frames+30;
            return Math.Abs(dx)<18?new[]{Down}:new[]{dx>0?Right:Left,Down};
        }
        if(Math.Abs(dy)<=30 && Math.Abs(dx)>=16)return new[]{dx>0?Right:Left};
        if(Math.Abs(dx)<24)return dy>10?new int[0]:new[]{Up};
        if(dy>30)return new[]{dx>0?Right:Left};
        return new[]{dx>0?Right:Left,Up};
    }
    int[] AimAtWindow(int fallback){
        if(Core.Frames<jumpUntil)return directions[jumpKey];
        if(Core.Frames<descendUntil)return new int[0];
        if(windows==0 || x<0 || y>235)return new[]{fallback,Up};
        int dx,vertical;
        WindowNet.Target(x,y,windows,out dx,out vertical);
        int learned=Match(dx,vertical);
        if(neural!=null){
            double score;
            int action=neural.Choose(x,y,dx,vertical,streetMotion,out score);
            if(score>=.35)learned=action;
            if(OnlineWindows && trialKey<0)learned=BeginWindowTrial(dx,vertical,action);
        }
        if(learned>=0){
            jumpKey=learned;jumpUntil=Core.Frames+24;
            return directions[learned];
        }
        return WindowMove(dx,vertical);
    }
    int[] Swim(int t){
        int count=0,sx=0,sy=0;
        // The cat is the only tall black or blue sprite in the tank.
        for(int j=4;j<392;j+=2)for(int i=4;i<636;i+=2)
            if((Color(i,j)&0xffff55)==0 && Color(i,j)==Color(i,j+4) && Color(i,j)==Color(i+2,j+2)){
                count++;sx+=i;sy+=j;
            }
        if(count==0){
            // Use medians because two nearby fish can mimic a tall sprite.
            var xs=new System.Collections.Generic.List<int>();
            var ys=new System.Collections.Generic.List<int>();
            for(int j=18;j<386;j+=2)for(int i=8;i<632;i+=2){
                if(Color(i,j)!=0xaa00aa)continue;
                for(int offset=-8;offset<=8;offset+=2){
                    if(Color(i+offset,j+12)==0xaa00aa && Color(i+offset/2,j+6)==0xaa00aa){
                        xs.Add(i);ys.Add(j+6);break;
                    }
                }
            }
            if(xs.Count>=3){
                xs.Sort();ys.Sort();
                sx=xs[xs.Count/2];sy=ys[ys.Count/2];count=1;
            }
        }
        if(count==0)return new[]{Up};
        x=sx/count;y=sy/count;
        if(t%250>185 && y>20)return new[]{Up};
        int tx=320,ty=0,best=int.MaxValue;
        for(int j=26;j<396;j+=4)for(int i=0;i<636;i+=4)
            if(Color(i,j)==0xaa00aa && Color(i+2,j)==0xaa00aa && (Math.Abs(i-x)>24 || Math.Abs(j-y)>13)){
                int distance=Math.Abs(i-x)+Math.Abs(j-y);
                if(distance<best){best=distance;tx=i;ty=j;}
            }
        if(Math.Abs(x-tx)<12)return new[]{ty>y?274:Up};
        return new[]{tx>x?Right:Left,ty>y?274:Up};
    }
    void Play(int frames,string model){
        LoadDogs();LoadWindows();LoadPolicy("shelf");LoadPolicy("bird");LoadPolicy("cheese");LoadPolicy("hearts");LoadTank();
        int walk=17,jump=100;
        if(File.Exists(model)){
            string[] values=File.ReadAllText(model).Trim().Split(',');
            walk=int.Parse(values[0]);jump=int.Parse(values[1]);
            if(walk<0 || walk>120 || jump<0 || jump>240)throw new FormatException("Invalid opening");
        }
        Step(60);Step(5,32);Step(60);
        if(OnlineWindows)BeginLearning();
        long start=Core.Frames,phase=start;
        int[] walks={walk,17,14,17},jumps={jump,100,90,125};
        long lastWindow=-500;
        bool edge=false,binStart=false;
        int[] pair=null;
        long lastEdge=-900;
        int dir=Right;string last="";int rooms=0,stuck=0,attempt=0;
        using(var log=new StreamWriter(Path.Combine(folder,"play.csv"))){
            log.WriteLine("frame,scene,x,y,windows,keys");
            while(!stopped && (view!=null || Core.Frames-start<frames)){
                string scene=Observe(pixels);
                streetMotion.Observe(scene,x,y,Core.Frames);
                if(OnlineWindows)LearnOutcome(scene);
                int t=(int)(Core.Frames-phase);
                if(scene!=last){
                    ResetEvasion();
                    if((scene=="tally" || scene=="bonus") && view==null)Save(scene+"-"+(Core.Frames-start));
                    if(scene=="street"){dir=side<0?Left:Right;phase=Core.Frames;t=0;}
                    if(scene=="room" || scene=="dogs" || scene=="shelf" || scene=="bird" || scene=="cheese" || scene=="hearts" || scene=="fishbowl" || scene=="aquarium"){rooms++;phase=Core.Frames;t=0;}
                    last=scene;
                }
                if(Collect){
                    if(scene=="street" && side!=0 && Core.Frames-lastEdge>=900){
                        string label="edge-"+(Core.Frames-start);
                        Save(label);Core.SavePractice(Path.Combine(folder,label+".gz"));
                        lastEdge=Core.Frames;
                    }
                    if(scene=="street" && x>=0 && y>0 && y<210 && windows!=0 && Core.Frames-lastWindow>=800 && Core.Frames>=descendUntil){
                        Core.SavePractice(Path.Combine(folder,"window-"+(Core.Frames-start)+".gz"));
                        Save("window-"+(Core.Frames-start));
                        lastWindow=Core.Frames;
                    }
                    if((scene=="street" && y>0 && y<210 && !File.Exists(Path.Combine(folder,"rope.gz"))))Core.SavePractice(Path.Combine(folder,"rope.gz"));
                    if((scene=="room" || scene=="dogs" || scene=="shelf" || scene=="bird" || scene=="cheese" || scene=="hearts" || scene=="fishbowl" || scene=="aquarium") && t==(scene=="aquarium"?0:36))
                        Core.SavePractice(Path.Combine(folder,scene+"-"+(Core.Frames-start)+".gz"));
                    if(!Compact && scene!="street" && scene!="other" && t%30==0)Save("sample-"+(Core.Frames-start));
                    if(!Compact && scene=="other" && (Core.Frames-start)%20<6)Save("other-"+(Core.Frames-start));
                }
                int[] keys=new int[0];int ticks=6;
                if(scene=="street"){
                    if(t>310 && side!=0){dir=side>0?Right:Left;t=0;phase=Core.Frames;}
                    if(y>300 && t>520)stuck++;else stuck=0;
                    if(stuck>=8){dir=x>320?Left:Right;t=0;phase=Core.Frames;stuck=0;}
                    if(t==0){
                        int slot=attempt++%walks.Length;
                        walk=walks[slot];jump=jumps[slot];
                        binStart=UseBins && side!=0 && EdgeHold==0;
                        pair=binStart && UsePairs?BinPair(dir==Right):null;
                        if(binStart){walk=pair==null?BinWalk(dir==Right,walk):PairWalk(dir==Right,walk);jump=110;}
                        edge=EdgeHold>0 && side!=0;
                        if(edge){walk=EdgeHold;jump=54;}
                    }
                    if(edge && t<walk){keys=new[]{dir==Right?Left:Right};ticks=walk-t;}
                    else if(edge && t<walk+jump){keys=new[]{dir,Up};ticks=walk+jump-t;}
                    else if(t<walk){keys=new[]{dir};ticks=walk-t;}
                    else if(Guide && pair!=null && t<walk+jump+186)keys=ClimbPair(pair,t-walk,jump);
                    else if(t<walk+jump){keys=new[]{Up};ticks=walk+jump-t;}
                    else if(Core.Frames<jumpUntil)keys=directions[jumpKey];
                    else if(Core.Frames<descendUntil)keys=new int[0];
                    else if(windows!=0 && y>=0 && y<210)keys=AimAtWindow(dir);
                    else if(pair!=null && t<walk+jump+186)keys=new[]{pair[1]>pair[0]?Right:Left,Up};
                    else if(t<310){keys=new[]{dir,Up};ticks=binStart?6:12;}
                    else if(t<520){keys=new[]{Up};ticks=binStart?6:12;}
                    else keys=AimAtWindow((t/150)%2==0?Left:Right);
                }else if(scene=="dogs")keys=DogMove(t);
                else if(scene=="room" || scene=="shelf" || scene=="bird" || scene=="cheese" || scene=="hearts")keys=RoomMove(scene,t);
                else if(scene=="fishbowl")keys=t<70?new[]{274}:new[]{(t/90)%2==0?Right:Left,Up};
                else if(scene=="aquarium")keys=tankPolicy==null?Swim(t):Dive(t,tankPolicy);
                else if(scene=="title" && t>300){
                    Step(5,32);Step(35);Step(5,110);Step(35);Step(5,107);Step(60);Step(5,32);Step(60);
                    phase=Core.Frames;last="";continue;
                }
                if(AvoidHound && (scene=="street" || HasBroom(scene))){
                    var adjusted=EvadeIfNeeded(keys,scene=="street");
                    if(adjusted!=keys){ticks=scene=="street"?EscapeTicks():6;keys=adjusted;}
                }
                log.WriteLine(string.Join(",",Core.Frames-start,scene,x,y,windows,string.Join("+",keys)));
                if(view==null && t==0 && scene!="other" && (!Compact || scene!="street"))Save(scene+"-"+(Core.Frames-start));
                Step(ticks,keys);
            }
        }
        Save("end");Console.WriteLine("Room transitions: "+rooms);
    }
    public static void Run(string local,string folder,bool watch,bool train,int trials,int frames,string model){
        var bot=new Cat{folder=folder};
        Core.Start(local,"CAT.EXE",3000);
        try{
            using(bot.view=watch?new FrameWindow("Alley Cat | AI Games | Kitten"):null){
                bot.Step(300);if(bot.stopped)return;
                bot.Step(5,32);bot.Step(35);bot.Step(5,110);bot.Step(35);bot.Step(5,107);
                if(bot.stopped)return;
                if(train)bot.Train(trials);else bot.Play(frames,model);
            }
        }finally{Core.Close();}
    }
}
