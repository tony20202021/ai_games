using System;
using System.IO;

// Observation-only override for the final board. All coordinates use 640x400 pixels.
public sealed class BossDodge {
    readonly int margin, lead, brake, speed, dead;
    readonly double[] eta=new double[6],impact=new double[6];
    public int Count, Goal=-1;
    public readonly int[] X=new int[6],Y=new int[6];
    public BossDodge(string path){
        var a=Array.ConvertAll(File.ReadAllText(path).Trim().Split(','),int.Parse);
        if(a.Length!=5)throw new InvalidDataException("Expected five boss policy parameters");
        margin=a[0];lead=a[1];brake=a[2];speed=a[3];dead=a[4];
    }
    internal BossDodge(int m,int l,int b,int s,int d){margin=m;lead=l;brake=b;speed=s;dead=d;}
    internal string Parameters(){return string.Join(",",margin,lead,brake,speed,dead);}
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
    public int Choose(Tracker t,int original){
        Goal=-1;Count=0;
        if(!t.Boss || t.Paddle<0 || t.Attached)return original;
        Scan(t.FramePixels);
        return Decide(t.Paddle,t.Width,t.Target,t.Y,t.VY,original);
    }
    internal int Decide(int paddle,int width,int target,int y,double vy,int original){
        Goal=-1;
        if(Count==0 || paddle<0)return original;
        int half=width/2;
        double time=vy>0 && y>=196 ? Math.Max(0,(347-y)/vy):2;
        bool catchable=time<0.7 && target>=0;
        int desired=catchable?target:paddle+original*24;
        int low=80+half,high=432-half;
        bool risk=false;
        for(int i=0;i<Count;i++){
            eta[i]=Math.Max(0,(346-Y[i])/(double)speed);
            double slope=Math.Max(-1,Math.Min(1,(X[i]-256.0)/Math.Max(38,Y[i]-180)));
            impact[i]=X[i]+slope*(356-Y[i]);
            if(eta[i]<=lead*0.001 && impact[i]>=Math.Min(paddle,desired)-half-margin-8 &&
                impact[i]<=Math.Max(paddle,desired)+half+margin+8)risk=true;
        }
        if(!risk)return original;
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
}
