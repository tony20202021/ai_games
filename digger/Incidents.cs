using System;
using System.IO;
using System.IO.Compression;

// Evidence in the approach to a grave, not a classification of the killer.
// Use the original logged commands but re-evaluate vision with today's detector.
public partial class Digger {
    // Replay the original observations, without claiming that the suggested
    // commands would have produced the recorded subsequent frames.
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
    public static void IncidentLog(string root){
        PreciseBags=true;
        using(var log=new StreamWriter(Path.Combine(root,"incidents.csv"))){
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
