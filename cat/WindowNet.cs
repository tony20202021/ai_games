using System;
using System.IO;
using System.Collections.Generic;

public struct StreetMotion {
    long frame;
    int x,y;
    bool seen;
    public int mx,my,dt;
    public void Observe(string scene,int cx,int cy,long tick){
        mx=my=dt=0;
        if(scene!="street"){seen=false;return;}
        if(cx<0 || cy<0)return;
        long gap=tick-frame;
        if(seen && gap>0 && gap<=36 && Math.Abs(cx-x)<=96 && Math.Abs(cy-y)<=96){
            mx=cx-x;my=cy-y;dt=(int)gap;
        }
        seen=true;x=cx;y=cy;frame=tick;
    }
}

public sealed class WindowNet {
    const string Version="AlleyCatWindow-1-12-10-9";
    const string MotionVersion="AlleyCatWindow-2-15-10-9";
    ActionValues net;
    bool motion;
    public WindowNet():this(false){}
    WindowNet(bool useMotion){
        Configure(useMotion);
    }
    void Configure(bool useMotion){
        motion=useMotion;
        net=new ActionValues(motion?15:12,10,9,821);
    }
    public void Load(string path){ using(var f=new StreamReader(path))Configure(f.ReadLine()==MotionVersion); net.Load(path,motion?MotionVersion:Version); }
    public void Save(string path){net.Save(path,motion?MotionVersion:Version);}
    public double Reinforce(int x,int y,int dx,int dy,int key,bool win,out double before){
        return Reinforce(x,y,dx,dy,key,win,new StreetMotion(),out before);
    }
    public double Reinforce(int x,int y,int dx,int dy,int key,bool win,StreetMotion m,out double before){
        var input=Inputs(x,y,dx,dy,m);
        int a=dx<0?Reflect(key):key;
        var target=net.Predict(input);
        before=target[a];
        // Unplayed actions have zero residual. The observed reward updates only the chosen output and shared hidden layer.
        target[a]=win?1:0;
        net.Predict(input,target,.008);
        return net.Predict(input)[a];
    }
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
    public static double[] WithMotion(int x,int y,int dx,int dy,int mx,int my,int dt){
        var input=Features(x,y,dx,dy);
        Array.Resize(ref input,15);
        if(dt>0){
            input[12]=Math.Tanh((dx<0?-mx:mx)/(2.0*dt));
            input[13]=Math.Tanh(my/(2.0*dt));
            input[14]=1;
        }
        return input;
    }
    public int Choose(int x,int y,int dx,int dy,out double confidence){
        return Choose(x,y,dx,dy,new StreetMotion(),out confidence);
    }
    double[] Inputs(int x,int y,int dx,int dy,StreetMotion m){
        return motion?WithMotion(x,y,dx,dy,m.mx,m.my,m.dt):Features(x,y,dx,dy);
    }
    public int Choose(int x,int y,int dx,int dy,StreetMotion m,out double confidence){
        var scores=net.Predict(Inputs(x,y,dx,dy,m));
        int a=Best(scores);
        confidence=scores[a];
        return dx<0?Reflect(a):a;
    }
    class Sample {
        public string episode;
        public int x,y,dx,dy;
        public double[] features,labels;
    }
    static List<Sample> Read(string path){
        var rows=new List<Sample>();
        var ids=new HashSet<string>();
        foreach(var line in File.ReadLines(path)){
            if(line.StartsWith("episode,"))continue;
            var p=line.Split(',');
            if((p.Length!=14 && p.Length!=17) || !ids.Add(p[0]+"/"+p[1]))throw new InvalidDataException(line);
            var s=new Sample{episode=p[0],x=int.Parse(p[2]),y=int.Parse(p[3]),labels=new double[9]};
            int mask=int.Parse(p[4]);
            if(mask<=0 || mask>=4096)throw new InvalidDataException(line);
            Target(s.x,s.y,mask,out s.dx,out s.dy);
            s.features=p.Length==14?Features(s.x,s.y,s.dx,s.dy):WithMotion(s.x,s.y,s.dx,s.dy,int.Parse(p[14]),int.Parse(p[15]),int.Parse(p[16]));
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
        Fit(Read(data),85).Save(model);
    }
    static WindowNet Fit(List<Sample> rows,int epochs){
        var learner=new WindowNet(rows[0].features.Length==15);
        var rng=new Random(145);
        for(int epoch=0;epoch<epochs;epoch++){
            for(int i=rows.Count-1;i>0;i--){
                int j=rng.Next(i+1);
                var temp=rows[i];rows[i]=rows[j];rows[j]=temp;
            }
            foreach(var s in rows)learner.net.Predict(s.features,s.labels,.045/(1+epoch*.02));
        }
        return learner;
    }
    public static int SelectEpochs(string data,string model,string report){
        var rows=Read(data);
        var groups=new SortedDictionary<string,int>(StringComparer.Ordinal);
        foreach(var s in rows)groups[s.episode]=0;
        if(groups.Count<5)throw new InvalidDataException("At least five episodes required");
        int next=0;
        foreach(var g in new List<string>(groups.Keys))groups[g]=next++%5;
        int choice=0,best=-1;
        double bestLoss=double.PositiveInfinity;
        using(var log=new StreamWriter(report)){
            log.WriteLine("epochs,held_out,possible,chosen,brier");
            foreach(int epochs in new[]{15,30,60,85,120,180,240}){
                int hits=0,possible=0;
                double loss=0;
                for(int fold=0;fold<5;fold++){
                    var subset=rows.FindAll(s=>groups[s.episode]!=fold);
                    var candidate=Fit(subset,epochs);
                    foreach(var s in rows)if(groups[s.episode]==fold){
                        var scores=candidate.net.Predict(s.features);
                        int top=0;
                        for(int i=0;i<9;i++){
                            if(scores[i]>scores[top])top=i;
                            double delta=scores[i]-s.labels[i];loss+=delta*delta;
                        }
                        if(s.labels[top]==1)hits++;
                        if(Array.IndexOf(s.labels,1.0)>=0)possible++;
                    }
                }
                log.WriteLine(string.Join(",",epochs,rows.Count,possible,hits,
                    (loss/(9*rows.Count)).ToString("F6",System.Globalization.CultureInfo.InvariantCulture)));
                if(hits>best || (hits==best && loss<bestLoss)){choice=epochs;best=hits;bestLoss=loss;}
            }
        }
        Fit(rows,choice).Save(model);
        return choice;
    }
    static int Best(double[] scores){
        int a=0;
        for(int i=1;i<scores.Length;i++)if(scores[i]>scores[a])a=i;
        return a;
    }
    public string Evaluate(string data){
        int hits=0,possible=0,total=0;
        var rows=Read(data);
        foreach(var s in rows){
            var scores=net.Predict(s.features);
            if(s.labels[Best(scores)]==1)hits++;
            if(Array.IndexOf(s.labels,1.0)>=0)possible++;
            foreach(double v in s.labels)total+=(int)v;
        }
        return string.Format("snapshots={0} possible={1} chosen={2} all={3}/{4}",rows.Count,possible,hits,total,rows.Count*9);
    }
}
