using System;
using System.IO;
using System.IO.Compression;

// Evidence in the approach to a grave, not a classification of the killer.
// Use the original logged commands but re-evaluate vision with today's detector.
public partial class Digger {
    // Replay the original observations, without claiming that the suggested
    // commands would have produced the recorded subsequent frames.
    // Use the original undercut command to identify the exit and the next cell.
    public static void AuditMine(string dir){
        var b=new Digger();
        string[] actions=File.ReadAllLines(Path.Combine(dir,"play.csv"));
        int auditFrame=-3;
        var deaths=new System.Collections.Generic.List<int>();
        foreach(string line in File.ReadLines(Path.Combine(dir,"play-events.csv")))
            if(!line.StartsWith("frame,"))deaths.Add(int.Parse(line.Split(',')[0]));
        using(var src=new GZipStream(File.OpenRead(Path.Combine(dir,"play.frames.gz")),CompressionMode.Decompress))
        using(var log=new StreamWriter(Path.Combine(dir,"mines.csv"))){
            log.WriteLine("frame,x,y,bag,exit,second,blocked,nextGrave");
            for(int i=1;i<actions.Length;i++){
                if(!actions[i].Contains(",open_shaft,"))continue;
                int t=(i-1)*3;
                var row=actions[i].Split(',');
                if(int.Parse(row[0])!=t || row[8]!="Mine")throw new InvalidDataException("Mine action");
                while(auditFrame<t){
                    if(!Review.ReadFrame(src,b.map))throw new EndOfStreamException();
                    auditFrame+=3;
                }
                b.ReadMap();
                int bag=int.Parse(row[5]),via=bag+15,d=Col(int.Parse(row[1]))<bag%15?0:2;
                int exit=Next(via,d),after=exit<0?-1:Next(exit,d);
                bool blocked=after>=15 && b.bags[after-15];
                int grave=deaths.Find(g=>g>t);
                log.WriteLine(string.Join(",",t,row[1],row[2],bag,exit,after<15?-1:after-15,blocked,grave));
            }
        }
    }
    public static void AuditShot(string dir,int start,int end){
        var b=new Digger();
        Intercept=true;
        using(var src=new GZipStream(File.OpenRead(Path.Combine(dir,"play.frames.gz")),CompressionMode.Decompress))
        using(var actions=new StreamReader(Path.Combine(dir,"play.csv")))
        using(var log=new StreamWriter(Path.Combine(dir,"shots-"+start+"-"+end+".csv"))){
            actions.ReadLine();
            log.WriteLine("frame,x,y,direction,moving,enemyX,enemyY,vx,vy,projected,open,aligned,crossing,fire");
            for(int t=0;t<=end;t+=3){
                if(!Review.ReadFrame(src,b.map))throw new InvalidDataException("Short recording");
                string[] row=actions.ReadLine().Split(',');
                if(int.Parse(row[0])!=t)throw new InvalidDataException("Wrong action timestamp");
                if(t<start-30)continue;
                b.ReadMap();
                if(b.x<0 || row[8]=="Menu")continue;
                b.Track(t);
                if(t<start)continue;
                int d=b.heading=int.Parse(row[6]),here=Col(b.x)+15*Row(b.y);
                for(int i=0;i<b.enemies.Count;i++){
                    int e=b.enemies[i],a=e%320-b.x,c=e/320-b.y;
                    if(Math.Abs(a)+Math.Abs(c)>65)continue;
                    int ahead=a*dx[d]+c*dy[d];
                    int p=Col(b.x+ahead*dx[d])+15*Row(b.y+ahead*dy[d]);
                    bool open=b.tunnel[p] && !b.bags[p] && b.ClearShot(here,p);
                    log.WriteLine(string.Join(",",t,b.x,b.y,d,b.moving,e%320,e/320,b.velocityX[i],b.velocityY[i],
                        p,open,b.CanShoot(),b.CrossingShot(here,d),row[7]));
                }
            }
        }
    }
    public static void AuditDrop(string dir,int start,int end){
        var b=new Digger();
        FallingPath=true;
        using(var src=new GZipStream(File.OpenRead(Path.Combine(dir,"play.frames.gz")),CompressionMode.Decompress))
        using(var log=new StreamWriter(Path.Combine(dir,"drop-"+start+"-"+end+".csv"))){
            log.WriteLine("frame,x,y,overhead,rawGold,confirmedGold,side");
            for(int t=0;t<=end;t+=3){
                if(!Review.ReadFrame(src,b.map))throw new InvalidDataException("Short recording");
                if(t<start-90)continue;
                b.ReadMap();
                int raw=Array.IndexOf(b.gold,true);
                b.ConfirmGold();
                int side=-1;
                if(b.x>=0){
                    b.Track(t);
                    int here=Col(b.x)+15*Row(b.y);
                    b.NoteBag(here,t);
                    side=b.Dodge(here,t);
                }
                if(t>=start)log.WriteLine(string.Join(",",t,b.x,b.y,b.overhead,raw,Array.IndexOf(b.gold,true),side));
            }
        }
    }
    // Every emerald on a normal board exists at spawn. Report later detections
    // outside that set separately from cases of a legitimate gem being covered.
    public static void AuditTargets(string dir,int[] starts){
        var b=new Digger();
        bool[] initial=null;
        int[] empty=new int[150];
        bool[] cleared=new bool[150];
        using(var src=new GZipStream(File.OpenRead(Path.Combine(dir,"play.frames.gz")),CompressionMode.Decompress))
        using(var actions=new StreamReader(Path.Combine(dir,"play.csv")))
        using(var log=new StreamWriter(Path.Combine(dir,"outside.csv"))){
            log.WriteLine("frame,cell,selected,enemyDistance,playerDistance,visible,source");
            actions.ReadLine();
            for(int t=0;Review.ReadFrame(src,b.map);t+=3){
                var a=actions.ReadLine().Split(',');
                if(int.Parse(a[0])!=t)throw new InvalidDataException("Action timestamp");
                if(t<starts[0])continue;
                b.ReadMap();
                if(Array.IndexOf(starts,t)>=0){
                    if(b.remaining<10 || b.remaining!=int.Parse(a[3]))throw new InvalidDataException("Check board start");
                    initial=(bool[])b.gems.Clone();
                    Array.Clear(empty,0,150);Array.Clear(cleared,0,150);
                }
                int goal=a[8]=="Emerald" && a[10]!="unseen"?int.Parse(a[5]):-1;
                for(int g=0;g<150;g++){
                    if(b.x<0)continue;
                    if(initial[g] && !cleared[g]){
                        int k=(25+18*(g/15))*320+20+20*(g%15);
                        bool clear=!b.gems[g] && b.tunnel[g];
                        for(int j=-2;clear && j<=2;j++)for(int i=-2;i<=2;i++)
                            if(b.map[k+320*j+i]!=0){clear=false;break;}
                        empty[g]=clear?empty[g]+1:0;
                        if(empty[g]<4)continue;
                        cleared[g]=true;
                    }
                    if(!b.gems[g] && goal!=g)continue;
                    int x=20+20*(g%15),y=25+18*(g/15),distance=999;
                    foreach(int e in b.enemies)distance=Math.Min(distance,Math.Abs(e%320-x)+Math.Abs(e/320-y));
                    log.WriteLine(string.Join(",",t,g,goal==g?1:0,distance,b.x<0?-1:Math.Abs(b.x-x)+Math.Abs(b.y-y),b.gems[g]?1:0,initial[g]?"empty":"absent"));
                }
            }
        }
    }
    public static void AuditEyes(string dir,int end){
        var b=new Digger();
        bool original=DetectHobbins;
        try{
            using(var src=new GZipStream(File.OpenRead(Path.Combine(dir,"play.frames.gz")),CompressionMode.Decompress))
            using(var log=new StreamWriter(Path.Combine(dir,"eyes.csv"))){
                log.WriteLine("frame,x,y,ordinary,combined,extra");
                for(int t=0;t<=end;t+=3){
                    if(!Review.ReadFrame(src,b.map))throw new InvalidDataException("Short recording");
                    DetectHobbins=false;b.ReadMap();
                    var old=b.enemies.ToArray();
                    DetectHobbins=true;b.ReadMap();
                    var extra=new System.Collections.Generic.List<string>();
                    foreach(int e in b.enemies)if(Array.IndexOf(old,e)<0)extra.Add((e%320)+"_"+(e/320));
                    log.WriteLine(string.Join(",",t,b.x,b.y,old.Length,b.enemies.Count,string.Join("/",extra)));
                }
            }
        }finally{DetectHobbins=original;}
    }
    public static void IncidentLog(string root){
        PreciseBags=true;
        using(var log=new StreamWriter(Path.Combine(root,DetectHobbins?"incidents-eyes.csv":"incidents.csv"))){
            log.WriteLine("run,grave,x,y,lastControl,aim,command,fireAt,peakCrowd,nearestPixels,bagAt,bagRow,nearGemTicks,adviceAt,reversals,reason,target,gems,points,priorGrave,repeatCount");
            foreach(string row in File.ReadLines(Path.Combine(root,"comparison.csv"))){
                if(row.StartsWith("start,"))continue;
                string[] f=row.Split(',');
                string name=f[0]+"-"+f[3];
                new Digger().InspectGame(Path.Combine(root,name),name,log);
            }
        }
    }
    void InspectGame(string dir,string name,TextWriter log){
        int frame=-3,points=-1;
        var past=new System.Collections.Generic.List<int[]>();
        using(var src=new GZipStream(File.OpenRead(Path.Combine(dir,"play.frames.gz")),CompressionMode.Decompress))
        using(var actions=new StreamReader(Path.Combine(dir,"play.csv"))){
            actions.ReadLine();
            foreach(string line in File.ReadLines(Path.Combine(dir,"play-events.csv"))){
                if(line.StartsWith("frame,"))continue;
                var e=line.Split(',');
                int grave=int.Parse(e[0]),gx=int.Parse(e[2]),gy=int.Parse(e[3]);
                int last=-1,fireAt=-1,peak=0,near=999,bag=-1,by=-1,gem=0,advice=-1,prev=-1,turns=0;
                string aim="unknown",direction="?",why="unknown";int goal=-1,count=-1;
                while(frame<grave){
                    if(!Review.ReadFrame(src,map))throw new EndOfStreamException();
                    frame+=3;
                    string action=actions.ReadLine();
                    if(frame>grave-30)continue;
                    var a=action.Split(',');int score=int.Parse(a[13]);
                    if(score>=0 && score!=points){past.Clear();points=score;}
                    if(frame<grave-165)continue;
                    if(int.Parse(a[0])!=frame)throw new InvalidDataException("Action timestamp");
                    ReadMap();
                    if(frame<=grave-54){
                        for(int id=0;id<150;id++){
                            int y0=25+18*(id/15);
                            if(!bags[id] || Math.Abs(20+20*(id%15)-gx)>12 || y0>=gy-6 || gy-y0>90)continue;
                            bool clear=true;
                            for(int p=id+15;p<150 && 25+18*(p/15)<gy-10;p+=15)
                                if(!tunnel[p] && p!=Col(x)+Row(y)*15)clear=false;
                            if(clear){bag=frame;by=y0;}
                        }
                    }
                    if(x<0 || a[10]=="unseen")continue;
                    if(a[7]=="1")fireAt=frame;
                    if(a[10]=="risk" || a[10]=="no_descent")advice=frame;
                    if(frame<=grave-60){
                        int d=int.Parse(a[6]);
                        if(prev>=0 && (prev+2)%4==d)turns++;
                        last=frame;aim=a[8];why=a[10];goal=int.Parse(a[5]);count=int.Parse(a[3]);direction="RULD"[d].ToString();prev=d;
                        peak=Math.Max(peak,Crowd(Col(x)+15*Row(y),3));
                        int target=int.Parse(a[5]);
                        if(aim=="Emerald" && target>=0 && Math.Abs(x-20-20*(target%15))+Math.Abs(y-25-18*(target/15))<=24)gem+=3;
                    }
                    foreach(int enemy in enemies)near=Math.Min(near,Math.Abs(enemy%320-gx)+Math.Abs(enemy/320-gy));
                }
                int prior=-1,repeats=0;
                // Same place within sprite jitter, without a confirmed score change.
                foreach(int[] p in past){
                    if(Math.Abs(p[0]-gx)>9 || Math.Abs(p[1]-gy)>8)continue;
                    prior=p[2];repeats++;
                }
                if(points>=0)past.Add(new int[]{gx,gy,grave});
                log.WriteLine(string.Join(",",name,grave,gx,gy,last,aim,direction,fireAt,peak,near==999?-1:near,bag,by,gem,advice,turns,why,goal,count,points,prior,repeats));
            }
        }
    }
}
