using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
public static class MatchLabels {
    class Row {
        public byte[] state;
        public int[] label;
        public double Value(int i,bool wide){return state[i]+(wide?256*state[i+1]:0);}
    }
    static double Corr(List<Row> rows,int field,Func<Row,double> predict){
        double x=0,y=0,xx=0,yy=0,xy=0;
        foreach(var r in rows){
            double a=predict(r),b=r.label[field];
            x+=a;y+=b;xx+=a*a;yy+=b*b;xy+=a*b;
        }
        double n=rows.Count,den=(n*xx-x*x)*(n*yy-y*y);
        return den<=0?0:(n*xy-x*y)/Math.Sqrt(den);
    }
    public static void Analyze(string dir){
        var rows=new List<Row>();
        using(var reader=new BinaryReader(File.OpenRead(Path.Combine(dir,"scan.local")))){
            foreach(var line in File.ReadLines(Path.Combine(dir,"labels.csv")).Skip(1)){
                var c=line.Split(',');
                if(int.Parse(c[10])<0)continue;
                if(reader.ReadInt32()!=int.Parse(c[0]))throw new InvalidDataException("Mismatched samples");
                var block=reader.ReadBytes(8704);
                if(block.Length!=8704)throw new EndOfStreamException();
                var r=new Row{label=Array.ConvertAll(c,int.Parse),state=block};
                rows.Add(r);
            }
            if(reader.BaseStream.Position!=reader.BaseStream.Length)throw new InvalidDataException("Unpaired samples");
        }
        if(rows.Count<20)throw new InvalidDataException("Too few matching observations");
        using(var f=new StreamWriter(Path.Combine(dir,"checks.csv"))){
            f.WriteLine("field,samples,exact,correlation");
            var names=new[]{"reserve","rockets","fuel","ammo","shield","mask"};
            for(int j=0;j<names.Length;j++){
                int a=j==5?2:5+j,b=11+j;
                f.WriteLine(string.Join(",",names[j],rows.Count,rows.Count(r=>r.label[a]==r.label[b]),Corr(rows,a,r=>r.label[b]).ToString("F4",CultureInfo.InvariantCulture)));
            }
        }
        using(var f=new StreamWriter(Path.Combine(dir,"candidates.csv"))){
            f.WriteLine("target,relativeByte,width,correlation");
            foreach(int field in new[]{3,1}){
                var usable=rows.Where(r=>field!=3 || (r.label[3]>=84 && r.label[4]==0)).ToList();
                var hits=new List<Tuple<double,int,int>>();
                foreach(bool wide in new[]{false,true}){
                    for(int i=0;i<8703;i++){
                        double c=Corr(usable,field,r=>r.Value(i,wide));
                        if(Math.Abs(c)>0.55)hits.Add(Tuple.Create(c,i-8192,wide?2:1));
                    }
                }
                foreach(var h in hits.OrderByDescending(t=>Math.Abs(t.Item1)).Take(12))
                    f.WriteLine(string.Join(",",field==3?"shipX":"level",h.Item2,h.Item3,h.Item1.ToString("F4",CultureInfo.InvariantCulture)));
            }
        }
    }
}
