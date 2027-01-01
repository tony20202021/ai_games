using System;
using System.Collections.Generic;
using System.IO;

// The state is observed once per fork. The target is the outcome after holding
// an initial move without fire, evaluated at 120 ticks. Repeats stay together.
public sealed class Risk {
    const string Version="Digger-Safety-16-20-2-v1";
    const string MotionVersion="Digger-Safety-18-20-2-v2";
    readonly ActionValues net;
    readonly string version;
    public Risk(int width=16){
        if(width!=16 && width!=18)throw new ArgumentException("Expected 16 or 18 inputs");
        net=new ActionValues(width,20,2,312);
        version=width==16?Version:MotionVersion;
    }
    public static bool UsesMotion(string file){
        using(var reader=new StreamReader(file))return reader.ReadLine()==MotionVersion;
    }
    static readonly double[] scale={1,1,1,1,100,100,100,100,50,4,1,1,1,1,120,1,120,120};
    public static double[] Input(int[] values){
        if(values.Length!=16 && values.Length!=18)throw new ArgumentException("Expected 16 or 18 inputs");
        var x=new double[values.Length];
        for(int i=0;i<x.Length;i++)x[i]=values[i]/scale[i];
        return x;
    }
    public static Func<int[],double> FromFile(string file){var r=new Risk(UsesMotion(file)?18:16);r.Load(file);return r.Utility;}
    public void Load(string file){net.Load(file,version);}
    public double Utility(int[] values){
        var y=net.Predict(Input(values));
        return y[0]+.22*y[1];
    }
    class Trial {
        public string id,run,kind,action;
        public int[] values;
        public bool selected;
        public int deaths,points;
    }
    static List<Trial> Read(string csv){
        var rows=new List<Trial>();
        foreach(string s in File.ReadLines(csv)){
            var p=s.Replace("\"","").Split(',');
            if(p[0]=="run")continue;
            if((p.Length!=24 && p.Length!=26) || (rows.Count>0 && rows[0].values.Length!=p.Length-8))throw new InvalidDataException(s);
            var t=new Trial{run=p[0],id=p[0]+"/"+p[1],kind=p[2],action=p[3],values=new int[p.Length-8],
                selected=p[20]=="1",deaths=int.Parse(p[22]),points=int.Parse(p[23])};
            for(int j=0;j<16;j++)t.values[j]=int.Parse(p[4+j]);
            if(p.Length==26){t.values[16]=int.Parse(p[24]);t.values[17]=int.Parse(p[25]);}
            if(t.deaths<0 || t.deaths>2 || t.points<0)throw new InvalidDataException(s);
            rows.Add(t);
        }
        if(rows.Count==0 || rows.Count%4!=0)throw new InvalidDataException("Expected four directions");
        for(int j=0;j<rows.Count;j+=4){
            int selected=0;
            for(int i=0;i<4;i++){
                if(rows[j+i].action!="RULD"[i].ToString() || rows[j+i].id!=rows[j].id)throw new InvalidDataException("Bad grouping");
                if(rows[j+i].selected)selected++;
            }
            if(selected!=1)throw new InvalidDataException("Expected one recorded direction");
        }
        return rows;
    }
    // Features are relative to the attempted direction. Horizontal reflection
    // exchanges the left and right threat channels, keeping gravity unchanged.
    public static double[] TrainingInput(int[] values,bool reflect){
        double[] x=Input(values);
        if(reflect){double left=x[5];x[5]=x[6];x[6]=left;}
        return x;
    }
    static Risk Fit(List<Trial> examples,int epochs,bool reflect){
        var r=new Risk(examples[0].values.Length);
        var rows=examples.ToArray();
        var random=new Random(218);
        for(int pass=0;pass<epochs;pass++){
            for(int i=rows.Length-1;i>0;i--){
                int j=random.Next(i+1);
                var a=rows[i];rows[i]=rows[j];rows[j]=a;
            }
            foreach(var t in rows)
                r.net.Predict(TrainingInput(t.values,reflect && pass%2==1),new double[]{1-.5*t.deaths,Math.Min(1,t.points/200.0)},.03/(1+pass*.05));
        }
        return r;
    }
    static Trial Best(Risk brain,List<Trial> test,int start,double margin,out Trial old){
        old=null;
        for(int j=start;j<start+4;j++)if(test[j].selected)old=test[j];
        var best=old;
        double threshold=brain.Utility(best.values)+margin;
        for(int j=start;j<start+4;j++){
            var t=test[j];if(t.values[0]==0)continue;
            double v=brain.Utility(t.values);
            if(v>threshold){threshold=v;best=t;}
        }
        return best;
    }
    public static void Evaluate(string model,string data,string output,double margin){
        var rows=Read(data);
        int width=UsesMotion(model)?18:16;
        if(rows.Count==0 || rows[0].values.Length!=width)throw new InvalidDataException("Model and observations have different widths");
        var brain=new Risk(width);
        brain.Load(model);
        using(var log=new StreamWriter(output)){
            log.WriteLine("position,type,old,new,old_deaths,new_deaths,old_points,new_points");
            for(int j=0;j<rows.Count;j+=4){
                Trial old;
                var next=Best(brain,rows,j,margin,out old);
                log.WriteLine(string.Join(",",old.id,old.kind,old.action,next.action,old.deaths,next.deaths,old.points,next.points));
            }
        }
    }
    public static void Train(string data,string output,int epochs,double margin,bool reflect=false){
        var rows=Read(data);
        var runs=new SortedSet<string>();foreach(var t in rows)runs.Add(t.run);
        if(runs.Count<2)throw new InvalidOperationException("Need at least two separate games");
        int changed=0,priorDeaths=0,afterDeaths=0,priorPoints=0,afterPoints=0;
        using(var log=new StreamWriter(Path.Combine(output,"held-out.csv"))){
            log.WriteLine("position,type,old,new,old_deaths,new_deaths,old_points,new_points");
            foreach(string fold in runs){
                var r=Fit(rows.FindAll(t=>t.run!=fold),epochs,reflect);
                var test=rows.FindAll(t=>t.run==fold);
                for(int j=0;j<test.Count;j+=4){
                    Trial old;
                    var next=Best(r,test,j,margin,out old);
                    if(next!=old)changed++;
                    priorDeaths+=old.deaths;afterDeaths+=next.deaths;
                    priorPoints+=old.points;afterPoints+=next.points;
                    log.WriteLine(string.Join(",",old.id,old.kind,old.action,next.action,old.deaths,next.deaths,old.points,next.points));
                }
            }
        }
        var fitted=Fit(rows,epochs,reflect);fitted.net.Save(Path.Combine(output,"safety.net"),fitted.version);
        Console.WriteLine("starts={0} changed={1} deaths={2}->{3} points={4}->{5}",rows.Count/4,changed,priorDeaths,afterDeaths,priorPoints,afterPoints);
    }
}
