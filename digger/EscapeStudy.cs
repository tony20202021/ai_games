using System;
using System.IO;

// Offline comparison of two decisions in succession. The second direction is
// hypothetical. Only the recorded outcomes for the first command are scored.
public partial class Digger {
    public static void ReplayEscapes(string root,string data,string output){
        using(var log=new StreamWriter(output)){
            log.WriteLine("run,frame,direction,score,exits");
            string previous="";
            foreach(string line in File.ReadLines(data)){
                string[] f=line.Replace("\"","").Split(',');
                if(f[0]=="run")continue;
                if(!System.Text.RegularExpressions.Regex.IsMatch(f[0],"^[A-Za-z0-9_-]+$") ||
                   (f[2]!="crowd" && f[2]!="advice"))throw new InvalidDataException("Expected crowd or advice");
                string path=Path.Combine(root,f[0],f[2]+"-"+int.Parse(f[1]));
                if(previous==path)continue;
                previous=path;
                var b=ObserveImage(Path.Combine(path,"fork.png"));
                string[] origin=File.ReadAllLines(Path.Combine(path,"case.csv"))[1].Split(',');
                if(b.x!=int.Parse(origin[2]) || b.y!=int.Parse(origin[3]))throw new InvalidDataException("Observation mismatch "+path);
                b.moving=int.Parse(origin[8]);
                b.enemies.Clear();
                foreach(string track in File.ReadLines(Path.Combine(path,"tracks.csv"))){
                    if(track.StartsWith("x,"))continue;
                    var a=Array.ConvertAll(track.Split(','),int.Parse);
                    b.enemies.Add(320*a[1]+a[0]);b.velocityX.Add(a[2]);b.velocityY.Add(a[3]);
                }
                for(int d=0;d<4;d++){
                    int exits;
                    int score=b.EscapeScore(d,out exits);
                    log.WriteLine(string.Join(",",f[0],f[1],"RULD"[d],score,exits));
                }
            }
        }
    }
}
