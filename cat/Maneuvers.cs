using System;
using System.IO;
public partial class Cat {
    public static void Maneuvers(string local,string folder,string file){
        var b=new Cat{folder=folder};
        Core.Start(local,"CAT.EXE",3000);
        try{
            b.Step(300);
            if(file==null || file==""){
                b.Step(5,32);b.Step(35);b.Step(5,110);b.Step(35);b.Step(5,107);
                b.Step(60);b.Step(5,32);b.Step(60);
                Core.CaptureDecision();
                b.Save("origin");b.Observe(b.pixels);
                int outward=b.side<0?4:3;
                using(var log=new StreamWriter(Path.Combine(folder,"jumps.csv"))){
                    log.WriteLine("wait,action,t,x,y,scene");
                    log.AutoFlush=true;
                    foreach(int n in new[]{0,36,72,18,108,144,54,90}){
                        foreach(int a in n==0?new[]{0}:new[]{outward,0}){
                            Core.RestoreDecision();
                            if(n>0)b.Step(n,directions[a]);
                            for(int t=0;t<=108;t+=6){
                                if(t>0)b.Step(6,directions[outward==3?6:5]);
                                string scene=b.Observe(b.pixels);
                                if(t%24==0)b.Save(n+"-"+a+"-"+t);
                                log.WriteLine(string.Join(",",n,a,t,b.x,b.y,scene));
                            }
                        }
                    }
                }
                using(var log=new StreamWriter(Path.Combine(folder,"walk.csv"))){
                    log.WriteLine("walk,t,x,y,scene");
                    for(int walk=8;walk<=44;walk+=2){
                        Core.RestoreDecision();
                        b.Step(walk,outward==3?Right:Left);
                        for(int t=0;t<=150;t+=6){
                            if(t>0)b.Step(6,Up);
                            string scene=b.Observe(b.pixels);
                            if(t==0 || t==72 || t==108 || t==144)b.Save("walk-"+walk+"-"+t);
                            log.WriteLine(string.Join(",",walk,t,b.x,b.y,scene));
                        }
                    }
                }
            }else{
                Core.LoadPractice(file);
                foreach(int dir in new[]{0,4,3,6,5}){
                    Core.RestoreDecision();
                    for(int t=0;t<=360;t+=12){
                        b.Step(t==0?2:12,directions[t<=168?dir:0]);
                        b.Save(dir+"-"+t);
                    }
                }
            }
        }finally{Core.Close();}
    }
}
