using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Globalization;

// A training drill. Positions and speeds use the same units as Tracker.
public sealed class PracticeWorld {
    const int Left=78, Right=434, Ceiling=14, Radius=5;
    const int MinX=Left+Radius, MaxX=Right-Radius, MinY=Ceiling+Radius;
    public double X,Y,VX,VY,Paddle;
    public int Hits,Remaining,Removed,Deflections;
    public bool Miss;
    public readonly bool[] Cells=new bool[165],Walls=new bool[165];
    double velocity,time;
    readonly bool moving;
    double ObjectX {get{return 256+112*Math.Sin(1.7*time);}}
    const double ObjectY=274;
    public string Map {get{var chars=new char[165];for(int i=0;i<165;i++)chars[i]=Walls[i]?'2':Cells[i]?'1':'0';return new string(chars);}}
    public PracticeWorld(string map,double x,double y,double vx,double vy,double paddle,bool obstacle){
        if(map.Length!=165)throw new ArgumentException("Expected 15 rows of 11 cells");
        for(int i=0;i<165;i++){
            if(map[i]<'0' || map[i]>'2')throw new ArgumentException("Use 0, 1 or 2");
            Walls[i]=map[i]=='2';Cells[i]=map[i]!='0';if(map[i]=='1')Remaining++;
        }
        double speed=Math.Sqrt(vx*vx+vy*vy);
        if(Remaining==0 || !(speed>=50 && speed<=900 && Math.Abs(vy)>0 && x>=MinX && x<=MaxX && y>=MinY && y<=347 && paddle>=104 && paddle<=408))
            throw new ArgumentException("Invalid start or empty board");
        moving=obstacle;X=x;Y=y;VX=vx;VY=vy;Paddle=paddle;
        if(Contact(x,y)>=0 || (moving && Math.Pow(x-ObjectX,2)+Math.Pow(y-ObjectY,2)<289))
            throw new ArgumentException("Ball overlaps a brick or obstacle");
    }
    public PracticeWorld Reset(){return new PracticeWorld(Map,X,Y,VX,VY,Paddle,moving);}
    public static string Generate(Random rng,int kind){
        var map=new char[165];
        int hole=rng.Next(11),row=rng.Next(3,10),height=rng.Next(3,8);
        bool flip=rng.Next(2)==0;
        for(int i=0;i<165;i++){
            int r=i/11,c=i%11;
            if(flip)c=10-c;
            bool filled;
            switch(kind){
                case 0: filled=r>=3 && r<3+height && (c!=hole || r==3);break;
                case 1: filled=r>=2+c && r<=12;break;
                case 2: filled=r>=3 && r<11 && rng.NextDouble()<0.45;break;
                case 3: filled=r>=4 && r<9 && c!=hole;break;
                case 4: filled=r==row && c==hole;break;
                default: filled=r>=3 && r<9;break;
            }
            map[i]=filled?'1':'0';
        }
        return new string(map);
    }
    // A substep advances the ball by at most one pixel per axis.
    int Contact(double x,double y){
        int row=(int)((y-18)/16),col=(int)((x-82)/32);
        for(int j=Math.Max(0,row-1);j<=Math.Min(14,row+1);j++)
            for(int i=Math.Max(0,col-1);i<=Math.Min(10,col+1);i++){
                if(!Cells[j*11+i])continue;
                double dx=Math.Max(0,Math.Abs(x-(97+i*32))-15);
                double dy=Math.Max(0,Math.Abs(y-(25+j*16))-7);
                if(dx*dx+dy*dy<25)return j*11+i;
            }
        return -1;
    }
    public void Advance(int action,double dt){
        if(action<-1 || action>1 || dt<=0 || dt>0.1)throw new ArgumentException();
        int n=(int)Math.Ceiling(dt*1000);
        double h=dt/n;
        for(int k=0;k<n && !Miss && Remaining>0;k++){
            time+=h;
            velocity+=Math.Max(-h*10000,Math.Min(h*10000,action*820-velocity));
            Paddle=Math.Max(104,Math.Min(408,Paddle+velocity*h));
            if(Paddle==104 || Paddle==408)velocity=0;
            double x=X+VX*h,y=Y+VY*h;
            if(x<MinX || x>MaxX){VX=-VX;x=Math.Max(MinX,Math.Min(MaxX,x));}
            if(y<MinY){VY=Math.Abs(VY);y=MinY;}
            int brick=Contact(x,y);
            if(brick>=0){
                bool side=Contact(x,Y)==brick;
                bool vertical=Contact(X,y)==brick;
                if(side || !vertical){VX=-VX;x=X;}
                if(vertical || !side){VY=-VY;y=Y;}
                if(!Walls[brick]){Cells[brick]=false;Remaining--;Removed++;}
            }
            if(moving){
                double a=x-ObjectX,b=y-ObjectY,d=a*a+b*b;
                double dot=VX*a+VY*b;
                if(d>0 && d<289 && dot<0){
                    VX-=2*dot*a/d;VY-=2*dot*b/d;Deflections++;
                    x=ObjectX+17*a/Math.Sqrt(d);y=ObjectY+17*b/Math.Sqrt(d);
                }
            }
            if(VY>0 && Y<=347 && y>=347 && Math.Abs(x-Paddle)<=28){
                double delta=x-Paddle,speed=Math.Sqrt(VX*VX+VY*VY);
                double slope=Math.Abs(delta)<10?0.25:Math.Abs(delta)<20?1:3;
                VY=-speed/Math.Sqrt(1+slope*slope);
                VX=(delta==0?1:Math.Sign(delta))*slope*(-VY);
                y=347;Hits++;
            }
            X=x;Y=y;
            if(y>357)Miss=true;
        }
    }
    static void Rect(int[] p,int x,int y,int w,int h,int color){
        for(int j=0;j<h;j++) for(int i=0;i<w;i++)p[(y+j)*640+x+i]=color;
    }
    public void Render(int[] p){
        Array.Clear(p,0,p.Length);
        // Keep the entire playable area clear of wall pixels. The bottom is open.
        const int thickness=8, rail=0x405876, edge=0x96bcda;
        Rect(p,Left-thickness,Ceiling-thickness,Right-Left+2*thickness,thickness,rail);
        Rect(p,Left-thickness,Ceiling,thickness,400-Ceiling,rail);
        Rect(p,Right,Ceiling,thickness,400-Ceiling,rail);
        Rect(p,Left-2,Ceiling-2,Right-Left+4,2,edge);
        Rect(p,Left-2,Ceiling,2,400-Ceiling,edge);
        Rect(p,Right,Ceiling,2,400-Ceiling,edge);
        for(int i=0;i<Cells.Length;i++) if(Cells[i])
            Rect(p,82+32*(i%11),18+16*(i/11),30,14,Walls[i]?0x78859c:0x228b98+(i/11)*0x050300);
        if(moving) Rect(p,(int)ObjectX-11,263,22,22,0xc43871);
        Rect(p,(int)Paddle-24,352,48,16,0xffffff);
        int x=(int)Math.Round((X-Radius)/2)*2,y=(int)Math.Round((Y-Radius)/2)*2;
        Rect(p,x,y,2*Radius,2*Radius,0xf79322);

    }
    public void Save(int[] pixels,string file){
        using(var b=new Bitmap(640,400,PixelFormat.Format32bppRgb)){
            var d=b.LockBits(new Rectangle(0,0,640,400),ImageLockMode.WriteOnly,b.PixelFormat);
            Marshal.Copy(pixels,0,d.Scan0,pixels.Length);b.UnlockBits(d);
            b.Save(file,ImageFormat.Png);
        }
    }
}
