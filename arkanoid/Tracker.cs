using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// Coordinates are in the 640x400 DOSBox client, positive Y downwards.
public sealed class Tracker {
    readonly int[] pixels = new int[640*400];
    public int X=-1,Y=-1,Paddle=-1,Target=-1,Hits,Direction;
    public double VX,VY;
    int prevX,prevY,peak;
    long last=-1000;
    bool falling;

    public int Bricks=-1,Reserves=-1,ItemX,ItemY,Balls;
    public string Item="";
    int candidate=-1,stable,lifeCandidate=-1,lifeStable;
    public bool Active,ExitOpen,NextRound;
    long gateSeen=-5000;
    int changed;
    public int Width,Aim;
    public bool Laser,Attached,Fire;
    long stuckSince=-1;
    int[] columns=new int[11];
    void AimShot(long ms){
        Laser=X>=0 && Paddle>=0 && Width<=50 && !White(356*640+Paddle-16) && White(352*640+Paddle-16);
        if(Y>=339 && Paddle>=0 && Math.Abs(X-Paddle)<Width/2+6) {
            if(stuckSince<0) stuckSince=ms;
        } else stuckSince=-1;
        Attached=stuckSince>=0 && ms-stuckSince>=130;
        int best=int.MinValue;
        Aim=256;
        for(int i=0;i<11;i++){
            int center=97+32*i;
            int value=columns[i]*90-Math.Abs(center-Paddle);
            if(value>best){best=value; Aim=center;}
        }
        Aim=Math.Max(104,Math.Min(406,Aim));
        Fire=Laser || (Attached && (Math.Abs(Paddle-Aim)<=16 || ms-stuckSince>950));
    }
    bool Lit(int i){return (pixels[i]&0xffffff)!=0;}
    void ReadBoard(long ms){
        if(Lit(360*640+432)&&Lit(368*640+432)&&Lit(380*640+432)&&Lit(352*640+444)) gateSeen=ms;
        ExitOpen=ms-gateSeen<650;
        bool one=Lit(332*640+520) && !Lit(332*640+514) && !Lit(340*640+514) && Lit(344*640+514);
        changed=Active && !one && Lit(324*640+520) && Lit(346*640+520) && Lit(326*640+514)?changed+1:0;
        NextRound=changed>=4;
        int count=0; Array.Clear(columns,0,11);
        for(int y=66;y<=146;y+=16)
            for(int x=82;x<=402;x+=32){
                int filled=0;
                for(int j=0;j<14;j+=4)
                    for(int i=0;i<30;i+=4)
                        if(Lit((y+j)*640+x+i)) filled++;
                if(filled>=28) {count++; columns[(x-82)/32]++;}
            }
        int lives=0;
        for(int i=0;i<4;i++){
            int pos=(212+32*(i/2))*640+464+64*(i%2);
            if(White(pos+4)&&White(pos+24)&&White(pos+40)) lives++;
        }
        if(!Active && count==66 && lives==4) {Active=true;Bricks=66;Reserves=4;}
        if(!Active) return;
        stable=count==candidate?stable+1:1;
        candidate=count;
        if(stable>=2 && count<Bricks && Bricks-count<=4) Bricks=count;
        lifeStable=lives==lifeCandidate?lifeStable+1:1;
        lifeCandidate=lives;
        if(lifeStable>=3 && Math.Abs(lives-Reserves)==1) Reserves=lives;
    }
    void FindItem(){
        Item="";ItemX=ItemY=-1;
        for(int y=336;y>=160;y-=2)
            for(int x=80;x<=400;x+=32){
                int k=y*640+x;
                if(!Lit(k+4)||Lit(k)||Lit(k+28)||!Lit(k+26)||!Lit(k+8964)||!Lit(k+8986)) continue;
                int mask=0;
                for(int j=2;j<=6;j++)
                    for(int i=8;i<=10;i++) mask=2*mask+(Lit(k+1280*j+2*i)?1:0);
                switch(mask){
                    case 32760: Item="L"; break;
                    case 3134: Item="P"; break;
                    case 7601: Item="D"; break;
                    case 3120: Item="B"; break;
                    case 3704: Item="E"; break;
                    case 4088: Item="C"; break;
                    case 3584: Item="S"; break;
                }
                if(Item!=""){ItemX=x+16;ItemY=y+8;return;}
            }
    }
    public int Assist(int action) {
        if(ExitOpen) {
            if(VY>0 && Y>244 && Paddle>0 && (347-Y)/VY < (410-Paddle)/500.0+0.12)
                return Math.Abs(Target-Paddle)<14?0:Math.Sign(Target-Paddle);
            return 1;
        }
        if(Attached) return Math.Abs(Paddle-Aim)<=16?0:Math.Sign(Aim-Paddle);
        if(Laser && VY<0 && Y>205 && Paddle>=0) return Math.Abs(Aim-Paddle)<18?0:Math.Sign(Aim-Paddle);
        if(Width>55 && VY>0 && Y>240 && Math.Abs(Target-Paddle)<Width/2-9) return 0;
        if(Item==""||Paddle<0||X<0||Balls>1||ItemY<240) return action;
        double drop=(344-ItemY)/145.0;
        double reach=Math.Max(0,Math.Abs(ItemX-Paddle)-Width/2+6)/520.0;
        if(VY>0 && Y>210 && Math.Abs(ItemX-Target)>Width/2 && (347-Y)/VY<drop+Math.Abs(ItemX-Target)/500.0+0.08)
            return Math.Abs(Target-Paddle)<14?0:Math.Sign(Target-Paddle);
        if(Item=="B" && reach<=drop+0.07)
            return Math.Abs(ItemX-Paddle)<=14?0:Math.Sign(ItemX-Paddle);
        if(reach>drop+0.07) return action;
        // Reserve enough time to return to the predicted interception point.
        double back=Math.Abs(ItemX-Target)/520.0;
        if(VY>=0 && (VY<20 || (347-Y)/VY<drop+back+0.10)) return action;
        if(VY<0 && (drop>0.38 || Y<180 && back>0.22)) return action;
        return Math.Abs(ItemX-Paddle)<=14?0:Math.Sign(ItemX-Paddle);
    }
    bool White(int i) { return (pixels[i]&0xffffff)==0xffffff; }
    bool Ball(int i) {
        // Sample the 5x5 sprite once per doubled pixel.
        if (White(i+1282) || !White(i+1280) || White(i+1284) || !White(i+1286)) return false;
        for(int j=2;j<=6;j+=2)
            if(!White(i+j)||!White(i+5120+j)) return false;
        for(int j=0;j<=8;j+=2)
            if(!White(i+3840+j)) return false;
        return White(i+1288)&&White(i+2560)&&!White(i+2562)&&White(i+2564)&&White(i+2566)&&White(i+2568);
    }
    void Detect() {
        X=Y=Paddle=-1;Width=0;
        int start=78;
        for(int x=78;x<=434;x+=2) {
            if(x<434 && White(366*640+x)) continue;
            if(x-start>=40) {Paddle=(start+x)/2;Width=x-start+2;}
            start=x+2;
        }
        for(int y=344;y>=14;y-=2)
            for(int x=78;x<=424;x+=2)
                if(Ball(y*640+x) && ++Balls==1) { X=x+5; Y=y+5; }
    }
    public void Update(Bitmap b,long ms) {
        if(b.Width!=640||b.Height!=400) throw new ArgumentException("Expected 640x400");
        var data=b.LockBits(new Rectangle(0,0,640,400),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        try { Marshal.Copy(data.Scan0,pixels,0,pixels.Length); }
        finally { b.UnlockBits(data); }
        ReadBoard(ms); FindItem(); Balls=0; Detect(); AimShot(ms);
        Direction=0;
        if(ms-last>180) { VX=VY=0; falling=false; peak=0; }
        if(X<0) {Target=-1;return;}
        if(ms>last && (X!=prevX||Y!=prevY)) {
            if(ms-last<=180) {
                double dx=1000.0*(X-prevX)/(ms-last),dy=1000.0*(Y-prevY)/(ms-last);
                double w=(dx*VX<0||dy*VY<0||VY==0)?1.0:0.35;
                VX+=w*(dx-VX); VY+=w*(dy-VY);
                if(dy>0) {falling=true;peak=Y;}
                if(dy<0 && falling) {
                    if(peak>=330 && Paddle>=0 && Math.Abs(prevX-Paddle)<48) Hits++;
                    falling=false;
                }
            }
            last=ms;prevX=X;prevY=Y;
        }
        double goal=X;
        if(VY>0 && Y>160) {
            goal+=VX/VY*(347-Y);
            // Fold the projected path at the two side walls.
            double t=Math.Abs(goal-83)%692;
            goal=83+Math.Min(t,692-t);
        }
        Target=(int)Math.Round(goal);
        if(Paddle>=0 && Math.Abs(Target-Paddle)>14) Direction=Math.Sign(Target-Paddle);
    }
}
