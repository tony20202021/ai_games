using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;

// One decision per approach, with credit assigned across many later returns.
public sealed class ShotPolicy {
    const int N=24;
    readonly double[] weights=new double[N];
    readonly Random random;
    readonly bool train;
    public int Offset, Decisions;
    internal int ForcedFirst=-1;
    internal int FirstTarget;
    internal double FirstVX;
    public bool Aiming;
    public int AboveMs;
    int round, top;
    long lastTime;
    class Shot {
        public int round, offset, target, column, above, bricks;
        public long time;
        public double value;
        public string map;
        public double[] gradient;
    }
    readonly List<Shot> shots=new List<Shot>();
    int first;
    public ShotPolicy(string file,bool learn,int seed){
        train=learn; random=new Random(seed);
        if(File.Exists(file)){
            using(var r=new BinaryReader(File.OpenRead(file))){
                if(r.BaseStream.Length!=N*8) throw new InvalidDataException("Invalid strategy weights");
                for(int i=0;i<N;i++) weights[i]=r.ReadDouble();
            }
        } else if(!learn) throw new FileNotFoundException("Train the shot policy first",file);
    }
    static int Fold(double x){
        double u=Math.Abs(x-83)%692;
        return (int)(83+Math.Min(u,692-u));
    }
    // Approximate free-flight rays only. No tunnel bonus or preferred side.
    static double[] Features(string map,int target,int action,double vx,out int col){
        double slope=action==2?Math.Sign(vx)*0.25:new double[]{-1,-0.25,0,0.25,1}[action];
        double[] f=new double[N];
        f[action]=1;
        f[5+action]=(target-256)/175.0;
        f[10+action]=Math.Sign(vx);
        col=-1;
        int n=0,depth=0,adjacent=0;
        for(int row=14;row>=0;row--){
            int c=(Fold(target+(347-25-16*row)*slope)-80)/32;
            if(map[row*11+c]=='2'){if(col<0)col=-2;break;}
            if(map[row*11+c]=='1'){
                if(col<0) col=c;
                n++;
            }
        }
        bool blocked=col==-2;
        if(col<0) col=(Fold(target+220*slope)-80)/32;
        for(int i=0;i<15;i++){
            int k=i*11+col;
            if(map[k]=='1') depth++;
            if(col>0 && map[k-1]=='1') adjacent++;
            if(col<10 && map[k+1]=='1') adjacent++;
        }
        f[15]=n/10.0;f[16]=depth/10.0;f[17]=adjacent/20.0;
        f[18]=blocked?-1:n==0?1:0;f[19]=depth==1?1:0;
        f[20]=col==0||col==10?1:0;f[21]=(col-5)/5.0;
        f[22]=depth==0?1:0;f[23]=Math.Abs(slope);
        return f;
    }
    public void Observe(long ms,int level,int reward,int y,bool transition){
        if(reward!=0) for(int i=first;i<shots.Count;i++){
            Shot s=shots[i];
            s.value+=reward*Math.Pow(0.5,(ms-s.time)/20000.0);
        }
        if(transition || level!=round){
            first=shots.Count;round=level;Aiming=false;top=0;lastTime=ms;
        }
        if(y>0 && y<top && ms-lastTime<150) AboveMs+=(int)(ms-lastTime);
        lastTime=ms;
    }
    public int Steer(long ms,int original,int x,int y,double vx,double vy,int paddle,int width,
                     int target,string map,bool enabled){
        if(!enabled || y<0 || vy<=0 || paddle<0 || y<230){
            if(vy<0 || y<0 || !enabled) Aiming=false;
            return original;
        }
        if(!Aiming){
            if(y>310 || Math.Abs(target-paddle)>110) return original;
            double[][] f=new double[5][];
            int[] cols=new int[5];
            double[] p=new double[5];
            double sum=0;
            int best=2;
            for(int i=0;i<5;i++){
                f[i]=Features(map,target,i,vx,out cols[i]);
                double logit=0;
                for(int j=0;j<N;j++) logit+=weights[j]*f[i][j];
                p[i]=Math.Exp(Math.Max(-12,Math.Min(12,logit)));sum+=p[i];
            }
            for(int i=0;i<5;i++) if(p[i]>p[best]) best=i;
            int choice=best;
            if(train){
                double pick=random.NextDouble()*sum;
                for(int i=0;i<5;i++) if((pick-=p[i])<=0){choice=i;break;}
            }
            if(Decisions==0){
                FirstTarget=target;FirstVX=vx;
                if(ForcedFirst>=0)choice=ForcedFirst;
            }
            double[] g=(double[])f[choice].Clone();
            for(int j=0;j<N;j++) for(int i=0;i<5;i++) g[j]-=f[i][j]*p[i]/sum;
            Offset=new int[]{-15,-5,0,5,15}[choice];
            int high=map.IndexOf('1');
            top=high<0?0:18+16*(high/11);
            shots.Add(new Shot{time=ms,round=round,offset=Offset,column=cols[choice],
                target=target,map=map,gradient=g,above=AboveMs,bricks=map.Split('1').Length-1});
            Decisions++; Aiming=true;
        }
        int aim=Math.Max(80+width/2,Math.Min(432-width/2,target-Offset));
        return Math.Abs(aim-paddle)<=8?0:Math.Sign(aim-paddle);
    }
    // Full-information policy gradient from matched first-contact trials.
    internal void Compare(string map,int target,double vx,double[] returns){
        double[][] f=new double[5][];
        double[] p=new double[5];
        double sum=0,expected=0;
        for(int i=0;i<5;i++){
            int col;
            f[i]=Features(map,target,i,vx,out col);
            double logit=0;
            for(int j=0;j<N;j++) logit+=weights[j]*f[i][j];
            p[i]=Math.Exp(Math.Max(-12,Math.Min(12,logit)));
            sum+=p[i];expected+=p[i]*returns[i];
        }
        expected/=sum;
        for(int j=0;j<N;j++){
            double delta=0;
            for(int i=0;i<5;i++) delta+=p[i]*(returns[i]-expected)*f[i][j]/sum;
            weights[j]+=0.04*delta;
        }
    }
    internal void BeginTrial(int forced){
        ForcedFirst=forced;Decisions=0;Aiming=false;Offset=0;AboveMs=0;
        round=top=first=0;lastTime=0;shots.Clear();
    }
    internal void SaveCheckpoint(string path){
        using(var writer=new BinaryWriter(File.Create(path)))foreach(double v in weights)writer.Write(v);
    }
    public void Finish(string file,string log){
        double[] update=new double[N];
        using(var writer=new StreamWriter(log)){
            writer.WriteLine("ms,round,offset,target,estimatedColumn,bricks,aboveMsBefore,discountedReward,layout");
            foreach(Shot s in shots){
                writer.WriteLine(String.Join(",",s.time,s.round,s.offset,s.target,s.column,s.bricks,s.above,
                    s.value.ToString("F4",CultureInfo.InvariantCulture),s.map));
                for(int j=0;j<N;j++) update[j]+=s.value*s.gradient[j];
            }
        }
        if(!train || shots.Count==0) return;
        double norm=0;
        foreach(double v in update) norm+=v*v;
        double rate=Math.Min(0.02/shots.Count,0.15/Math.Max(1,Math.Sqrt(norm)));
        using(var w=new BinaryWriter(File.Create(file+".tmp")))
            for(int j=0;j<N;j++) w.Write(weights[j]+rate*update[j]);
        for(int retry=0;;retry++){
            try{
                if(File.Exists(file)) File.Replace(file+".tmp",file,null);
                else File.Move(file+".tmp",file);
                break;
            }catch(IOException ex){
                int code=ex.HResult & 65535;
                if(retry>=5 || (code!=32 && code!=33))throw;
                System.Threading.Thread.Sleep(50*(retry+1));
            }
        }
    }
}
