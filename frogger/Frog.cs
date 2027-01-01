using System;
using System.IO;
using System.Collections.Generic;

public class Frog {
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
    bool Clear(int x,int lane,int ticks){
        int a=x-(int)Math.Round(Speed[lane]*ticks);
        if(lane<6){
            int b=x-(int)Math.Round(Speed[lane]*(ticks+4));
            for(int i=Math.Min(a,b)-15;i<=Math.Max(a,b)+15;i+=2)
                if(i<0 || i>=640 || Surface(lane,i))return false;
            return true;
        }
        // Newly entering logs on the far left cannot be seen in advance.
        if(lane==9 && a<6)return true;
        int count=0;
        for(int i=a-10;i<=a+10;i+=2)if(Surface(lane,i))count++;
        return count>=7;
    }
    int target=320,streak,homes,visits;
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
        for(int i=0;i<Centers.Length;i++)if((homes&(1<<i))==0){target=Centers[i];break;}
    }
    // Approximate cumulative drift at successive take-offs across the river.
    static readonly int[] Drift={0,0,-16,-12,12,4};
    int Choose(int x,int lane){
        int takeoff=Math.Max(84,Math.Min(480,target-18));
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
                if(!Clear(x+(lane==6?Drift[i]:0),lane+i,2+5*(i-1)))return 0;
            }
        }
        return Up;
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
        int filled=0;
        using(var log=watch?null:new StreamWriter(Path.Combine(dir,"play.csv"))){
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
                if(lane<0){
                    if(previous==11 && Occupied()==31){
                        if(++filled==2){
                            peak=5;crossings++;clears++;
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
                lost=0;
                if(lane==0 && over){games++;over=false;homes=0;previous=-1;}
                if(lane==6 && previous!=6){SelectHome();visits++;peak=Math.Max(peak,Bits(homes));}
                if(lane==0 && previous!=0){
                    int occupied=Occupied();
                    filled=0;
                    if((occupied&~homes)!=0){crossings++;peak=Math.Max(peak,Bits(occupied));}
                    homes=occupied;
                    if(log!=null)Core.Save(Path.Combine(dir,"status"+homes+".png"));
                }
                int key=Choose(x,lane);
                if(lane==0){
                    streak=key==Up?streak+1:0;
                    if(streak<3)key=0;
                }else streak=0;

                if(log!=null && (lane!=previous || key!=0 || t%50==0)){
                    log.WriteLine(t+","+lane+","+x+","+key+","+target+","+homes);
                    if(previous!=lane)Core.Save(Path.Combine(dir,"lane"+lane+".png"));
                }
                previous=lane;
                if(key!=0){
                    Core.Press(key,true);
                    for(int i=0;i<3;i++){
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
            Core.Tick(delay);
            bot.Play(dir,watch,frames);
        }finally{Core.Close();}
    }
}
