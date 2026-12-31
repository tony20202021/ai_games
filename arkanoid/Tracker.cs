using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// Coordinates are in the 640x400 DOSBox client, positive Y downwards.
public sealed class Tracker {
    int[] pixels = new int[640*400];
    public int X=-1,Y=-1,Paddle=-1,Target=-1,Hits,Direction;
    public double VX,VY;
    int prevX,prevY,peak;
    long last=-1000;
    bool falling;

    public int Bricks=-1,Reserves=-1,ItemX,ItemY,Balls;
    public string Item="";
    int lifeCandidate=-1,lifeStable;
    public int Round,Removed;
    public bool Resume,Title,HasLaserTarget;
    public int Permanent;
    const int BossGlyph=-2099031913;
    public bool Boss {get{return Active && glyph==BossGlyph && !Practice;}}
    const int RoundThreeGlyph=-1885236203;
    static bool Fixed(int i){
        int row=i/11, col=i%11;
        return ((row==6 || row==14) && col>=3) || (row==10 && col<8);
    }
    bool[] trainingWalls=new bool[165];
    bool Wall(int i){return Practice?trainingWalls[i]:glyph==RoundThreeGlyph && Fixed(i);}
    bool ClearShot(int x){
        if(x<82 || x>=432 || (x-82)%32>=30)return false;
        int col=(x-82)/32;
        for(int i=154+col;i>=0;i-=11){
            if(Wall(i))return false;
            if(Active?occupied[i]:cells[i])return true;
        }
        return false;
    }
    public bool CanShoot(int paddle){return ClearShot(paddle-16)||ClearShot(paddle+16);}
    int LaserAim(){
        int best=int.MinValue,aim=-1;
        for(int col=0;col<11;col++){
            int center=97+32*col;
            if(!ClearShot(center))continue;
            for(int side=-1;side<=1;side+=2){
                int pos=center+side*16;
                if(pos<104||pos>408)continue;
                int score=(ClearShot(center+side*32)?140:0)+columns[col]*20-Math.Abs(pos-Paddle);
                if(score>best){best=score;aim=pos;}
            }
        }
        return aim;
    }
    bool[] cells=new bool[165],occupied=new bool[165];
    int[] missing=new int[165];
    public string Layout {
        get {
            char[] map=new char[occupied.Length];
            for(int i=0;i<map.Length;i++) map[i]=Wall(i)?'2':occupied[i]?'1':'0';
            return new string(map);
        }
    }
    internal bool Practice=false;
    int glyph,pending;
    // Compare the panel glyphs so transitions do not depend on a particular digit.
    int Panel(){
        int hash=17,lit=0;
        for(int y=322;y<=348;y+=2) for(int x=502;x<538;x+=2) {
            int v=Lit(y*640+x)?1:0;
            unchecked {hash=hash*31+v;}
            lit+=v;
        }
        return lit>=24?hash:0;
    }
    public bool Active,ExitOpen,NextRound;
    long gateSeen=-5000;
    int changed;
    public int Width,Aim;
    public bool Laser,Attached,Fire;
    long stuckSince=-1;
    int[] columns=new int[11];
    public int OpeningAim=129;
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
        if(Permanent>0 && Attached && glyph==RoundThreeGlyph)Aim=Bricks==42?OpeningAim:129;
        int laserTarget=Laser?LaserAim():-1;
        HasLaserTarget=laserTarget>=0;
        if(HasLaserTarget)Aim=laserTarget;
        Fire=(Laser && CanShoot(Paddle)) || (Attached && (Math.Abs(Paddle-Aim)<=16 || ms-stuckSince>950));
    }
    bool Lit(int i){return (pixels[i]&0xffffff)!=0;}
    void ReadBoard(long ms){
        if(Lit(360*640+432)&&Lit(368*640+432)&&Lit(380*640+432)&&Lit(352*640+444)) gateSeen=ms;
        ExitOpen=ms-gateSeen<650;
        NextRound=false;
        int panel=Practice?1:Panel(),count=0;
        Title=false;
        if(!Practice && panel==0 && Paddle<0){
            int logo=0;
            for(int y=30;y<=110;y+=4)for(int x=180;x<460;x+=4)if(Lit(640*y+x))logo++;
            Title=logo>500 && !Lit(16*640+70) && !Lit(16*640+438);
        }
        Array.Clear(columns,0,11);
        for(int cell=0;cell<cells.Length;cell++){
            int y=18+16*(cell/11),x=82+32*(cell%11);
            int filled=0;
            // Sample both phases of the checkerboard on dark bricks.
            for(int j=0;j<14;j+=2)
                for(int i=0;i<30;i+=4)
                    if(Lit((y+j)*640+x+i)) filled++;
            if(Practice && !Active)trainingWalls[cell]=pixels[y*640+x]==0x78859c;
            cells[cell]=filled>=22 && !(Practice?trainingWalls[cell]:panel==RoundThreeGlyph && Fixed(cell));
            if(cells[cell]){count++;columns[cell%11]++;}
        }
        int lives=0;
        for(int i=0;i<4;i++){
            int pos=(212+32*(i/2))*640+464+64*(i%2);
            if(White(pos+4)&&White(pos+24)&&White(pos+40)) lives++;
        }
        if(Practice) lives=4;
        bool first=!Active && (Practice? count>0 : panel!=0 && ((count==66 && lives==4) || (Resume && Paddle>=0 && count>0)));
        if(!Active && !first) return;
        if(panel==0){changed=0;return;}
        if(first || panel!=glyph){
            changed=panel==pending?changed+1:1;
            pending=panel;
            if(!first && (changed<4 || count==0 || Paddle<0)) return;
            NextRound=!first; Active=true; Round++;
            if(first && Resume) Round=panel==BossGlyph?33:panel==-1915971465?4:panel==RoundThreeGlyph?3:panel==1362455218?2:1;
            Permanent=Practice?Array.FindAll(trainingWalls,v=>v).Length:panel==RoundThreeGlyph?24:0;
            glyph=panel; changed=0;
            Array.Copy(cells,occupied,cells.Length);
            Array.Clear(missing,0,missing.Length);
            Bricks=count;Reserves=lives;lifeStable=0;
            gateSeen=-5000;ExitOpen=false;stuckSince=-1;
            last=-1000;prevX=prevY=0;
            return;
        }
        changed=0;
        for(int i=0;i<cells.Length;i++){
            if(!occupied[i]) continue;
            missing[i]=cells[i]?0:missing[i]+1;
            if(missing[i]>=3){
                occupied[i]=false;Bricks--;Removed++;
            }
        }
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
        if(HasLaserTarget && Paddle>=0 && Balls==1 && !Fire){
            double trip=(Math.Abs(Aim-Paddle)+Math.Abs(Target-Aim))/510.0+0.13;
            if((VY<0 && Y>225 && Math.Abs(Aim-Paddle)<180) || (VY>0 && (347-Y)/VY>trip))
                return Math.Abs(Aim-Paddle)<=8?0:Math.Sign(Aim-Paddle);
        }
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
                if((Practice ? pixels[y*640+x]==0xf79322 && pixels[(y+9)*640+x+9]==0xf79322 : Ball(y*640+x)) && ++Balls==1) { X=x+5; Y=y+5; }
    }
    public void Update(Bitmap b,long ms) {
        if(b.Width!=640||b.Height!=400) throw new ArgumentException("Expected 640x400");
        var data=b.LockBits(new Rectangle(0,0,640,400),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        try { Marshal.Copy(data.Scan0,pixels,0,pixels.Length); }
        finally { b.UnlockBits(data); }
        Analyze(ms);
    }
    internal Tracker Fork(){
        var t=(Tracker)MemberwiseClone();
        t.pixels=(int[])pixels.Clone();
        t.trainingWalls=(bool[])trainingWalls.Clone();
        t.cells=(bool[])cells.Clone();
        t.occupied=(bool[])occupied.Clone();
        t.missing=(int[])missing.Clone();
        t.columns=(int[])columns.Clone();
        return t;
    }
    internal int[] FramePixels {get{return pixels;}}
    internal void Analyze(long ms){
        Balls=0; Detect(); ReadBoard(ms); FindItem(); AimShot(ms);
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
