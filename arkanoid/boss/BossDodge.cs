using System;
using System.IO;

// Observation-only override for the final board. All coordinates use 640x400 pixels.
public sealed class BossDodge {
    readonly int margin, lead, brake, speed, dead;
    readonly int reaction;
    readonly int[] lastY=new int[6],lastX=new int[6];
    int lastCount;
    long lastMs=-1;
    double measured;
    readonly double[] eta=new double[6],impact=new double[6];
    public int Count, Goal=-1;
    public readonly int[] X=new int[6],Y=new int[6];
    public BossDodge(string path){
        var a=Array.ConvertAll(File.ReadAllText(path).Trim().Split(','),int.Parse);
        if(a.Length!=5 && a.Length!=6)throw new InvalidDataException("Expected five or six boss policy parameters");
        if(a.Length==6)reaction=a[5];
        margin=a[0];lead=a[1];brake=a[2];speed=a[3];dead=a[4];
    }
    internal BossDodge(int m,int l,int b,int s,int d,int r=0){reaction=r;margin=m;lead=l;brake=b;speed=s;dead=d;}
    internal string Parameters(){return string.Join(",",margin,lead,brake,speed,dead)+(reaction>0?","+reaction:"");}
    public void Scan(int[] pixels){
        Count=0;
        int n=0,xsum=0,top=0;
        for(int y=198;y<=370 && Count<X.Length;y+=2){
            int row=0,sum=0;
            if(y<370)for(int x=80;x<432;x+=2){
                int c=pixels[y*640+x];
                if(((c>>16)&255)<155 && ((c>>8)&255)>195 && (c&255)>195){
                    row++;sum+=x;
                }
            }
            if(row>0 && row<=13){
                if(n==0)top=y;
                n+=row;xsum+=sum;
            }else if(n>0){
                if(n>=6 && y-top>=6 && y-top<=32){
                    X[Count]=xsum/n+1;Y[Count]=(top+y)/2;Count++;
                }
                n=xsum=0;
            }
        }
    }
    internal void Reset(){lastMs=-1;lastCount=0;measured=0;}
    // Match falling shots between frames. Ignore long gaps and ambiguous matches.
    internal void Observe(long ms){
        long dt=ms-lastMs;
        if(dt<=0 || dt>110 || Count==0)Reset();
        double sum=0;int samples=0;
        for(int i=0;i<Count;i++){
            int choices=0;double v=0;
            for(int j=0;j<lastCount;j++){
                double dy=Y[i]-lastY[j];
                if(dy<dt*0.15 || dy>dt*0.62 || Math.Abs(X[i]-lastX[j])>dy+6)continue;
                v=dy*1000/dt;choices++;
            }
            if(choices==1){sum+=v;samples++;}
        }
        if(samples>0)measured=measured==0?sum/samples:0.6*measured+0.4*sum/samples;
        Array.Copy(X,lastX,Count);Array.Copy(Y,lastY,Count);lastCount=Count;lastMs=ms;
    }
    public int Choose(Tracker t,int original,long ms=-1){
        Goal=-1;Count=0;
        if(!t.Boss || t.Paddle<0 || t.Attached){Reset();return original;}
        Scan(t.FramePixels);
        if(reaction>0)Observe(ms);
        return Decide(t.Paddle,t.Width,t.Target,t.Y,t.VY,original);
    }
    internal int Decide(int paddle,int width,int target,int y,double vy,int original){
        Goal=-1;
        if(paddle<0)return original;
        // Aiming off-centre can cost a return during the final frames after a dodge.
        if(reaction>0 && vy>0 && y>=285 && target>=0 && Math.Abs(target-paddle)>width/2-4)
            original=Math.Sign(target-paddle);
        if(Count==0)return original;
        int half=width/2;
        double time=vy>0 && y>=196 ? Math.Max(0,(347-y)/vy):2;
        bool catchable=time<0.7 && target>=0;
        int desired=catchable?target:paddle+original*24;
        int low=80+half,high=432-half;
        double velocity=reaction>0 && measured>0?measured:speed;
        bool risk=false;
        for(int i=0;i<Count;i++){
            eta[i]=Math.Max(0,(346-Y[i])/velocity);
            double slope=Math.Max(-1,Math.Min(1,(X[i]-256.0)/Math.Max(38,Y[i]-180)));
            impact[i]=X[i]+slope*(356-Y[i]);
            if(eta[i]<=lead*0.001 && impact[i]>=Math.Min(paddle,desired)-half-margin-8 &&
                impact[i]<=Math.Max(paddle,desired)+half+margin+8)risk=true;
        }
        if(!risk)return original;
        if(reaction>0)return Plan(paddle,half,desired,low,high,time,catchable);
        double best=double.MaxValue;
        // Score positions on both sides of the entire volley. A late ball can be
        // caught with the edge of the paddle while its centre avoids the shot.
        for(int pos=low;pos<=high;pos+=4){
            double cost=Math.Abs(pos-paddle)+Math.Abs(pos-desired)*(catchable?2.0:0.35);
            if(catchable){
                double miss=Math.Max(0,Math.Abs(pos-target)-half+3);
                cost+=miss*Math.Max(0,1-time/0.32)*brake;
            }
            for(int i=0;i<Count;i++){
                if(eta[i]>lead*0.001)continue;
                // If the ball arrives first, reserve only as much space as needed
                // to sidestep after catching it. Keep a buffer for input latency.
                double afterCatch=catchable?Math.Max(0,eta[i]-time-0.045)*440:0;
                double clearance=half+margin-afterCatch;
                double overlap=clearance-Math.Abs(impact[i]-pos);
                if(overlap>0)cost+=(20+overlap*9)/(1+eta[i]*5);
                if((pos-impact[i])*(paddle-impact[i])<0 && Math.Abs(paddle-impact[i])+half+8>eta[i]*520)
                    cost+=60;
            }
            if(cost<best){best=cost;Goal=pos;}
        }
        return Math.Abs(Goal-paddle)<=dead?0:Math.Sign(Goal-paddle);
    }
    // Plan a position at the first event (shot or ball). Allow for travel between events.
    int Plan(int paddle,int half,int desired,int low,int high,double time,bool ball){
        double delay=reaction*0.001;
        double first=time;
        for(int i=0;i<Count;i++)first=Math.Min(first,eta[i]);
        double best=double.MaxValue;
        for(int pos=low;pos<=high;pos+=4){
            double travel=Math.Abs(pos-paddle);
            double cost=travel*0.45+Math.Abs(pos-desired)*(ball?1.2:0.25);
            if(ball){
                double extra=Math.Max(0,time-first-delay-0.045)*500;
                if(time<0.09 && Math.Abs(desired-paddle)<=half+1 &&
                   Math.Abs(desired-pos)>half+1)cost+=300;
                cost+=brake*Math.Max(0,Math.Abs(pos-desired)-half+1-extra);
            }
            for(int i=0;i<Count;i++){
                if(eta[i]>lead*0.001)continue;
                double available=Math.Max(0,eta[i]-first-delay)*500;
                double buffer=ball && Math.Abs(time-eta[i])<0.1?Math.Min(13,margin):margin;
                double clearance=half+buffer-available;
                double overlap=clearance-Math.Abs(impact[i]-pos);
                if(overlap>0)cost+=20+overlap*15;
                if((pos-impact[i])*(paddle-impact[i])<0 && Math.Abs(paddle-impact[i])+half+8>eta[i]*505)
                    cost+=125;
            }
            if(cost<best){best=cost;Goal=pos;}
        }
        return Math.Abs(Goal-paddle)<=dead?0:Math.Sign(Goal-paddle);
    }
}
