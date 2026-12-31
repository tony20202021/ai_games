using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Globalization;

// Each transition spans six DOSBox ticks at the same input.
public sealed class Motion {
    readonly int[] sum=new int[90],count=new int[90];
    readonly double[] move=new double[90];
    static int Index(int axis,double velocity,int previous,int command){
        int bin=velocity < -12?0:velocity < -4?1:velocity<=4?2:velocity<=12?3:4;
        return axis*45+bin*9+(previous+1)*3+command+1;
    }
    public double Predict(int axis,double velocity,int previous,int command){
        return move[Index(axis,velocity,previous,command)];
    }
    void Add(int axis,int v,int prev,int cmd,int delta){
        int i=Index(axis,v,prev,cmd);
        count[i]++;sum[i]+=delta;
    }
    static List<int[]> Rows(string file){
        var rows=new List<int[]>();
        using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite))
        using(var reader=new StreamReader(stream)){
            reader.ReadLine();
            string line;
            while((line=reader.ReadLine())!=null){
                var fields=line.Split(',');
                if(fields.Length==6 && fields[5].Length>0 && fields[5]!="-")rows.Add(Array.ConvertAll(fields,int.Parse));
            }
        }
        return rows;
    }
    static bool Valid(int[] a,int[] b){
        return a[0]==b[0] && b[1]==a[1]+6 && a[2]>=0 && b[2]>=0 &&
            Math.Abs(a[2]-b[2])<50 && Math.Abs(a[3]-b[3])<40;
    }
    public void Fit(string file){
        var rows=Rows(file);
        for(int i=1;i<rows.Count-1;i++){
            int[] p=rows[i-1],s=rows[i],q=rows[i+1];
            if(!Valid(p,s) || !Valid(s,q))continue;
            for(int axis=0;axis<2;axis++){
                int k=2+axis,v=s[k]-p[k],d=q[k]-s[k];
                Add(axis,v,p[k+2],s[k+2],d);
                Add(axis,-v,-p[k+2],-s[k+2],-d);
            }
        }
        for(int i=0;i<90;i++){
            int command=i%3-1,previous=i/3%3-1;
            double prior=command*(i<45?8:6)+previous*5;
            move[i]=(sum[i]+6*prior)/(count[i]+6);
        }
    }
    public void Save(string path){
        File.WriteAllLines(path,Array.ConvertAll(move,x=>x.ToString("R",CultureInfo.InvariantCulture)));
    }
    public void Load(string path){
        var lines=File.ReadAllLines(path);
        if(lines.Length!=90)throw new InvalidDataException("Expected 90 motion coefficients");
        for(int i=0;i<90;i++){
            double d=double.Parse(lines[i],CultureInfo.InvariantCulture);
            if(!(Math.Abs(d)<=50))throw new InvalidDataException("Invalid motion coefficient");
            move[i]=d;
        }
    }
    public void Evaluate(string file,int steps){
        var rows=Rows(file);
        int n=0;
        double err=0,naive=0;
        for(int i=1;i+steps<rows.Count;i++){
            bool ok=true;
            for(int j=i-1;j<i+steps;j++)if(!Valid(rows[j],rows[j+1]))ok=false;
            if(!ok)continue;
            double e=0,b=0;
            for(int axis=0;axis<2;axis++){
                int k=axis+2;
                double x=rows[i][k],v=x-rows[i-1][k],simple=x;
                for(int j=i;j<i+steps;j++){
                    v=Predict(axis,v,rows[j-1][k+2],rows[j][k+2]);
                    x=Math.Max(0,Math.Min(axis==0?639:399,x+v));
                    simple=Math.Max(0,Math.Min(axis==0?639:399,simple+rows[j][k+2]*(axis==0?16:12)));
                }
                e+=Math.Pow(x-rows[i+steps][k],2);
                b+=Math.Pow(simple-rows[i+steps][k],2);
            }
            n++;err+=Math.Sqrt(e);naive+=Math.Sqrt(b);
        }
        if(n==0)throw new InvalidDataException("No valid test transitions");
        Console.WriteLine("{0} ticks, n={1}, mean distance {2:F2}px, simple {3:F2}px",steps*6,n,err/n,naive/n);
    }
    public void Benchmark(){
        double vx=0,vy=0;
        var sw=Stopwatch.StartNew();
        for(int i=0;i<1000000;i++){
            vx=Predict(0,vx,i%3-1,(i+1)%3-1);
            vy=Predict(1,vy,i%3-1,(i+2)%3-1);
        }
        Console.WriteLine("1M velocity predictions {0:F1} ms, last {1:F1},{2:F1}",sw.Elapsed.TotalMilliseconds,vx,vy);
    }
}
