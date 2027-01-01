using System;
using System.IO;
using System.Collections.Generic;

public partial class Digger {
    // Reconstruct the controller's motion estimate from logged sprite positions.
    // The score and grave are subsequent events, not labels for projectile hits.
    public static void CheckShots(string dir, TextWriter output){
        var b=new Digger();
        var graves=new List<int>();
        foreach(string row in File.ReadLines(Path.Combine(dir,"play-events.csv"))){
            var f=row.Split(',');
            if(f[1]=="grave")graves.Add(int.Parse(f[0]));
        }
        var rows=File.ReadAllLines(Path.Combine(dir,"play.csv"));
        int previous=-1,changed=-1;
        for(int i=1;i<rows.Length;i++){
            var r=rows[i].Split(',');
            int t=int.Parse(r[0]);
            if(t!=3*(i-1))throw new InvalidDataException("Action timestamp");
            if(r[8]=="Menu"){previous=-1;b.seenAt=-100;continue;}
            b.x=int.Parse(r[1]);b.y=int.Parse(r[2]);
            if(b.x<0 || b.y<0)continue;
            b.Track(t);
            int d=int.Parse(r[6]);
            if(previous!=d){changed=t;previous=d;}
            if(r[7]!="1" || r[8]!="Shoot" || i+40>=rows.Length)continue;
            int start=int.Parse(r[13]);
            if(start<0)continue;
            int gain=0,grave=-1;
            foreach(int g in graves)if(g>t && g<=t+120){grave=g-t;break;}
            for(int j=1;j<=20;j++){
                var a=rows[i+j].Split(',');
                if(a[8]=="Menu" || a[14]!=r[14])break;
                gain=Math.Max(gain,int.Parse(a[13])-start);
            }
            string kind=b.moving<0?"unknown":d==b.moving?"aligned":(d%2==b.moving%2?"reverse":"turn");
            output.WriteLine(string.Join(",",Path.GetFileName(dir),t,b.x,b.y,"RULD"[d],"-RULD"[b.moving+1],
                kind,t-changed,r[3],gain,grave));
        }
    }
}
