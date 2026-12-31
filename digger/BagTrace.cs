using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;

public partial class Digger {
    // Match the horizontal stripe at arbitrary heights, including between cells.
    int StripeY(int cx,int cy,int prior){
        int best=-1,error=100;
        for(int y=Math.Max(22,cy-90);y<=Math.Min(191,cy+9);y++){
            if(y<prior-2 || y>prior+24)continue;
            int k=y*320+cx;
            if(!BagStripe(k))continue;
            int yellow=0,black=0;
            for(int j=-5;j<=5;j++)for(int i=-6;i<=6;i++){
                byte c=map[k+j*320+i];
                if(c==3)yellow++;
                if(c==0)black++;
            }
            if(yellow<48 || black<24)continue;
            int dist=Math.Abs(y-prior);
            if(dist<error){best=y;error=dist;}
        }
        return best;
    }
    public static void TraceBags(string root){
        var games=new Dictionary<string,List<string[]>>();
        foreach(var line in File.ReadLines(Path.Combine(root,"incidents.csv"))){
            var f=line.Split(',');
            if(f[0]=="run" || int.Parse(f[10])<0)continue;
            if(!games.ContainsKey(f[0]))games.Add(f[0],new List<string[]>());
            games[f[0]].Add(f);
        }
        using(var log=new StreamWriter(Path.Combine(root,"bag-traces.csv"))){
            log.WriteLine("run,grave,x,y,bagAt,firstY,lastY,travel,lastSeen,arrival,adviceAt,nearEnemy");
            foreach(var pair in games){
                var b=new Digger();
                int t=-3;
                using(var src=new GZipStream(File.OpenRead(Path.Combine(root,pair.Key,"play.frames.gz")),CompressionMode.Decompress)){
                    foreach(var f in pair.Value){
                        int grave=int.Parse(f[1]),cx=20+20*Col(int.Parse(f[2])),gy=int.Parse(f[3]);
                        int start=int.Parse(f[10]),sy=int.Parse(f[11]),py=sy,last=start,arrival=-1;
                        while(t<grave){
                            if(!Review.ReadFrame(src,b.map))throw new EndOfStreamException();
                            t+=3;
                            if(t<=start || t-last>15 || t>grave-12)continue;
                            int y=b.StripeY(cx,gy,py);
                            if(y<0)continue;
                            py=Math.Max(py,y);last=t;
                            if(arrival<0 && py-sy>=8 && Math.Abs(gy-py)<=10)arrival=t;
                        }
                        log.WriteLine(string.Join(",",pair.Key,grave,f[2],gy,start,sy,py,py-sy,last,arrival,f[13],f[9]));
                    }
                }
            }
        }
    }
}
