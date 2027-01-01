using System;
using System.IO;

public static class Goose {
    static int[] frame = new int[640*400];
    static int Color(int x,int y){return frame[y*640+x]&0xffffff;}
    // Bright blue hull with a light cyan cockpit immediately above it.
    static int Ship(int previous){
        int best=0, center=-1;
        for(int x=84;x<=556;x+=4){
            int matches=0;
            for(int y=180;y<=316;y+=2){
                if(Color(x,y)==0x5555ff && Color(x,y-8)==0x55ffff)matches++;
            }
            int score=matches*20-Math.Abs(x-previous);
            if(matches>=2 && score>best){best=score;center=x;}
        }
        return center;
    }
    // A broad yellow patch distinguishes the collectible from bullets.
    static int Yellow(){
        for(int y=230;y>=24;y-=4)
            for(int x=80;x<=560;x+=4){
                if(Color(x,y)!=0xffff55)continue;
                int n=0;
                for(int dy=-6;dy<=6;dy+=2)
                    for(int dx=-10;dx<=10;dx+=2)
                        if(Color(x+dx,y+dy)==0xffff55)n++;
                if(n>=52)return x+4;
            }
        return -1;
    }
    public static void Run(string root,string dir,int frames,bool watch,bool straight){
        Core.Start(root,"GOOSE.EXE",3000);
        try{
            Core.Tick(150);
            Core.Press(32,true);
            using(var window=watch?new FrameWindow("Star Goose - pilot"):null)
            using(var log=watch?null:new StreamWriter(Path.Combine(dir,"pilot.csv"))){
                if(log!=null)log.WriteLine("frame,x,goal,steer");
                int prev=320,goal=320,until=0,steer=0;
                for(int t=0;watch || t<frames;t++){
                    Core.Run();
                    if(watch || t%3==0)Core.Copy(frame);
                    if(watch && !window.Present(frame))break;
                    if(t<120 || t%3!=0)continue;
                    int x=Ship(prev);
                    int delta=x<0?0:Math.Max(-18,Math.Min(18,x-prev));
                    if(x>=0)prev=x;
                    int yellow=Yellow();
                    if(!straight && yellow>=0){goal=yellow;until=t+90;}
                    if(t>=until)goal=320;
                    // Allow for lateral inertia after releasing a direction.
                    int predicted=x+delta*3;
                    int key=x<0 || Math.Abs(goal-predicted)<15?0:(goal<predicted?276:275);
                    if(key!=steer){
                        if(steer!=0)Core.Press(steer,false);
                        if(key!=0)Core.Press(key,true);
                        steer=key;
                    }
                    if(log!=null){
                        log.WriteLine("{0},{1},{2},{3}",t,x,goal,key);
                        if(t%150==0)Core.Save(Path.Combine(dir,"step"+t+".png"));
                    }
                }
                if(!watch)Core.Save(Path.Combine(dir,"end.png"));
            }
        }finally{Core.Close();}
    }
}
