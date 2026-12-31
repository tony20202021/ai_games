using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;

public partial class Digger {
    public static void Coverage(string root,TextWriter output){
        foreach(var line in File.ReadLines(Path.Combine(root,"comparison.csv"))){
            if(line.StartsWith("start,"))continue;
            var game=line.Split(',');
            var run=game[0]+"-"+game[3];
            var dir=Path.Combine(root,run);
            var positions=new SortedDictionary<int,int>();
            int initial=-1,previous=-1,last=-99;
            foreach(string record in File.ReadLines(Path.Combine(dir,"play.csv"))){
                if(record.StartsWith("frame,"))continue;
                var row=record.Split(',');
                int t=int.Parse(row[0]),cx=int.Parse(row[1]),cy=int.Parse(row[2]),n=int.Parse(row[3]);
                if(cx<0 || cy<0)continue;
                if(t-last>30 && Math.Abs(cx-160)<=6 && Math.Abs(cy-187)<=5){
                    if(initial<0 || (n>=10 && n>previous+8))initial=n;
                    if(n>=1 && n<=5 && initial>5)positions.Add(t,initial);
                }
                last=t;previous=n;
            }
            if(positions.Count==0)continue;
            var b=new Digger();
            int frame=-3;
            using(var src=new GZipStream(File.OpenRead(Path.Combine(dir,"play.frames.gz")),CompressionMode.Decompress)){
                foreach(var pos in positions){
                    while(frame<pos.Key){
                        if(!Review.ReadFrame(src,b.map))throw new EndOfStreamException();
                        frame+=3;
                    }
                    b.ReadMap();
                    var cells=new List<int>();
                    for(int i=0;i<150;i++)if(b.gems[i])cells.Add(i);
                    output.WriteLine(string.Join(",",Path.GetFileName(root),run,frame,pos.Value,string.Join("-",cells)));
                }
            }
        }
    }
}
