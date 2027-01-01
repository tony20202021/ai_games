using System;
using System.IO;
using System.Collections.Generic;

public partial class Digger {
    const int Up=273,Down=274,Right=275,Left=276,Fire=282;
    static readonly int[] keys={Right,Up,Left,Down};
    static readonly int[] dx={1,0,-1,0},dy={0,-1,0,1};
    readonly int[] pixels=new int[640*400];
    readonly byte[] map=new byte[320*200];
    readonly bool[] gems=new bool[150],bags=new bool[150];
    readonly List<int> enemies=new List<int>();
    int x,y,remaining,goal=-1,heading=0,held,missing,dead,blocked;
    int[] w;
    FrameWindow view;
    bool closed;
    public static bool PreciseBags,FilterBonus=true;
    // The cherry occupies the top-right spawn. Its stem is green, with red
    // fruit below. Do not mask the cell when the player moves through it.
    bool BonusVisible(){
        int green=0,red=0;
        for(int j=18;j<=32;j++)for(int i=293;i<=306;i++){
            int c=map[j*320+i];
            if(j<=25 && c==2)green++;
            if(j>=26 && c==1)red++;
        }
        return green>=28 && red>=40;
    }
    // Confirm the black stripe across a yellow bag. A dirt/tunnel boundary can
    // have the same total area in black and yellow, but lacks this pattern.
    bool BagStripe(int k){
        for(int row=-1;row<=3;row++){
            int run=0;
            for(int i=-6;i<=6;i++){
                int cell=k+row*320+i;
                if(map[cell]==0)run++;else run=0;
                if(run>=7){
                    int yellow=0;
                    for(int j=cell-6;j<=cell;j++){
                        if(map[j-320]==3)yellow++;
                        if(map[j+320]==3)yellow++;
                    }
                    if(yellow>=5)return true;
                }
            }
        }
        return false;
    }
    public static bool RecordDecisions;
    public static int SearchTarget=-1;
    public static bool SaveBoards,SaveEndings,SaveStalls,SaveRetries,LaneTest,BendTest,ShotTest,WideSearch,SweepSearch,LeftSearch,OuterSweep;
    public static string LoadBoard;
    int beforeAdvice;
    public static Action<Digger,int,bool,int> Examine;
    string folder;
    void Tick(int count){
        if(view==null){Core.Tick(count);Core.Copy(pixels);return;}
        for(int i=0;i<count && !closed;i++){
            Core.Run();Core.Copy(pixels);closed=!view.Present(pixels);
        }
    }
    void Hold(int key){
        if(held==key)return;
        if(held!=0)Core.Press(held,false);
        held=key;if(key!=0)Core.Press(key,true);
    }
    void SavePracticeFrame(string path,int tick){
        Core.SavePractice(path);
        SaveObservation(path+".png",tick);
    }
    void SaveObservation(string path,int tick){
        if(tick==0 && !string.IsNullOrEmpty(LoadBoard) && File.Exists(LoadBoard+".png"))
            File.Copy(LoadBoard+".png",path,true);
        else Core.Save(path);
    }
    public static int CountGems(string file){return GemCells(file).Length;}
    static Digger ObserveImage(string file){
        var bot=new Digger();
        using(var b=new System.Drawing.Bitmap(file)){
            if(b.Width!=640 || b.Height!=400)throw new InvalidDataException("Expected 640x400 observation");
            for(int j=0;j<400;j+=2)for(int i=0;i<640;i+=2)bot.pixels[j*640+i]=b.GetPixel(i,j).ToArgb();
        }
        bot.Read();return bot;
    }
    public static int[] GemCells(string file){
        var bot=ObserveImage(file);var cells=new List<int>();
        for(int i=0;i<150;i++)if(bot.gems[i])cells.Add(i);
        return cells.ToArray();
    }
    public void Read(){
        for(int j=0;j<200;j++)for(int i=0;i<320;i++){
            int c=pixels[1280*j+2*i];
            map[j*320+i]=(byte)(((c&0x800000)!=0?1:0)+((c&0x8000)!=0?2:0));
        }
        ReadMap();
    }
    public static bool SettledGold,TrackLoot;
    readonly int[] bagSeenUntil=new int[150];
    void MaskMovingLoot(int time){
        for(int i=0;i<150;i++){
            if(bags[i] && BagStripe((25+18*(i/15))*320+20+20*(i%15)))bagSeenUntil[i]=time+36;
            if(!gold[i])continue;
            for(int p=i;p>=0 && p>=i-60;p-=15){
                if(bagSeenUntil[p]>time){gold[i]=false;break;}
                if(p!=i && !tunnel[p])break;
            }
        }
    }
    readonly byte[] goldAge=new byte[150];
    void ConfirmGold(){
        for(int i=0;i<150;i++){
            if(!gold[i])goldAge[i]=0;
            else if(goldAge[i]<3)goldAge[i]++;
            gold[i]=goldAge[i]>=3;
        }
    }
    public static bool DetectHobbins;
    // The single eye has a two-pixel pupil shifted toward the direction of travel.
    // k is the centre of its top row, six pixels above the body centre.
    bool SingleEye(int k){
        if(map[k-1]!=3 || map[k+1]!=3 || map[k-2]!=0 || map[k+2]!=0)return false;
        if(map[k-3]!=2 || map[k+3]!=2 || map[k+6*320]!=2)return false;
        int middle=k+2*320;
        if(map[middle]!=0 || map[middle-2]!=3 || map[middle+2]!=3)return false;
        if(!((map[middle-1]==0 && map[middle+1]==3) ||
             (map[middle+1]==0 && map[middle-1]==3)))return false;
        for(int d=-1;d<=1;d++)if(map[k+4*320+d]!=3)return false;
        return true;
    }
    public static bool LocalPlayer,TestLocal;
    static bool PlayerJump(int px,int py,int cx,int cy){
        return px>0 && py>0 && Math.Abs(cx-px)+Math.Abs(cy-py)>32;
    }
    void ReadMap(){
        remaining=0;enemies.Clear();
        for(int id=0;id<150;id++){
            int k=(25+18*(id/15))*320+20+20*(id%15);
            int green=0,yellow=0,black=0;
            for(int j=-5;j<=5;j++)for(int i=-6;i<=6;i++){
                int c=map[k+j*320+i];
                if(c==2)green++;else if(c==3)yellow++;else if(c==0)black++;
            }
            int bands=0;
            if(green>=37 && black>=12){
                for(int j=-4;j<=4;j++){
                    int run=0;
                    for(int i=-6;i<=7;i++){
                        if(map[k+320*j+i]==2)run++;else run=0;
                        if(run>=5){bands++;break;}
                    }
                }
            }
            gems[id]=bands>=3;
            bags[id]=yellow>=64 && black>=28 && green<=12 && (!PreciseBags || BagStripe(k));
            gold[id]=yellow>=45 && yellow<64 && black>=73 && green<=3;
            tunnel[id]=black>=65 || gold[id];
            if(gems[id])remaining++;
        }
        bool bonus=FilterBonus && BonusVisible();
        int best=0,bx=-1,by=-1;
        for(int j=18;j<195;j++)for(int i=5;i<315;i++){
            int k=j*320+i;
            if(DetectHobbins && map[k]==3 && j<194 && SingleEye(k))enemies.Add(k+6*320);
            if(map[k]==2 && map[k+1]==2 && map[k-3]==0 && map[k+4]==0 &&
                map[k-1]==3 && map[k+2]==3 && map[k-320]==2 && map[k+320]==2)
                {
                bool duplicate=false;
                foreach(int e in enemies)if(Math.Abs(e%320-i)<5 && Math.Abs(e/320-j)<6)duplicate=true;
                if(!duplicate)enemies.Add(k);
            }
            if(map[k]!=1 || map[k+1]!=1 || map[k-1]!=1 || map[k-320]!=1 || map[k+320]!=1 ||
                map[k-321]!=1 || map[k+321]!=1 || map[k+319]!=1 || map[k-319]!=1)continue;
            if(LocalPlayer && PlayerJump(x,y,i,j))continue;
            if(bonus && i>=292 && i<=307 && j>=26 && j<=32)continue;
            int red=0,black=0;
            for(int v=-4;v<=4;v++)for(int u=-5;u<=5;u++){
                byte c=map[k+v*320+u];
                if(c==1)red++;else if(c==0)black++;
            }
            int score=red+black/2;
            if(black>=13 && score>best){best=score;bx=i;by=j;}
        }
        if(bx>=0 && Math.Abs(bx-x)+Math.Abs(by-y)<=1)blocked++;else blocked=0;
        x=bx;y=by;
    }
    static int Col(int a){return Math.Max(0,Math.Min(14,(a-10)/20));}
    static int Row(int b){return Math.Max(0,Math.Min(9,(b-16)/18));}
    static int Dist(int a,int b){return Math.Abs(a%15-b%15)+Math.Abs(a/15-b/15);}
    int Danger(int id){
        int danger=0;
        foreach(int e in enemies){
            int d=Math.Abs(20+20*(id%15)-e%320)+Math.Abs(25+18*(id/15)-e/320);
            danger+=Math.Max(0,48-d);
        }
        return danger;
    }
    public static bool BagColumn,TestBagColumn;
    bool UnderBag(int gem){
        // Only change the priority of a short continuous column. A lone
        // remaining gem must still be reachable.
        for(int p=gem-15;p>=0 && p>=gem-60;p-=15){
            if(bags[p])return true;
            if(!gems[p] && !tunnel[p])break;
        }
        return false;
    }
    int Target(int here){
        int chosen=-1,best=int.MinValue;
        for(int i=0;i<150;i++)if(gems[i]){
            int neighbors=0;
            for(int j=0;j<150;j++)if(gems[j] && Dist(i,j)==1)neighbors++;
            int score=-100*Dist(i,here)+w[0]*neighbors-w[1]*Danger(i)+(i==goal?w[2]:0);
            if(BagColumn && UnderBag(i))score-=w[6];
            if(memory!=null)score-=memory.failed[i]*w[7];
            if(score>best){best=score;chosen=i;}
        }
        return chosen;
    }
    int Move(int here){
        if(brain!=null && blocked<4 && goal>=0)return Predict(here);
        return Rule(here);
    }
    int Rule(int here){
        int best=int.MinValue,dir=heading;
        for(int d=0;d<4;d++){
            int a=here%15+dx[d],b=here/15+dy[d];
            if(a<0 || a>=15 || b<0 || b>=10)continue;
            int next=b*15+a;
            int score=(goal<0?0:-100*Dist(next,goal))+(gems[next]?65:0)
                -w[3]*Danger(next)+(heading==d?w[4]:0)-(bags[next]?w[5]:0)
                -(b>0 && bags[next-15]?w[6]:0);
            if(blocked>5 && d==heading)score-=500;
            if(score>best){best=score;dir=d;}
        }
        return dir;
    }
    bool CanShoot(){
        foreach(int e in enemies){
            int a=e%320-x,b=e/320-y;
            if(Math.Abs(a*dy[heading]-b*dx[heading])<9 && a*dx[heading]+b*dy[heading]>0)return true;
        }
        return false;
    }
    // Digit ink area and first scanline width. Reject incomplete HUD redraws.
    static int Digit(int area,int top){
        switch(area*10+top){
            case 788:return 0; case 312:return 1; case 738:return 2;
            case 706:return 3; case 522:return 4; case 737:return 5;
            case 838:return 6; case 438:return 7; case 735:return 8;
            case 698:return 9; default:return -1;
        }
    }
    int Points(){
        int value=0;
        for(int pos=0;pos<6;pos++){
            int ink=0,top=0;
            for(int j=0;j<12;j++)for(int i=0;i<10;i++)
                if(map[j*320+pos*12+i]==2){ink++;if(j==0)top++;}
            if(pos==0 && ink==0)continue;
            int digit=Digit(ink,top);
            if(digit<0)return -1;
            value=value*10+digit;
        }
        return value;
    }
    public static int PracticeCycles=800;
    public static bool AutoStart,EarlyRiskOnly;
    static bool EarlyLayout(int initial){
        return initial==30 || initial==41 || initial==51 || initial==65;
    }
    int CountColor(int x0,int y0,int x1,int y1,int color){
        int n=0;
        for(int j=y0;j<y1;j++)for(int i=x0;i<x1;i++)if(map[320*j+i]==color)n++;
        return n;
    }
    public string Screen(){
        if(CountColor(80,0,240,12,2)>420 && CountColor(0,0,70,12,2)<20 &&
            CountColor(190,0,240,12,2)>70)return "continue";
        if(CountColor(0,18,320,20,1)>550 && CountColor(0,179,320,181,1)>550 &&
            CountColor(90,0,230,12,3)>170)return "title";
        if(CountColor(0,20,60,106,0)>4900 && CountColor(70,36,250,54,1)>300 && CountColor(90,65,230,82,3)>230 &&
           CountColor(105,86,215,104,3)>170 && CountColor(0,110,320,190,0)>23500)
            return "initials";
        // PLAYER and NEW HIGH SCORE appear one observation before the prompt.
        if(remaining==0 && CountColor(105,0,205,12,1)>120 &&
           CountColor(70,36,250,54,1)>160 && CountColor(0,55,320,190,0)>42000)
            return "score_draw";
        return "";
    }
    int MenuKey(string screen,int t){
        if(screen=="transition" || screen=="score_draw")return 0;
        if(screen=="initials"){
            if(t==0)return 98; // B
            if(t==12)return 111; // O
            if(t==24)return 116; // T
            if(t==42)return 13;
        }else if(t==0)return 32;
        return 0;
    }
    int Play(int frames,int[] weights,int trial){
        Array.Clear(goldAge,0,goldAge.Length);Array.Clear(bagSeenUntil,0,bagSeenUntil.Length);overhead=-1;dodgeUntil=sideRetry=sideUntil=0;
        Array.Clear(fallingUntil,0,fallingUntil.Length);
        ResetApproaches();leg=0;routeStarted=RouteSearch?0:-1000;followUntil=adviceUntil=escapeUntil=0;escapeDir=moving=-1;seenAt=-100;
        memory=layered && weights.Length==8?new RouteMemory():null;
        plan=new Plan();ignoreBag=-1;retryAfter=0;
        w=weights;goal=-1;heading=0;missing=dead=blocked=0;
        int min=150,first=-1,shots=0,fireWait=0,decisions=0,prev=150,older=150;
        boardStraight=false;routeBoard=RouteRows==null && book.Count==0;
        int confirmed=-1,lastReading=-1,board=0,previousGems=-1,bestCompleted=-1;
        bool titleSeen=false;
        bool earlyLayout=false;
        var endings=new HashSet<string>();
        var stallHistory=new EndgameHistory();
        int lastRoute=-1,lastTarget=-1;
        x=y=-1;
        string lastMenu="";int menuStart=0;
        string label=trial<0?"play":"trial-"+trial;
        using(var record=RecordDecisions?new System.IO.Compression.GZipStream(File.Create(Path.Combine(folder,label+".frames.gz")),System.IO.Compression.CompressionLevel.Fastest):null)
        using(TextWriter log=view==null?(TextWriter)new StreamWriter(Path.Combine(folder,label+".csv")):TextWriter.Null){
            log.WriteLine("frame,x,y,gems,enemies,goal,direction,fire,strategy,phase,reason,bagCount,goldCount,points,respawns,penalties,avoidGoal");
            for(int t=0;!closed && (view!=null || t<frames);t+=3){
                Read();
                if(TrackLoot)MaskMovingLoot(t);
                if(SettledGold)ConfirmGold();
                if(record!=null)record.Write(map,0,map.Length);
                {
                    string menu=Screen();
                    // A partially drawn title can look like the player near the top.
                    if(menu=="" && remaining==0 && (lastMenu=="initials" ||
                       (lastMenu=="transition" && t-menuStart<60)))menu="transition";
                    if(menu!=lastMenu){
                        if(lastMenu!=""){
                            Array.Clear(goldAge,0,goldAge.Length);Array.Clear(bagSeenUntil,0,bagSeenUntil.Length);overhead=-1;dodgeUntil=sideRetry=sideUntil=0;
                            Hold(0);goal=-1;plan=new Plan();fireWait=missing=blocked=0;
                            boardStraight=false;routeBoard=RouteRows==null && book.Count==0;previousGems=-1;earlyLayout=false;routeStarted=-1000;escapeUntil=adviceUntil=0;heading=0;seenAt=-100;
                            if(memory!=null)memory=new RouteMemory();
                        }
                        if(view==null && menu!="" && trial<0)Core.Save(Path.Combine(folder,menu+"-"+t+".png"));
                        if(menu=="title")titleSeen=true;
                        lastMenu=menu;menuStart=t;
                    }
                    if(menu!=""){
                        if(view==null && AutoStart && menu=="initials" && t-menuStart==33)Core.Save(Path.Combine(folder,"entered-"+t+".png"));
                        int key=(view!=null || AutoStart)?MenuKey(menu,(t-menuStart)%120):0;
                        Hold(key);
                        if(view==null)log.WriteLine(string.Join(",",t,-1,-1,0,0,-1,-1,0,"Menu",menu,key,0,0,confirmed,0,0,-1));
                        Tick(3);continue;
                    }
                }
                if(titleSeen && x>=0 && remaining>=10){
                    bestCompleted=Math.Max(bestCompleted,confirmed);
                    confirmed=lastReading=-1;
                    titleSeen=false;
                }
                int reading=Points();
                if(reading>=0 && reading==lastReading && reading%25==0)confirmed=Math.Max(confirmed,reading);
                lastReading=reading;
                bool shoot=false;
                if(x>=0){
                    int absent=missing;
                    bool boardStart=held==0 && remaining>=10 && Math.Abs(x-160)<=6 && Math.Abs(y-187)<=5 &&
                       (previousGems<0 || (absent>=10 && remaining>previousGems+8));
                    if(boardStart){
                        stallHistory.Observe(null);
                        routeBoard=MatchRouteBoard();routeStarted=-1000;
                        earlyLayout=EarlyLayout(remaining);
                    }
                    if(remaining>65)earlyLayout=false;
                    if(SaveBoards && boardStart){
                        string path=Path.Combine(folder,"board-"+(++board)+".gz");
                        SavePracticeFrame(path,t);
                        File.AppendAllText(Path.Combine(folder,"starts.csv"),string.Join(",",board,t,x,y,remaining,Points())+Environment.NewLine);
                    }
                    // Save the state where an emergency route would actually begin.
                    if(SaveStalls && (t==0 || absent>=10)){
                        string visible=remaining>0 && remaining<=5 && Math.Abs(x-160)<=8 && Math.Abs(y-187)<=8?
                            VisibleTargets():null;
                        stallHistory.Observe(visible);

                    }
                    if(SaveEndings && (!SaveStalls || stallHistory.Count==FirstFallback) && held==0 && absent>=10 && remaining>=1 && remaining<=5 &&
                       Math.Abs(x-160)<=6 && Math.Abs(y-187)<=5 && reading>=0){
                        var cells=new List<int>();
                        for(int g=0;g<150;g++)if(gems[g])cells.Add(g);
                        string key=string.Join("-",cells);
                        if(endings.Add(key)){
                            string file="ending-"+key+".gz";
                            SavePracticeFrame(Path.Combine(folder,file),t);
                            File.AppendAllText(Path.Combine(folder,"starts.csv"),string.Join(",",0,t,x,y,remaining,reading,file)+Environment.NewLine);
                        }
                    }
                    previousGems=remaining;
                    missing=0;decisions++;
                    if(first<0){first=remaining;if(view==null)SaveObservation(Path.Combine(folder,label+"-start.png"),t);}
                    int stable=Math.Max(remaining,Math.Max(prev,older));
                    older=prev;prev=remaining;
                    min=Math.Min(min,stable);
                    int here=Col(x)+Row(y)*15;
                    if(memory!=null && memory.Observe(t,here,stable,absent)){
                        plan=new Plan();goal=-1;fireWait=0;
                    }
                    bool ready=fireWait<=0;
                    int axis=heading%2==0?Math.Abs(x-20-Col(x)*20):Math.Abs(y-25-Row(y)*18);
                    if(layered){
                        if(FinishStraight || SkipAimLast || CrossCases || Forecast || BreakAway || KeepLead || CrossSafe || DodgeDrop || HasRoutes || AimLast || SafeDescent || Guard || EarlyTurns || ShaftOnly || GroupEscape || RiskEstimate!=null)Track(t);
                        if(FallingPath || DodgeDrop || ShaftExit)NoteBag(here,t);
                        Strategy(here,t,ready);
                        if(memory!=null && plan.aim==Aim.Emerald)memory.target=plan.target;
                        int priorDirection=heading;
                        heading=Tactics(here,t,axis<=4 || blocked>=4,out shoot);
                        if(Intercept && CrossFire && ready && !shoot && priorDirection==heading && CrossingShot(here,heading)){
                            shoot=true;reason="cross_fire";
                        }
                        if(BreakAway)heading=TurnAway(here,t,heading,shoot);
                        beforeAdvice=heading;
                        if(RiskEstimate!=null && (!EarlyRiskOnly || earlyLayout))heading=Advise(here,t,heading,shoot);
                        if(SafeDescent)heading=CheckDescent(here,t,heading);
                        if(routeBoard && HasRoutes && (t==0 || absent>=10)){
                            if(SaveRetries && lastRoute>=0 && !boardStart && held==0 && remaining>0 &&
                               remaining<=FinishLimit && gems[lastTarget] && Math.Abs(x-160)<=6 && Math.Abs(y-187)<=5){
                                string file="retry-"+lastTarget+"-"+t+".gz";
                                SavePracticeFrame(Path.Combine(folder,file),t);
                                File.AppendAllText(Path.Combine(folder,"retries.csv"),
                                    string.Join(",",lastRoute,t,lastTarget,remaining,file)+Environment.NewLine);
                            }
                            if(t==0 && PriorAttempts!=null)ResumeStall(PriorAttempts);
                            ArmFinish(t);
                            lastRoute=routeStarted==t?t:-1;lastTarget=FinishTarget;
                        }
                        if(routeBoard && HasRoutes && remaining<=FinishLimit && TurnToNeighbor(t)){
                            heading=2;shoot=false;reason="route_5";
                            plan.aim=Aim.Emerald;plan.phase=Phase.Travel;goal=plan.target=27;
                        }else if((RouteSearch || (routeBoard && HasRoutes)) && remaining<=FinishLimit && gems[FinishTarget]){
                            if(RouteSearch && absent>=10){leg=0;routeStarted=t;}
                            if(!RouteSearch && (blocked>=6 || FallCost(here)>0))routeStarted=-1000;
                            if(t-routeStarted<270 && blocked<6){
                                plan.aim=Aim.Emerald;plan.phase=Phase.Travel;goal=plan.target=FinishTarget;
                                heading=FinishRoute(ready,out shoot);
                            }
                        }
                    }else{
                        goal=Target(here);
                        if(axis<=4 || blocked>=4)heading=Move(here);
                        shoot=ready && CanShoot();
                    }
                    if(BreakCycle)heading=ChangeOpening(t,t==0 || absent>=10,here,heading,shoot);
                    if(Examine!=null)Examine(this,t,shoot,fireWait);
                    Hold(keys[heading]);
                    if(shoot){shots++;fireWait=layered?w[5]:50;}
                }else{
                    missing++;
                    if(missing==1 && TurnDuringGap(t)){
                        heading=1;Hold(keys[heading]);reason="route_gap";
                    }else reason="unseen";
                    if(missing==10 && first>=0){dead++;goal=-1;plan=new Plan();}
                    if(missing>8)Hold(0);
                }
                if(view==null)log.WriteLine(string.Join(",",t,x,y,remaining,enemies.Count,goal,heading,shoot?1:0,
                    layered?plan.aim.ToString():"Direct",plan.phase,reason,Array.FindAll(bags,b=>b).Length,Array.FindAll(gold,b=>b).Length,confirmed,
                    memory==null?0:memory.spawnCount,memory==null?0:memory.penalties,memory==null?-1:memory.previous));
                if(shoot)Core.Press(Fire,true);
                Tick(3);fireWait-=3;
                if(shoot)Core.Press(Fire,false);
            }
        }
        Hold(0);if(view==null)Core.Save(Path.Combine(folder,label+"-end.png"));
        recordedShots=shots;
        int score=Math.Max(bestCompleted,confirmed);
        if(view==null && frames>=500 && score<0)throw new InvalidDataException("No stable score on screen");
        Console.WriteLine("trial={0} first={1} min={2} lostTrack={3} shots={4} decisions={5} points={6}",trial,first,min,dead,shots,decisions,score);
        return score;
    }
    int recordedShots;
    public static Func<int[],double> RiskChallenger;
    public static bool ChallengerFirst;
    public static bool TestBridge,TestIntercept;
    public static int PairedTrials;
    public static string PairRoute,PairBaseline;
    void ComparePolicies(int frames,int[] weights,int delay){
        // No shared planner memory, identical first image and emulated machine.
        Core.CaptureDecision();
        var initial=(int[])pixels.Clone();
        int oldTarget=FinishTarget;
        var savedRisk=RiskEstimate;
        bool oldStraight=FinishStraight;
        using(var log=new StreamWriter(Path.Combine(folder,"comparison.csv"))){
            log.WriteLine("start,delay,order,variant,frames,points,shots");
            for(int i=0;i<PairedTrials;i++)for(int order=0;order<2;order++){
                bool candidate=((i+order)%2==1)!=ChallengerFirst;
                if(PairRoute!=null){
                    ParseRoutes(new string[0]);
                    if(candidate)LoadRoutes(PairRoute);
                    else if(PairBaseline!=null)LoadRoutes(PairBaseline);
                }else if(TestBridge)BridgeTurn=candidate;
                else if(TestIntercept)Intercept=candidate;
                else if(TestTwin)TwinGuard=candidate;
                else if(TestShaft)ShaftExit=candidate;
                else if(TestBagColumn)BagColumn=candidate;
                else if(TestCycle)BreakCycle=candidate;
                else if(TestLocal)LocalPlayer=candidate;
                else if(TestMine)SafeMine=candidate;
                else if(TestClearance)ClearanceRisk=candidate;
                else if(TestJunction)JunctionRisk=candidate;
                else if(TestEscape)EscapeLookahead=candidate;
                else if(TestTurnShot)WaitForTurn=candidate;
                else if(RiskChallenger!=null)RiskEstimate=candidate?RiskChallenger:savedRisk;
                else FinishStraight=candidate;
                FinishTarget=oldTarget;
                string name=candidate?"candidate":"rules";
                string dir=Directory.CreateDirectory(Path.Combine(folder,i+"-"+name)).FullName;
                Core.RestoreDecision();
                var player=new Digger{folder=dir,layered=true};
                Array.Copy(initial,player.pixels,initial.Length);
                int score=player.Play(frames,weights,-1);
                log.WriteLine(string.Join(",",i,delay,order,name,frames,score,player.recordedShots));
                log.Flush();
            }
        }
        if(TestBridge)BridgeTurn=false;
        if(TestIntercept)Intercept=false;
        RiskEstimate=savedRisk;
        if(TestTwin)TwinGuard=false;
        if(TestShaft)ShaftExit=false;
        if(TestBagColumn)BagColumn=false;
        if(TestCycle)BreakCycle=false;
        if(TestLocal)LocalPlayer=false;
        if(TestMine)SafeMine=false;
        if(TestClearance)ClearanceRisk=false;
        if(TestJunction)JunctionRisk=false;
        if(TestEscape)EscapeLookahead=false;
        if(TestTurnShot)WaitForTurn=false;
        FinishStraight=oldStraight;FinishTarget=oldTarget;
    }
    public static void Run(string root,string folder,bool watch,int frames,int trials,int seed,string policy,string model,bool layered,int delay){
        var bot=new Digger{folder=folder,layered=layered};
        if(!string.IsNullOrEmpty(model))bot.LoadModel(model);
        if(!File.Exists(policy))throw new FileNotFoundException("Missing Digger policy",policy);
        int[] best=Array.ConvertAll(File.ReadAllText(policy).Trim().Split(','),int.Parse);
        if(best.Length!=7 && !(layered && best.Length==8 && best[7]>=0 && best[7]<=2000))
            throw new InvalidDataException("Expected seven policy parameters and optional route penalty");

        Core.Start(root,"DIGGER.COM",watch?800:PracticeCycles);
        try{
            if(watch)bot.view=new FrameWindow("Digger | AI Games");
            bot.Tick(500+delay);if(bot.closed)return;
            bot.Hold(32);bot.Tick(6);bot.Hold(0);bot.Tick(65);
            if(!string.IsNullOrEmpty(LoadBoard)){
                Core.LoadPractice(LoadBoard);
                // The first presented image after unserialization may still
                // be from startup. Do not feed stale pixels to the planner.
                string image=LoadBoard+".png";
                if(File.Exists(image)){
                    var screen=ObserveImage(image);
                    Array.Copy(screen.pixels,bot.pixels,bot.pixels.Length);
                }else bot.Tick(4); // Legacy snapshots did not save the image.
                bot.Read();
                string meta=Path.Combine(Path.GetDirectoryName(LoadBoard),"starts.csv");
                string retries=Path.Combine(Path.GetDirectoryName(LoadBoard),"retries.csv");
                if(Path.GetFileName(LoadBoard).StartsWith("retry-") && File.Exists(retries)){
                    bool found=false;
                    foreach(string line in File.ReadLines(retries)){
                        var a=line.Split(',');
                        if(a.Length!=5 || a[4]!=Path.GetFileName(LoadBoard))continue;
                        int target=int.Parse(a[2]);
                        if(target<0 || target>=150 || !bot.gems[target] || bot.remaining!=int.Parse(a[3]) ||
                           Math.Abs(bot.x-160)>8 || Math.Abs(bot.y-187)>8)
                            throw new InvalidDataException("Mismatched retry checkpoint");
                        found=true;
                    }
                    if(!found)throw new InvalidDataException("Missing retry start");
                }else if(File.Exists(meta)){
                    bool found=false;
                    foreach(string line in File.ReadLines(meta)){
                        var a=line.Split(',');
                        if((a.Length>6?a[6]:"board-"+a[0]+".gz")!=Path.GetFileName(LoadBoard))continue;
                        found=true;
                        if(bot.remaining!=int.Parse(a[4]) || bot.Points()!=int.Parse(a[5]) ||
                            Math.Abs(bot.x-int.Parse(a[2]))>6 || Math.Abs(bot.y-int.Parse(a[3]))>6)
                            throw new InvalidDataException("Stale or mismatched practice board");
                    }
                    if(!found)throw new InvalidDataException("Missing practice start");
                }
            }
            if(PairedTrials>0){bot.ComparePolicies(frames,best,delay);return;}
            if(LaneTest){
                int initialCount=bot.remaining;
                if(initialCount!=1 && (!RouteSearch || SearchTarget<0 || initialCount>5))
                    throw new InvalidDataException("Provide SearchTarget for a group of up to five gems");
                FinishTarget=SearchTarget>=0?SearchTarget:Array.IndexOf(bot.gems,true);
                if(FinishTarget<0 || !bot.gems[FinishTarget])throw new InvalidDataException("Missing search target");
                if(initialCount>1)FinishCluster=true;
                if(FinishTarget%15<7 || FinishTarget/15>=8)throw new InvalidDataException("Expected a gem in the upper right");
                // Keep the exact validated image synchronized with the
                // emulator snapshot. RestoreDecision does not advance it.
                var initial=(int[])bot.pixels.Clone();
                Core.CaptureDecision();
                int[] columns={-1,7,8,9,10,11,12,13,14};
                if(ShotTest){
                    var choices=new List<int>();
                    foreach(int col in new[]{-1,12,13,14})for(int ticks=0;ticks<=30;ticks+=3)choices.Add(100*ticks+col+1);
                    columns=choices.ToArray();
                }
                if(BendTest){
                    var routes=new List<int>();
                    for(int row=8;row>=Math.Max(4,FinishTarget/15+2);row--)
                        for(int col=9;col<=13;col++)routes.Add(row*15+col);
                    columns=routes.ToArray();
                }
                if(RouteSearch){
                    var routes=new List<int>();
                    int firstCol=LeftSearch?2:OuterSweep?13:SweepSearch?9:WideSearch?7:11;
                    int lastCol=OuterSweep?14:firstCol+3;
                    foreach(int h in new[]{183,159,135})
                        for(int row=8;row>=FinishTarget/15+2;row--)
                            for(int col=firstCol;col<=lastCol;col++)routes.Add(h*150+row*15+col);
                    columns=routes.ToArray();
                }
                string result=Path.Combine(folder,"lanes.csv");
                File.WriteAllText(result,"trial,column,points,bend,follow,shotY,sweep,target,initialGems"+Environment.NewLine);
                for(int trial=0;trial<2*columns.Length;trial++){
                    Core.RestoreDecision();Array.Copy(initial,bot.pixels,initial.Length);
                    // A restored trial has no previous position for the local player filter.
                    bot.x=bot.y=-1;bot.Read();
                    if(bot.remaining!=initialCount || !bot.gems[FinishTarget] || Math.Abs(bot.x-160)>8 || Math.Abs(bot.y-187)>8)
                        throw new InvalidDataException("Mismatched lane start "+trial);
                    FinishColumn=columns[trial<columns.Length?trial:columns.Length*2-1-trial];
                    if(ShotTest){FollowShot=FinishColumn/100;FinishColumn=FinishColumn%100-1;}
                    if(BendTest){FinishBend=FinishColumn/15;FinishColumn%=15;}
                    if(RouteSearch){
                        bot.sweep=SweepSearch;bot.openingShot=FinishColumn/150;
                        FinishBend=(FinishColumn%150)/15;
                        bot.exitY=25+18*FinishBend;
                        bot.routeColumn=FinishColumn%15;FinishColumn=-1;
                    }
                    int points=bot.Play(frames,best,trial);
                    File.AppendAllText(result,string.Join(",",trial,RouteSearch?bot.routeColumn:FinishColumn,points,FinishBend,FollowShot,bot.openingShot,bot.sweep?1:0,FinishTarget,initialCount)+Environment.NewLine);
                }
                return;
            }
            if(trials==0){bot.Play(frames,best,-1);return;}
            Core.Snapshot();
            var rng=new Random(seed);
            int record=int.MinValue;
            string report=Path.Combine(folder,"search.csv");
            File.WriteAllText(report,"trial,points,weights"+Environment.NewLine);
            for(int i=0;i<trials;i++){
                Core.Restore();Core.Copy(bot.pixels);
                int[] weights=(int[])best.Clone();
                if(i>0){
                    int[] range=layered?new[]{100,12,200,24,80,110,250}:new[]{100,12,200,22,80,480,250};
                    for(int j=0;j<2;j++){int k=rng.Next(7);weights[k]=rng.Next(layered && k==5?18:0,range[k]+1);}
                }
                int score=bot.Play(frames,weights,i);
                File.AppendAllText(report,i+","+score+","+string.Join("/",weights)+Environment.NewLine);
                if(score>record){
                    record=score;best=weights;
                    File.WriteAllText(Path.Combine(folder,layered?"policy.plan":"policy.txt"),string.Join(",",best)+Environment.NewLine);
                }
            }
        }finally{if(bot.view!=null)bot.view.Dispose();Core.Close();}
    }
}
