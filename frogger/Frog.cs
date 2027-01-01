using System;
using System.IO;
using System.Collections.Generic;

public partial class Frog {
    public static bool Edge,Precision,SaveBoards;
    public static string LoadBoard;
    public static bool Recover,WaitTraffic,Rhythm,Diversify,Later,Snake,Margin,Ride,ExploreStart;
    public static int StartStage=2;
    int stage=1;
    const int Up=97,Left=39,Right=96,Red=0xaa0000;
    readonly int[] pixels=new int[640*400];
    readonly List<int> shape=new List<int>();
    static int Y(int lane){return 364-28*lane;}
    int Color(int x,int y){return pixels[y*640+x]&0xffffff;}
    // Sample the labels directly from the user's running game.
    readonly int[] hud=new int[7*48];
    void Learn(){
        int k=0;
        for(int y=384;y<398;y+=2){
            for(int x=512;x<592;x+=2)hud[k++]=Color(x,y);
            for(int x=368;x<384;x+=2)hud[k++]=Color(x,y);
        }
        for(int j=-12;j<=12;j+=2)for(int i=-14;i<=14;i+=2)
            if(Color(334+i,364+j)==Red)shape.Add(j*640+i);
        if(shape.Count<75)throw new Exception("Starting frog missing");
    }
    int Find(int lane){
        int best=shape.Count*9/10,found=-1;
        for(int x=14;x<626;x+=2){
            int pos=640*Y(lane)+x;
            if((pixels[pos]&0xffffff)!=Red)continue;
            int n=0;
            foreach(int offset in shape)if((pixels[pos+offset]&0xffffff)==Red)n++;
            if(n>best){found=x;best=n;}
        }
        return found;
    }
    // Signed pixels per DOS frame on the first board. Rows 0 and 6 are safe.
    static readonly double[] Speed={0,-1.7,1.7,-1.7,6.8,-6.8,0,-6.8,3.4,6.8,-6.8,3.4};
    // Measured on the third field. The short logs and turtles change speed
    // independently of the vehicles. Keep these estimates opt-in.
    static readonly double[] Third={0,-2.5,2.5,-2.5,10,-5,0,-2.5,2.5,10,-2.5,5};
    static readonly int[] ThirdDrift={0,0,-6,0,24,18};
    int Shift(int i){return Later && stage==3?ThirdDrift[i]:Drift[i];}
    double Velocity(int lane){
        if(Later && stage==3)return Third[lane];
        return lane==5 && TrackTraffic?truckSpeed:Speed[lane];
    }
    bool Surface(int lane,int x){
        if(x<0 || x>=640)return false;
        int n=0;
        for(int j=-10;j<=10;j+=2){
            int c=Color(x,Y(lane)+j);
            if(lane==7 || lane==10){if(c==0x00aa00)n++;}
            else if(c!=0)n++;
        }
        return n>=(lane==7 || lane==10?5:2);
    }
    // Estimate truck speed from the displacement of the same lane, comparing
    // both normal and slow traffic over eight consecutive emulated frames.
    public static bool TrackTraffic;
    readonly bool[] trucks=new bool[640];
    int truckTime=-100,truckReady;
    double truckSpeed=-6.8;
    void Traffic(int now){
        int dt=now-truckTime;
        if(dt<8)return;
        var line=new bool[640];
        for(int i=0;i<640;i+=2)line[i]=Surface(5,i);
        if(dt==8){
            int best=640,shift=0;
            for(int offset=18;offset<=70;offset+=2){
                int wrong=0,seen=0;
                for(int x=20;x<544;x+=2){
                    if(trucks[x+offset]!=line[x])wrong++;
                    if(line[x])seen++;
                }
                if(seen>=12 && wrong<best){best=wrong;shift=offset;}
            }
            if(best<12)truckSpeed=shift<42?-3.4:-6.8;
        }
        Array.Copy(line,trucks,640);
        truckTime=now;
    }
    bool Clear(int x,int lane,int ticks){
        double velocity=Velocity(lane);
        int a=x-(int)Math.Round(velocity*ticks);
        if(lane<6){
            int b=x-(int)Math.Round(velocity*(ticks+4));
            if(Margin && stage==2 && lane>=4){
                // Bound the uncertainty in how long the preceding jumps take.
                a=x-(int)Math.Round(velocity*(ticks-2));
                b=x-(int)Math.Round(velocity*(ticks+6));
            }
            for(int i=Math.Min(a,b)-15;i<=Math.Max(a,b)+15;i+=2)
                if(i<0 || i>=640 || Surface(lane,i))return false;
            return true;
        }
        // Newly entering logs on the far left cannot be seen in advance.
        if(lane==9 && a<6){
            if(!Edge)return true;
            // Do not assume a log will arrive from outside the screen.
            // A visible tail at the left edge still supports the jump.
            return Surface(9,8) && Surface(9,20);
        }
        int count=0;
        for(int i=a-10;i<=a+10;i+=2)if(Surface(lane,i))count++;
        return count>=7;
    }
    int target=320,streak,homes,visits;
    int lastMask=-1,sameMask,launchShift;
    static readonly int[] Centers={320,208,432,96,544};
    int Occupied(){
        int flags=0;
        for(int i=0;i<Centers.Length;i++){
            int n=0;
            for(int j=12;j<=36;j+=2)for(int dx=-16;dx<=16;dx+=2)
                if(Color(Centers[i]+dx,j)==0xaa00)n++;
            if(n>80)flags|=1<<i;
        }
        return flags;
    }
    static int Bits(int value){int n=0;while(value>0){n+=value&1;value>>=1;}return n;}
    void SelectHome(){
        homes=Occupied();
        if(Diversify){
            sameMask=homes==lastMask?sameMask+1:0;
            lastMask=homes;
            launchShift=(sameMask%4==1?-12:sameMask%4==2?12:sameMask%4==3?-24:0);
            var choices=new List<int>();
            for(int j=0;j<Centers.Length;j++)if((homes&(1<<j))==0)choices.Add(Centers[j]);
            if(choices.Count>0)target=choices[sameMask%choices.Count];
        }else for(int i=0;i<Centers.Length;i++)if((homes&(1<<i))==0){target=Centers[i];break;}
    }
    // Approximate cumulative drift at successive take-offs across the river.
    static readonly int[] Drift={0,0,-16,-12,12,4};
    int Choose(int x,int lane){
        int takeoff=Later && stage==3?Math.Max(70,Math.Min(500,target-36)):Math.Max(84,Math.Min(480,target-18));
        if(Precision && target==96)takeoff=70;
        if(Diversify)takeoff=Math.Max(81,Math.Min(504,takeoff+launchShift));
        if(lane==6 && Math.Abs(x-takeoff)>6)return x>takeoff?Left:Right;
        if(lane==11){
            // The last log drifts right. Take the next open slot if we overshot.
            int slot=1000;
            for(int i=0;i<Centers.Length;i++){
                int c=Centers[i];
                if((homes&(1<<i))!=0 || c<x-6 || c>=slot)continue;
                int red=0;
                for(int j=14;j<=32;j+=2)for(int dx=-16;dx<=16;dx+=2)
                    if(Color(c+dx,j)==Red)red++;
                if(red<24)slot=c;
            }
            if(slot<1000)target=slot;
            else return Left;
            return x<target-10?0:Up;
        }
        if(lane==0 || lane==6){
            for(int i=1;i<=5;i++){
                if(!Clear(x+(lane==6?Shift(i):0),lane+i,2+5*(i-1)))return 0;
            }
        }
        return Up;
    }
    // The patterned median has no black pixels until the snake enters.
    // Infer direction from successive sightings before leaving the road.
    int snakeX=-1,snakeFrame=-100,sign;
    void TrackSnake(int t){
        int sum=0,n=0;
        for(int y=184;y<=204;y+=2)for(int x=0;x<640;x+=2){
            if(Color(x,y)==0){sum+=x;n++;}
        }
        if(n<8 || n>95)return;
        int center=sum/n;
        if(t-snakeFrame>15 || Math.Abs(center-snakeX)>70)sign=0;
        else if(Math.Abs(center-snakeX)>=3)sign=Math.Sign(center-snakeX);
        snakeFrame=t;snakeX=center;
    }
    bool NearSnake(int t,int x,int look){
        if(t-snakeFrame>10)return false;
        int dist=(x-snakeX);
        return Math.Abs(dist)<42 || (dist*sign>0 && Math.Abs(dist)<42+look*2.7);
    }
    int Opportunity(int t,int x){
        bool danger=NearSnake(t,x,12);
        // Prefer a home that can be reached by riding the top log right.
        int slot=1000;
        for(int i=0;i<Centers.Length;i++){
            int c=Centers[i];
            if((homes&(1<<i))==0 && c>=x+12 && c<slot)slot=c;
        }
        if(slot==1000 || slot>x+175)return -1;
        if(!Clear(x,7,2) || !Clear(x+Shift(2),8,7))return -1;
        int gaps=0;
        for(int i=3;i<=5;i++)if(!Clear(x+Shift(i),6+i,2+5*(i-1)))gaps++;
        if(gaps==0 || (danger && gaps==1) || (Ride && gaps<=2)){
            target=slot;
            return Up;
        }
        return -1;
    }
    bool GameOver(){
        // The text box replaces the patterned strip in the middle.
        int dark=0,letters=0;
        for(int y=192;y<=204;y+=2)for(int x=256;x<384;x+=2){
            int c=Color(x,y);
            if(c==0)dark++;
            if(c==0xaa5500)letters++;
        }
        if(dark<=230 || letters<=30)return false;
        // A stage announcement can cover the same strip. Verify "Frogs" and
        // a zero reserve against the initial label and leading zero of score.
        int k=0,mismatch=0;
        for(int y=384;y<398;y+=2){
            for(int x=512;x<592;x+=2)if(Color(x,y)!=hud[k++])mismatch++;
            for(int x=624;x<640;x+=2)if(Color(x,y)!=hud[k++])mismatch++;
        }
        return mismatch<=2;
    }
    void Play(string dir,bool watch,int frames){
        FrameWindow window=watch?new FrameWindow("Frogger | AI Games"):null;
        int next=0,previous=-1,lost=0;
        int peak=0,crossings=0,clears=0,games=1;
        bool over=false;
        int filled=0,predicted=0,launchAfter=0;
        bool checkpoint=false;
        int savedMask=0,savedStage=1,retries=0,origin=334;
        var random=new Random(73+stage);
        if(!string.IsNullOrEmpty(Model)){
            net=new ActionValues(Width,24,1,84);
            net.Load(Model,Schema);
        }
        using(var data=Samples?new StreamWriter(Path.Combine(dir,"samples.csv")):null)
        using(var log=watch?null:new StreamWriter(Path.Combine(dir,"play.csv"))){
            if(data!=null){
                data.Write("visit,frame,target,x,planned,high,success");
                for(int i=0;i<Width;i++)data.Write(",v"+i);
                data.WriteLine();data.AutoFlush=true;
            }
            if(log!=null)log.WriteLine("frame,lane,x,key,target,homes");
            for(int t=0;watch || t<frames;t++){
                Core.Run();Core.Copy(pixels);
                if(watch && !window.Present(pixels))return;
                if(t<next)continue;
                int x=-1,lane=-1;
                for(int l=0;l<=11;l++){
                    x=Find(l);
                    if(x>=0){lane=l;break;}
                }
                // During redraw a turtle may hide the frog for several frames.
                // Keep the five-frame rhythm for the middle four hops only.
                if(Rhythm && predicted>6 && predicted<11 && lane<0){
                    lane=predicted;
                    x=-1;
                }
                predicted=0;
                if(lane<0){
                    if(previous==11 && Occupied()==31){
                        if(++filled==2){
                            peak=5;crossings++;clears++;stage++;
                            if(log!=null){Core.Save(Path.Combine(dir,"complete.png"));log.WriteLine(t+",12,"+target+",0,"+target+",31");}
                        }
                    }
                    if(lost>10 && GameOver()){
                        if(!over && log!=null)log.WriteLine(t+",-1,-1,0,"+target+","+homes);
                        over=true;
                    }
                    if(lost>80 && lost%60==0 && (over || lost>=300)){
                        Core.Tap(32);t+=3;
                    }
                    if(!watch && lost==0 && previous>=0)Core.Save(Path.Combine(dir,"lost"+previous+".png"));
                    lost++;continue;
                }
                if(Recover && lane==0 && previous!=0){
                    int mask=Occupied();
                    if(checkpoint && stage==savedStage && (mask&~savedMask)==0){
                        log.WriteLine(t+",-2,-1,0,"+target+","+savedMask);
                        retries++;
                        Core.Restore();
                        int wait=random.Next(10,360);
                        if(ExploreStart)origin=334+12*random.Next(-11,11);
                        Core.Tick(wait);t+=wait+2;
                        previous=-1;lost=0;over=false;streak=0;homes=savedMask;
                        checkpoint=false;
                        continue;
                    }
                    if(!checkpoint && retries>0 && mask==savedMask && stage==savedStage){
                        checkpoint=true;
                    }else{
                        retries=0;origin=334;
                        Core.Snapshot();checkpoint=true;savedMask=mask;savedStage=stage;
                    }
                }
                lost=0;
                if(lane==0 && over){games++;stage=1;over=false;homes=0;previous=-1;}
                if(lane==6 && previous!=6){SelectHome();visits++;probes=0;peak=Math.Max(peak,Bits(homes));
                    if(Recover && retries>0 && stage<3)launchAfter=t+random.Next(30,1200);}
                if(lane==0 && previous!=0){
                    if(SaveBoards && stage>1){
                        string path=Path.Combine(dir,"board-"+stage+".gz");
                        if(!File.Exists(path)){
                            Core.SavePractice(path);
                            Core.Save(path+".png");
                        }
                    }
                    int occupied=Occupied();
                    filled=0;
                    if((occupied&~homes)!=0){crossings++;peak=Math.Max(peak,Bits(occupied));}
                    homes=occupied;
                    if(log!=null)Core.Save(Path.Combine(dir,"status"+homes+".png"));
                }
                if(lane==0 && TrackTraffic){
                    if(previous!=0){truckTime=-100;truckReady=t+9;}
                    Traffic(t);
                }
                bool alert=Snake && stage>=3;
                if(alert && (lane==0 || lane==6))TrackSnake(t);
                int key=Choose(x,lane);
                if(Ride && stage>=3 && lane>=7 && lane<=10 && x>=0){
                    // Stay on the current support while the next one is absent.
                    if(!Clear(x,lane+1,2) && x>32 && x<608)key=0;
                }
                int opportunity=alert && lane==6?Opportunity(t,x):-1;
                if(lane==6 && (key==0 || key==Up))
                    key=t<launchAfter?0:Departure(t,x,key,data);
                if(opportunity==Up)key=Up;
                if(lane==0){
                    if(alert && NearSnake(t,x,48))key=0;
                    streak=key==Up?streak+1:0;
                    if(streak<3 || (WaitTraffic && t<truckReady))key=0;
                    if(ExploreStart && Math.Abs(origin-x)>6){
                        key=x>origin?Left:Right;
                        streak=0;
                    }
                }else streak=0;

                if(log!=null && (lane!=previous || key!=0 || t%50==0)){
                    log.WriteLine(t+","+lane+","+x+","+key+","+target+","+homes);
                    if(previous!=lane)Core.Save(Path.Combine(dir,"lane"+lane+".png"));
                }
                previous=lane;
                if(key!=0){
                    if(Rhythm && key==Up && lane>=6 && lane<10)predicted=lane+1;
                    Core.Press(key,true);
                    bool quick=Precision && lane==11 && key==Left;
                    for(int i=0;i<(quick?2:3);i++){
                        Core.Run();t++;
                        if(watch){Core.Copy(pixels);if(!window.Present(pixels))return;}
                    }
                    Core.Press(key,false);
                    next=t+(lane==11?1:2);
                }
            }
        }
        Console.WriteLine("visits="+visits+" crossings="+crossings+" peak="+peak+" clears="+clears+" games="+games);Core.Save(Path.Combine(dir,"end.png"));
    }
    public static void Run(string root,string dir,bool watch,int frames,int delay){
        Core.Start(root,"FROGGER.COM",800);
        try{
            Core.Tick(400);Core.Tap(32);Core.Tick(100);
            var bot=new Frog();
            Core.Copy(bot.pixels);bot.Learn();
            if(!string.IsNullOrEmpty(LoadBoard)){
                Core.LoadPractice(LoadBoard);
                bot.stage=StartStage;
            }
            Core.Tick(delay);
            bot.Play(dir,watch,frames);
        }finally{Core.Close();}
    }
}
