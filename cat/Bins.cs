using System;
using System.IO;
using System.Collections.Generic;
public partial class Cat {
    public static bool UseBins,UsePairs,Guide;
    int[] ClimbPair(int[] pair,int elapsed,int rise){
        if(y>=0 && y<210 && windows!=0 || Core.Frames<jumpUntil)return AimAtWindow(pair[1]>pair[0]?Right:Left);
        if(y>=0 && y<210)return new[]{x<320?Right:Left};
        if(elapsed<rise && (x<0 || Math.Abs(x-pair[0])<34 || y>=320))return directions[1];
        if(y>=220 && y<300 && Math.Abs(x-pair[1])<26)return directions[1];
        return directions[pair[1]>pair[0]?6:5];
    }
    public static int EdgeHold;
    public int[] Bins(){
        var lids=new List<int>();
        for(int i=4;i<588;i+=2){
            int votes=0;
            for(int j=312;j<=360;j+=4){
                if(Color(i,j)==0xaaaaaa && Color(i+48,j)==0xaaaaaa)votes++;
            }
            if(votes<8)continue;
            int top=Color(i,296)==0xaaaaaa && Color(i+48,296)==0xaaaaaa?288:304;
            lids.Add(i+24);lids.Add(top);i+=48;
        }
        return lids.ToArray();
    }
    public bool Occupied(int center,int top){
        int gray=0,purple=0;
        for(int i=center-22;i<=center+2;i+=2)for(int j=top-8;j<=top+12;j+=2){
            int c=Color(i,j);
            if(c==0xaaaaaa)gray++;
            if(c==0xaa00aa)purple++;
        }
        return gray>=32 && purple>=28;
    }
    public int[] BinPair(bool left){
        var lids=Bins();
        int best=int.MaxValue;
        int[] pair=null;
        for(int i=0;i<lids.Length;i+=2){
            if(lids[i+1]!=304 || Occupied(lids[i],304))continue;
            for(int j=0;j<lids.Length;j+=2){
                if(lids[j+1]!=288 || Occupied(lids[j],288))continue;
                int gap=lids[j]-lids[i];
                if(Math.Abs(gap)>96)continue;
                int distance=left?lids[i]:640-lids[i];
                int cost=distance+((gap>0)==left?0:80);
                if(cost>=best)continue;
                best=cost;pair=new[]{lids[i],lids[j]};
            }
        }
        return pair;
    }
    public int PairWalk(bool left,int fallback){
        var pair=BinPair(left);
        if(pair==null)return fallback;
        int distance=left?pair[0]:640-pair[0];
        return Math.Max(9,(distance-6)/5);
    }
    public int BinWalk(bool left,int fallback){
        int[] lids=Bins();
        int distance=1000,best=1000;
        for(int i=0;i<lids.Length;i+=2){
            int d=left?lids[i]:640-lids[i];
            if(Occupied(lids[i],lids[i+1]))continue;
            int cost=d+(lids[i+1]==304?32:0);
            if(d<=170 && cost<best){best=cost;distance=d;}
        }
        return best==1000?fallback:Math.Max(9,(distance-6)/5);
    }
    public static void TestBins(string local,string folder,int trials,bool landing,bool route,bool validate,string file){
        var b=new Cat{folder=folder};
        Core.Start(local,"CAT.EXE",3000);
        try{
            if(WindowModel!=null)b.LoadWindows();
            b.Step(300);
            if(string.IsNullOrEmpty(file)){
                b.Step(5,32);b.Step(35);b.Step(5,110);b.Step(35);b.Step(5,107);
                Core.Snapshot();
            }else{
                Core.LoadPractice(file);
                for(int t=0;t<300;t+=3){
                    b.Step(3);b.ReadHound();
                    if(b.Observe(b.pixels)=="street" && b.side!=0 && !b.Fighting)break;
                }
                b.Save("ground");
                if(b.side==0 || b.Fighting)throw new InvalidDataException("No live edge start");
                Core.Snapshot();
            }
            if(Collect)File.WriteAllText(Path.Combine(folder,"play.csv"),"frame,scene,x,y,windows,keys"+Environment.NewLine);
            using(var log=new StreamWriter(Path.Combine(folder,"bins.csv"))){
                log.WriteLine("trial,side,lids,method,walk,firstRope,room");
                log.AutoFlush=true;
                for(int n=0;n<trials;n++){
                    if(File.Exists(Path.Combine(folder,"STOP")))break;
                    Core.Restore();
                    if(string.IsNullOrEmpty(file)){b.Step(9+17*(validate?n+8:n));b.Step(5,32);b.Step(60);}
                    else if(n>0)b.Step(n*6);
                    if(b.Observe(b.pixels)!="street")throw new InvalidDataException("street");
                    bool left=b.side>=0;
                    int dir=left?Right:Left,walk=UsePairs?b.PairWalk(left,20):b.BinWalk(left,20);
                    int[] pair=UsePairs?b.BinPair(left):null;
                    string lids=string.Join("/",b.Bins());
                    b.Save("layout-"+n);Core.CaptureDecision();
                    int count=validate?2:route?8:landing?7:10;
                    for(int i=0;i<count;i++){
                        int method=(i+n)%count;
                        int steps=new[]{20,walk,walk+5,90,54,90,90,90,90,90}[method];
                        int rise=110;
                        if(route && method>0){
                            steps=walk;
                            rise=50+12*(method-1);
                            if(!validate && UsePairs && !string.IsNullOrEmpty(file)){steps=Math.Max(1,walk+4*(method-4));rise=110;}
                        }
                        if(validate && method==1)rise=110;
                        if(landing && method>0)steps=90;
                        Core.RestoreDecision();
                        b.jumpUntil=b.descendUntil=0;
                        bool guide=Guide && pair!=null && route && method>0;
                        if(guide)b.Step(steps,dir);
                        else if(landing && method>0){b.Step(steps,left?Left:Right);b.Step(54,dir,Up);}
                        else if(route || method<3){b.Step(steps,dir);b.Step(rise,Up);
                            if(route && n<2)b.Save("rise-"+n+"-"+method);
                        }
                        else {
                            b.Step(steps,left?Left:Right);
                            int steer=method<5?54:6*(method-4);
                            b.Step(steer,dir,Up);
                            if(steer<54)b.Step(54-steer,Up);
                            if(n<2)b.Save("land-"+n+"-"+method);
                        }
                        int inside=0,rope=0,consecutive=0;
                        bool captured=false;
                        for(int t=guide?steps:steps+((route || (landing?method==0:method<3))?rise:54);t<520;t+=6){
                            string scene=b.Observe(b.pixels);
                            if(validate && method==1 && t<=268)b.Save("path-"+n+"-"+t);
                            consecutive=scene=="street" && b.y>10 && b.y<210?consecutive+1:0;
                            if(consecutive>=3 && rope==0){
                                rope=t;
                                if(!string.IsNullOrEmpty(file))b.Save("climb-"+n+"-"+method);
                            }
                            if(Collect && !captured && scene=="street" && b.x>=0 && b.y>10 && b.y<210 && b.windows!=0){
                                int id=n*10000+method*1000+t;
                                string key="window-"+id;
                                b.Save(key);Core.SavePractice(Path.Combine(folder,key+".gz"));
                                File.AppendAllText(Path.Combine(folder,"play.csv"),string.Join(",",id,scene,b.x,b.y,b.windows,"")+Environment.NewLine);
                                captured=true;
                            }
                            inside=IsRoom(scene)?inside+1:0;
                            if(inside>=4){if(validate || !string.IsNullOrEmpty(file))b.Save("entry-"+n+"-"+method);break;}
                            if(guide && scene=="street" && t<steps+rise+186)b.Step(6,b.ClimbPair(pair,t-steps,rise));
                            else if(scene=="street" && (Core.Frames<b.jumpUntil || (b.windows!=0 && b.y>=0 && b.y<210)))b.Step(6,b.AimAtWindow(dir));
                            else if(landing && method>0 && t<144+new[]{0,48,96,144,48,96,144}[method]){
                                if(method<=3)b.Step(6,Up);
                                else b.Step(6,left?Left:Right,Up);
                                if(n==0 && (t==162 || t==186 || t==222))b.Save("lift-"+method+"-"+t);
                            }
                            else if(t<steps+rise+186 && route && method>0 && pair!=null)b.Step(6,pair[1]>pair[0]?Right:Left,Up);
                            else if(t<310)b.Step(6,dir,Up);
                            else b.Step(6,Up);
                        }
                        log.WriteLine(string.Join(",",n,dir,lids,method,steps,rope,inside>=4?1:0));
                    }
                }
            }
        }finally{Core.Close();}
    }
}
