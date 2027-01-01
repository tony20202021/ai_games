using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;

public partial class Digger {
    sealed class Visit {
        public int start,near,dist=100,away=-1,score,respawn,turns,last=-1;
        public string reason;
    }
    public static void CheckGems(string dir, TextWriter output){
        var b=new Digger();
        var visits=new Dictionary<int,Visit>();
        int lastSeen=-100,frame=0,previousX=-1,previousY=-1;
        using(var input=new GZipStream(File.OpenRead(Path.Combine(dir,"play.frames.gz")),CompressionMode.Decompress))
        using(var csv=new StreamReader(Path.Combine(dir,"play.csv"))){
            csv.ReadLine();
            while(Review.ReadFrame(input,b.map)){
                var line=csv.ReadLine();
                if(line==null)throw new InvalidDataException("missing action");
                var f=line.Split(',');
                int t=int.Parse(f[0]),x=int.Parse(f[1]),y=int.Parse(f[2]),id=int.Parse(f[5]);
                if(t!=frame)throw new InvalidDataException("timing");
                frame+=3;
                if(x<0 || y<0)continue;
                // A remote one-frame false positive cannot establish that the
                // machine left a gem. Reacquire on the next observation.
                if(t-lastSeen==3 && PlayerJump(previousX,previousY,x,y))continue;
                previousX=x;previousY=y;
                if(t-lastSeen>30)visits.Clear();
                lastSeen=t;
                int score=int.Parse(f[13]),respawn=int.Parse(f[14]),d=int.Parse(f[6]);
                bool target=id>=0 && id<150 && f[8]=="Emerald";
                if(visits.Count==0 && !target)continue;
                b.ReadMap();
                foreach(int g in new List<int>(visits.Keys)){
                    Visit v=visits[g];
                    int dist=Math.Abs(x-20-20*(g%15))+Math.Abs(y-25-18*(g/15));
                    if(t-v.start>300 || v.respawn!=respawn || (dist>=28 && !b.gems[g])){
                        visits.Remove(g);continue;
                    }
                    if(d!=v.last && v.last>=0)v.turns++;
                    v.last=d;
                    if(v.away<0){
                        if(dist<v.dist){v.near=t;v.dist=dist;v.reason=f[10];}
                        if(dist>=32 && b.gems[g])v.away=t;
                    }else if(target && id==g && dist<=19 && b.gems[g]){
                        output.WriteLine(String.Join(",",Path.GetFileName(dir),g,v.start,v.near,v.dist,v.away,t,v.turns,v.reason,score-v.score));
                        visits.Remove(g);
                    }
                }
                if(target && !visits.ContainsKey(id) && b.gems[id]){
                    int dist=Math.Abs(x-20-20*(id%15))+Math.Abs(y-25-18*(id/15));
                    if(dist<=19)visits.Add(id,new Visit{start=t,near=t,dist=dist,score=score,respawn=respawn,last=d,reason=f[10]});
                }
            }
            if(csv.ReadLine()!=null)throw new InvalidDataException("missing frame");
        }
    }
}
