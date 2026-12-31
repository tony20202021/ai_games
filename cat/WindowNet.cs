using System;
using System.IO;
using System.Collections.Generic;

public sealed class WindowNet {
    const string Version="AlleyCatWindow-1-12-10-9";
    readonly ActionValues net=new ActionValues(12,10,9,821);
    public void Load(string path){ net.Load(path,Version); }
    public static void Target(int x,int y,int windows,out int dx,out int dy){
        int best=int.MaxValue;dx=dy=0;
        for(int w=0;w<12;w++)if((windows&(1<<w))!=0){
            int a=80+160*(w%4)-x,b=64+64*(w/4)-y;
            int distance=Math.Abs(a)+Math.Abs(b)+(b>36?110:0);
            if(distance<best){best=distance;dx=a;dy=b;}
        }
    }
    public static int Reflect(int a){return a<3?a:a%2==1?a+1:a-1;}
    static double[] Features(int x,int y,int dx,int dy){
        double d=Math.Abs(dx);
        return new double[]{d/240,dy/100.0,Math.Abs(dy)/100.0,(y-96)/96.0,
            ((dx<0?640-x:x)-320)/320.0,Math.Exp(-d/50),
            Math.Tanh((dy-36)/6.0),Math.Tanh(dy/15.0),
            Math.Exp(-Math.Abs(dy-34)/6),Math.Exp(-Math.Abs(dy+28)/8),
            Math.Tanh((d-120)/36),Math.Tanh((d-240)/60)};
    }
    public int Choose(int x,int y,int dx,int dy,out double confidence){
        var scores=net.Predict(Features(x,y,dx,dy));
        int a=0;
        for(int i=1;i<9;i++)if(scores[i]>scores[a])a=i;
        confidence=scores[a];
        return dx<0?Reflect(a):a;
    }
    class Sample {
        public int x,y,dx,dy;
        public double[] features,labels;
    }
    static List<Sample> Read(string path){
        var rows=new List<Sample>();
        var ids=new HashSet<string>();
        foreach(var line in File.ReadLines(path)){
            if(line.StartsWith("episode,"))continue;
            var p=line.Split(',');
            if(p.Length!=14 || !ids.Add(p[0]+"/"+p[1]))throw new InvalidDataException(line);
            var s=new Sample{x=int.Parse(p[2]),y=int.Parse(p[3]),labels=new double[9]};
            int mask=int.Parse(p[4]);
            if(mask<=0 || mask>=4096)throw new InvalidDataException(line);
            Target(s.x,s.y,mask,out s.dx,out s.dy);
            s.features=Features(s.x,s.y,s.dx,s.dy);
            for(int a=0;a<9;a++){
                if(p[a+5]!="0" && p[a+5]!="1")throw new InvalidDataException(line);
                s.labels[s.dx<0?Reflect(a):a]=int.Parse(p[a+5]);
            }
            rows.Add(s);
        }
        if(rows.Count==0)throw new InvalidDataException("Empty dataset");
        return rows;
    }
    public static void Train(string data,string model){
        var rows=Read(data);
        var learner=new WindowNet();
        var rng=new Random(145);
        for(int epoch=0;epoch<85;epoch++){
            for(int i=rows.Count-1;i>0;i--){
                int j=rng.Next(i+1);
                var temp=rows[i];rows[i]=rows[j];rows[j]=temp;
            }
            foreach(var s in rows)learner.net.Predict(s.features,s.labels,.045/(1+epoch*.02));
        }
        learner.net.Save(model,Version);
    }
    public string Evaluate(string data){
        int hits=0,possible=0,total=0;
        var rows=Read(data);
        foreach(var s in rows){
            double confidence;
            int a=Choose(s.x,s.y,s.dx,s.dy,out confidence);
            if(s.labels[s.dx<0?Reflect(a):a]==1)hits++;
            if(Array.IndexOf(s.labels,1.0)>=0)possible++;
            foreach(double v in s.labels)total+=(int)v;
        }
        return string.Format("snapshots={0} possible={1} chosen={2} all={3}/{4}",rows.Count,possible,hits,total,rows.Count*9);
    }
}
