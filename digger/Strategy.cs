using System;
using System.Collections.Generic;

// Strategy is persistent. Tactics returns one movement and an optional fire request.
public partial class Digger {
    enum Aim { None, Emerald, Escape, Shoot, Trap, Mine, Gold, Explore }
    enum Phase { Travel, Undercut, Clear, Wait, Recover, Align, Trigger }
    sealed class Plan {
        public Aim aim;
        public Phase phase;
        public int target=-1,via=-1,exit=-1,started,until;
    }
    Plan plan=new Plan();
    string reason="start";
    bool layered;
    int ignoreBag=-1,retryAfter;
    readonly bool[] tunnel=new bool[150],gold=new bool[150];
    // Track failed approaches only after a long disappearance and a return to the start.
    // A missing sprite alone is not proof of a death.
    public static bool VaryStart;
    sealed class RouteMemory {
        public int stalled,detour=-1;
        public int Opening(int now,int here,int target){
            if(!VaryStart || stalled<2 || lowest>8 || now-launch>=75 || target<0)return -1;
            if(now==launch && here==142){
                // Probe different entry columns after a series of failed lives.
                int side=target%15>=7?1:-1;
                int[] offsets={5,-3,2,7,-6,4,-1};
                int col=7+side*offsets[(stalled-2)%offsets.Length];
                detour=135+col;
            }
            if(here==detour || here/15!=9)detour=-1;
            return detour;
        }
        public readonly int[] path=new int[150],failed=new int[150],avoid=new int[150];
        public int target=-1,previous=-1,penalties,spawnCount;
        int last=-1,lowest=151,lastChange,launch,initial=151;
        bool left;
        public bool Observe(int now,int here,int stable,int absent){
            bool respawn=absent>=10 && here==142 && left;
            if(respawn){
                spawnCount++;detour=-1;
                if(now-launch>=60 && lastChange<=launch)stalled++;else stalled=0;
                if(target>=0 && stable>=lowest && now-lastChange>=480 && now-launch>=60){
                    for(int i=0;i<150;i++){
                        avoid[i]=Math.Min(6,avoid[i]/2+path[i]);
                        if(failed[i]>0)failed[i]--;
                    }
                    failed[target]=3;
                    previous=target;penalties++;
                }
                left=false;launch=now;last=-1;target=-1;
                Array.Clear(path,0,path.Length);
            }
            if(here!=142)left=true;
            if(stable>0 && stable<150){
                if(stable<lowest || stable>initial+6 || stable>=lowest+10){
                    initial=lowest=stable;stalled=0;detour=-1;
                    lastChange=now;previous=-1;target=-1;
                    Array.Clear(avoid,0,avoid.Length);Array.Clear(failed,0,failed.Length);
                    Array.Clear(path,0,path.Length);
                }
            }
            if(last!=here){path[here]=Math.Min(3,path[here]+1);last=here;}
            return respawn;
        }
    }
    RouteMemory memory;
    public static int FinishColumn=-1,FinishTarget=29,FinishBend=-1;
    public static int FollowShot;
    public static bool RouteSearch,FinishFew;
    static readonly Dictionary<int,List<int[]>> finishRoutes=new Dictionary<int,List<int[]>>();
    static readonly Dictionary<string,int[]> priorityClusters=new Dictionary<string,int[]>();
    static readonly Dictionary<string,int[]> clusterRoutes=new Dictionary<string,int[]>();
    static readonly Dictionary<int,int[]> columnRoutes=new Dictionary<int,int[]>();
    static readonly Dictionary<string,int[]> retryClusters=new Dictionary<string,int[]>();
    static readonly Dictionary<int,int[]> recoveries=new Dictionary<int,int[]>();
    static readonly Dictionary<int,List<int[]>> reserves=new Dictionary<int,List<int[]>>();
    static readonly Dictionary<string,List<int[]>> fallbackRoutes=new Dictionary<string,List<int[]>>();
    static readonly HashSet<int> uncoveredSingles=new HashSet<int>();
    static readonly Dictionary<int,int[]> belowRoutes=new Dictionary<int,int[]>();
    public static void LoadRoutes(string path){
        ParseRoutes(System.IO.File.ReadLines(path));
    }
    static void ParseRoutes(IEnumerable<string> lines){
        fallbackRoutes.Clear();uncoveredSingles.Clear();finishRoutes.Clear();priorityClusters.Clear();retryClusters.Clear();clusterRoutes.Clear();belowRoutes.Clear();reserves.Clear();columnRoutes.Clear();recoveries.Clear();
        foreach(string line in lines){
            if(string.IsNullOrWhiteSpace(line))continue;
            var parts=line.Split('|');
            int[] a=Array.ConvertAll(parts[0].Split(','),int.Parse);
            if((a.Length!=4 && ((a.Length<5 || a.Length>8) || a[4]!=1)) ||
               (a.Length>=6 && (a[5]<9 || a[5]>14)) || (a.Length>=7 && (a[6]<8 || a[6]>12)) || (a.Length==8 && (a[7]<8 || a[7]>14)) || a[0]<0 || a[0]>=120 || a[0]%15<7 || a[1]<(a.Length>=5?2:7) || a[1]>14 ||
               a[2]<a[0]/15+2 || a[2]>(a.Length>=5?9:8) || a[3]<25 || a[3]>187)
                throw new System.IO.InvalidDataException("Invalid route "+line);
            if(parts.Length==2 && parts[1]=="column"){
                if(a[0]%15!=a[1])throw new System.IO.InvalidDataException("Column must lead through target");
                columnRoutes.Add(a[0],a);
                continue;
            }
            if(parts.Length==2 && parts[1]=="stalled"){
                recoveries.Add(a[0],a);
                continue;
            }
            if(parts.Length==2 && parts[1]=="reserve"){
                List<int[]> spare;
                if(!reserves.TryGetValue(a[0],out spare)){
                    spare=new List<int[]>();reserves.Add(a[0],spare);
                }
                spare.Add(a);
                continue;
            }
            if(parts.Length==2 && parts[1]=="below"){
                belowRoutes.Add(a[0],a);
                continue;
            }
            if(parts.Length>1){
                int[] cells=Array.ConvertAll(parts[1].Split('-'),int.Parse);
                bool first=parts.Length==3 && parts[2]=="first";
                bool retry=parts.Length==3 && parts[2]=="retry";
                bool fallback=parts.Length==3 && parts[2]=="fallback";
                bool open=parts.Length==3 && parts[2]=="open";
                if(open){
                    if(cells.Length!=1 || a[0]<15)throw new System.IO.InvalidDataException("Expected one gem below the top row");
                    uncoveredSingles.Add(a[0]);
                }
                if((parts.Length!=2 && !first && !retry && !open && !fallback) || cells.Length>5 || Array.IndexOf(cells,a[0])<0)
                    throw new System.IO.InvalidDataException("Invalid route cells "+line);
                for(int j=0;j<cells.Length;j++)
                    if(cells[j]<0 || cells[j]>=150 || (j>0 && cells[j]<=cells[j-1]))
                        throw new System.IO.InvalidDataException("Expected sorted unique cells");
                string key=string.Join("-",cells);
                if(fallback){
                    List<int[]> candidates;
                    if(!fallbackRoutes.TryGetValue(key,out candidates)){
                        candidates=new List<int[]>();fallbackRoutes.Add(key,candidates);
                    }
                    candidates.Add(a);
                }else (retry?retryClusters:first?priorityClusters:clusterRoutes).Add(key,a);
                continue;
            }
            List<int[]> options;
            if(!finishRoutes.TryGetValue(a[0],out options)){
                options=new List<int[]>();finishRoutes.Add(a[0],options);
            }
            if(options.Count>=2)throw new System.IO.InvalidDataException("Only two attempts per gem");
            options.Add(a);
        }
    }
    public static bool FinishCluster;
    public static int[] RouteRows;
    static readonly Dictionary<string,string[]> book=new Dictionary<string,string[]>();
    static readonly HashSet<string> directBoards=new HashSet<string>();
    bool routeBoard,boardStraight;
    static bool HasRoutes {get{return finishRoutes.Count>0 || clusterRoutes.Count>0 || priorityClusters.Count>0 || retryClusters.Count>0 || fallbackRoutes.Count>0;}}
    public static void LoadBook(string path){
        book.Clear();directBoards.Clear();
        foreach(string row in System.IO.File.ReadLines(path)){
            var parts=row.Split('|');
            if(parts.Length!=3 || !System.Text.RegularExpressions.Regex.IsMatch(parts[1],@"^[a-zA-Z0-9_-]+\.route$") ||
               (parts[2]!="0" && parts[2]!="1"))throw new System.IO.InvalidDataException("Invalid route book entry");
            var counts=Array.ConvertAll(parts[0].Split(','),int.Parse);
            if(counts.Length!=10 || Array.Exists(counts,c=>c<0 || c>15))throw new System.IO.InvalidDataException("Invalid profile");
            string key=string.Join(",",counts);
            var lines=System.IO.File.ReadAllLines(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path),parts[1]));
            ParseRoutes(lines);
            if(!HasRoutes)throw new System.IO.InvalidDataException("No usable routes");
            book.Add(key,lines);
            if(parts[2]=="1")directBoards.Add(key);
        }
        if(book.Count==0)throw new System.IO.InvalidDataException("Empty route book");
        ParseRoutes(new string[0]);
    }
    bool MatchRouteBoard(){
        if(RouteRows==null && book.Count==0)return true;
        var counts=new int[10];
        for(int row=0;row<10;row++){
            int count=0;
            for(int col=0;col<15;col++)if(gems[row*15+col])count++;
            counts[row]=count;
        }
        if(book.Count>0){
            string key=string.Join(",",counts);
            string[] lines;
            bool found=book.TryGetValue(key,out lines);
            ParseRoutes(found?lines:new string[0]);
            boardStraight=directBoards.Contains(key);
            ResetApproaches();
            return found;
        }
        for(int p=0;p+10<=RouteRows.Length;p+=10){
            bool match=true;
            for(int row=0;row<10;row++)if(counts[row]!=RouteRows[p+row]){match=false;break;}
            if(match)return true;
        }
        return false;
    }
    static int FinishLimit {get{return FinishCluster?5:FinishFew?2:1;}}
    readonly int[] routeAttempts=new int[150];
    readonly bool[] singleUsed=new bool[150];
    string lastSet,previousSpawnSet;
    const int FirstFallback=4;
    sealed class EndgameHistory {
        string previous;
        public int Count { get; private set; }
        public void Observe(string cells){
            Count=cells==null?0:cells==previous?Count+1:1;
            previous=cells;
        }
    }
    readonly EndgameHistory fallbackHistory=new EndgameHistory();
    readonly Dictionary<string,int> fallbackIndex=new Dictionary<string,int>();
    int unchanged;
    readonly HashSet<string> recovered=new HashSet<string>();
    string VisibleTargets(){
        var cells=new List<int>();
        for(int i=0;i<150;i++)if(gems[i])cells.Add(i);
        return string.Join("-",cells);
    }
    void ResetApproaches(){
        fallbackHistory.Observe(null);fallbackIndex.Clear();
        previousSingle=-1;previousSpawnSet=null;lastSet=null;unchanged=0;recovered.Clear();
        Array.Clear(routeAttempts,0,routeAttempts.Length);
        Array.Clear(singleUsed,0,singleUsed.Length);
    }
    public static bool AvoidRepeat;
    public static bool LastGemFirst;
    public static bool RetryProgress,RetryColumn;
    // Include earlier approaches to surviving targets. The final three
    // starts determine when to activate a fallback.
    public static int[] PriorAttempts;
    void ResumeStall(int[] targets){
        if(targets.Length<FirstFallback-1 || remaining<1 || remaining>5)
            throw new System.IO.InvalidDataException("Expected a fourth start");
        string cells=VisibleTargets();
        for(int i=0;i<targets.Length;i++){
            int target=targets[i];
            if(i>=targets.Length-(FirstFallback-1))fallbackHistory.Observe(cells);
            if(target==-1)continue;
            if(target<0 || target>=150 || !gems[target])throw new System.IO.InvalidDataException("Stale route target");
            routeAttempts[target]++;
            if(i>=targets.Length-(FirstFallback-1) && remaining==1 && clusterRoutes.ContainsKey(cells))singleUsed[target]=true;
        }
        previousSpawnSet=lastSet=cells;unchanged=FirstFallback-2;
        if(remaining==1)previousSingle=Array.IndexOf(gems,true);
    }
    int previousSingle=-1;
    int routeGems;
    void ArmFinish(int now){
        routeStarted=-1000;
        if(remaining>FinishLimit)ResetApproaches();
        if(remaining<1 || remaining>FinishLimit || Math.Abs(x-160)>8 || Math.Abs(y-187)>8)return;
        // Give normal play three lives. A failed alternative is spent for
        // this exact set on this board, including if the set later returns.
        if(fallbackRoutes.Count>0){
            string set=VisibleTargets();
            fallbackHistory.Observe(set);

            List<int[]> candidates;
            if(fallbackHistory.Count>=FirstFallback && fallbackRoutes.TryGetValue(set,out candidates)){
                int i;
                fallbackIndex.TryGetValue(set,out i);
                if(i<candidates.Count){
                    int goalCell=candidates[i][0];
                    if(uncoveredSingles.Contains(goalCell) && (bags[goalCell-15] || FallCost(goalCell)>0))return;
                    fallbackIndex[set]=i+1;
                    StartApproach(now,candidates[i]);
                    return;
                }
            }
        }
        if(remaining==1 && uncoveredSingles.Count>0){
            int last=Array.IndexOf(gems,true);
            if(uncoveredSingles.Contains(last) && (bags[last-15] || FallCost(last)>0))return;
        }
        int[] preferred;
        if(retryClusters.Count>0){
            string set=VisibleTargets();
            bool repeated=set==previousSpawnSet;
            previousSpawnSet=set;
            if(repeated && retryClusters.TryGetValue(set,out preferred) && routeAttempts[preferred[0]]==0){
                StartApproach(now,preferred);
                return;
            }
        }
        if(priorityClusters.Count>0 && priorityClusters.TryGetValue(VisibleTargets(),out preferred) &&
           routeAttempts[preferred[0]]==0){
            StartApproach(now,preferred);
            return;
        }
        bool stalled=false;
        int single=RetryColumn && remaining==1?Array.IndexOf(gems,true):-1;
        bool repeatSingle=single>=0 && single==previousSingle;
        previousSingle=single;
        if(recoveries.Count!=0){
            string current=VisibleTargets();
            unchanged=current==lastSet?unchanged+1:0;
            lastSet=current;
            stalled=unchanged>=2 && !recovered.Contains(current);
        }
        int target=-1;
        for(int i=0;i<150;i++){
            if(!gems[i] || !finishRoutes.ContainsKey(i))continue;
            // A route keyed to a single remaining gem may be tried once even
            // if earlier approaches targeted a group on the same board.
            if(remaining==1 && ((!singleUsed[i] && clusterRoutes.ContainsKey(i.ToString())) ||
               (reserves.ContainsKey(i) && routeAttempts[i]<2+reserves[i].Count))){target=i;break;}
            if(stalled && routeAttempts[i]>=2 && recoveries.ContainsKey(i)){target=i;break;}
            if(routeAttempts[i]>=2 && !(RetryProgress && FinishTarget==i && remaining<routeGems))continue;
            // Prefer a route leading through more than one gem in a column.
            if(target<0 || (i<135 && gems[i+15]))target=i;
        }
        int[] route;
        if(target<0){
            // Exact-only plans must never become defaults for a different ending.
            if(!clusterRoutes.TryGetValue(VisibleTargets(),out route)){
                // One alternate approach only after the same lone gem survived a life.
                if(!repeatSingle || single%15<8 || single/15>6 || finishRoutes.ContainsKey(single))return;
                route=new int[]{single,single%15,8,183};
            }
            target=route[0];
            if(routeAttempts[target]!=0)return;
        }else{
            var choices=finishRoutes[target];
            route=choices[Math.Min(routeAttempts[target],choices.Count-1)];
        }
        int[] recovery;
        if(stalled && routeAttempts[target]>=2 && recoveries.TryGetValue(target,out recovery)){
            recovered.Add(lastSet);
            route=recovery;
        }
        List<int[]> reserve;
        int extraAttempt=routeAttempts[target]-2;
        if(remaining==1 && extraAttempt>=0 && reserves.TryGetValue(target,out reserve) && extraAttempt<reserve.Count){
            singleUsed[target]=true;
            route=reserve[extraAttempt];
        }
        int[] column;
        if(routeAttempts[target]==0 && columnRoutes.TryGetValue(target,out column)){
            bool extra=false,clear=true;
            for(int p=target+15;p<=column[2]*15+column[1];p+=15){
                if(bags[p] || FallCost(p)>0){clear=false;break;}
                if(gems[p])extra=true;
            }
            if(extra && clear)route=column;
        }
        int[] below;
        if(routeAttempts[target]==0 && gems[target+15] && belowRoutes.TryGetValue(target,out below))route=below;
        if(clusterRoutes.Count>0 && (routeAttempts[target]==0 || (remaining==1 && !singleUsed[target]))){
            int[] matched;
            if(clusterRoutes.TryGetValue(VisibleTargets(),out matched) && matched[0]==target){
                route=matched;
                if(remaining==1)singleUsed[target]=true;
            }
        }
        // A later bend cannot rescue a collision before the first crossing.
        if(AvoidRepeat && routeAttempts[target]>0 && FinishTarget==target && leg<2 &&
           remaining==routeGems && sweep==(route.Length>=5)){
            routeAttempts[target]=2;
            return;
        }
        StartApproach(now,route);
    }
    void StartApproach(int now,int[] route){
        int target=route[0];
        routeGems=remaining;
        routeAttempts[target]++;
        sweep=route.Length>=5;
        routeLead=route.Length>=6?route[5]:9;
        rowLead=route.Length>=7?route[6]:8;
        bendLead=route.Length==8?route[7]:8;
        FinishTarget=target;routeColumn=route[1];exitY=25+18*route[2];openingShot=route[3];
        leg=0;routeStarted=now;
    }
    public static bool DipFinish,LeadSweep,LeadColumn,BridgeColumn;
    bool sweep;
    int routeColumn,routeLead=9,rowLead=8,bendLead=8;
    int leg,exitY,openingShot,routeStarted;
    // Follow two vertical segments connected by a short lateral crossing.
    // Send the turn just before the crossing to compensate for input latency.
    int FinishRoute(bool ready,out bool fire){
        fire=false;
        int tx=20+20*(FinishTarget%15),ty=25+18*(FinishTarget/15);
        int lane=20+routeColumn*20;
        if(leg==0 && (sweep || x>=291))leg=1;
        if(leg==1 && y<=exitY+bendLead)leg=2;
        bool east=sweep && lane>=160;
        int lead=(sweep?LeadSweep:LeadColumn)?14:routeLead;
        if(leg==2 && (east?x>=lane-lead:x<=lane+lead))leg=3;
        if(leg==3 && y<=ty+rowLead)leg=4;
        if(DipFinish && sweep && FinishTarget==28 && leg==4 && gems[41] && !bags[26] &&
           x>=225 && x<=237 && Math.Abs(y-43)<=4 && FallCost(41)==0)leg=6;
        if(leg==6 && y>=51)leg=7;
        if(leg==7 && x>=268)leg=8;
        int d=leg==0?0:leg==2?(east?0:2):leg==4?(x<tx?0:2):leg==6?3:leg==7?0:1;
        if(leg==4 && Math.Abs(x-tx)<8)d=1;
        if(ready && (d==1 || (sweep && d==(east?0:2))) && moving==d && heading==d && y<=openingShot && CanShoot())fire=true;
        if(Intercept && !CrossFire && ready && !fire && leg==3 && heading==1 && moving==1 && y<=openingShot && CrossingAbove()){
            fire=true;reason="route_intercept";
        }else reason="route_"+leg;
        return d;
    }
    public static bool PairFinish;
    bool TurnToNeighbor(int now){
        if(!PairFinish || FinishTarget!=28 || leg<3 || now-routeStarted>=270 || blocked>=4 ||
           !gems[27] || bags[12] || FallCost(27)>0 || x<265 || x>285 || y<40 || y>55)return false;
        foreach(int e in enemies)
            if(e%320<=x && e%320>=242 && Math.Abs(e/320-43)<=13)return false;
        return true;
    }
    int followUntil,followDir;
    public static bool EarlyCorner,AimLast,FallingPath,SafeDescent,Guard,EarlyTurns,ShaftOnly,GroupEscape;
    readonly int[] fallingUntil=new int[150];
    int pathTime;
    public static int[] ExitWeights;
    int[] ExitInput(int here,int d){
        int n=Next(here,d);
        if(n<15 || bags[n] || bags[n-15] || Danger(n)>24 || FallCost(n)>0)return null;
        int far=Next(n,d);
        int[] f=ActionInput(here,d);
        return new[]{f[1],f[12],f[13],far>=15 && bags[far-15]?1:0,f[4],f[8]};
    }
    public static int[] ExitSample(string image,int px,int py,int motion,int direction){
        var bot=ObserveImage(image);bot.moving=motion;
        if(bot.x!=px || bot.y!=py)throw new System.IO.InvalidDataException("Mismatched position "+image);
        return bot.ExitInput(Col(px)+15*Row(py),direction);
    }
    public static bool DodgeDrop,OpenExit;
    int overhead=-1,overheadAt,dodgeUntil,dodgeDir,dodgeX;
    public static bool ShaftExit,TestShaft,FollowShaft;
    int sideCell=-1,sideUntilTick;
    int ContinueDescent(int now){
        if(!FollowShaft || sideCell<0 || now>=sideUntilTick)return -1;
        int target=sideCell+15;
        if(target>=150 || !gems[target] || bags[target] || bags[sideCell] ||
           bags[sideCell-15] || FallCost(target)>0 || Crowd(target,2)>0 || Danger(target)>12){
            sideCell=-1;return -1;
        }
        int offset=Math.Abs(x-(20+20*(sideCell%15)));
        if(offset>11 || Math.Abs(x-dodgeX)<9)return -1;
        dodgeUntil=0;
        return target;
    }
    int DescentExit(int here,int now){
        if(now<dodgeUntil && Math.Abs(x-dodgeX)<19)return dodgeDir;
        dodgeUntil=0;
        int turn=DescentSide(here,now);
        if(turn>=0){
            sideCell=Next(here,turn);sideUntilTick=now+45;
            dodgeDir=turn;dodgeX=20+20*(here%15);dodgeUntil=now+27;
            overhead=-1;
        }
        return turn;
    }
    int DescentSide(int here,int now){
        if(moving!=3 || overhead<0 || now-overheadAt>24 || here!=overhead+30 ||
           Math.Abs(x-20-20*(here%15))>6 || Crowd(here,2)>0)return -1;
        for(int d=0;d<=2;d+=2){
            int side=Next(here,d);
            if(side<15 || !gems[side] || bags[side] || bags[side-15] ||
               FallCost(side)>0 || Danger(side)>12)continue;

            return d;
        }
        return -1;
    }
    int Dodge(int here,int now){
        if(now<dodgeUntil && Math.Abs(x-dodgeX)<17)return dodgeDir;
        dodgeUntil=0;
        if(overhead<0 || now-overheadAt>48 || here%15!=overhead%15 || here<=overhead ||
           here>overhead+60 || Math.Abs(x-20-20*(overhead%15))>9)return -1;
        if(bags[overhead] && !(OpenExit && here==overhead+15 && (moving==3 || heading==3)))return -1;
        for(int p=overhead+15;p<here;p+=15)if(!tunnel[p] && !gold[p] && !bags[p])return -1;
        overhead=-1;
        int best=int.MinValue;
        for(int d=0;d<=2;d+=2){
            int n=Next(here,d);
            if(n<0 || bags[n] || bags[n-15] || Danger(n)>24 || FallCost(n)>0)continue;
            int value=(gems[n]?20:0)+(tunnel[n]?(OpenExit?85:15):0)+(moving==d?30:0)-Danger(n)*3;
            if(ExitWeights!=null){
                int[] input=ExitInput(here,d);
                if(input==null)continue;
                value=0;
                for(int k=0;k<input.Length;k++)value+=ExitWeights[k]*input[k];
            }
            if(value>best){best=value;dodgeDir=d;}
        }
        if(best==int.MinValue)return -1;
        dodgeX=20+20*(here%15);dodgeUntil=now+21;
        return dodgeDir;
    }
    void NoteBag(int cell,int now){
        pathTime=now;
        if(cell<15 || !bags[cell-15] || Math.Abs(x-20-20*(cell%15))>8 ||
           !BagStripe((25+18*(cell/15-1))*320+20+20*(cell%15)))return;
        overhead=cell-15;overheadAt=now;
        // A bag can disappear from its original grid square while still
        // falling. Avoid routing straight back across the shaft.
        for(int i=cell;i<150 && i<=cell+45;i+=15){
            if(i!=cell && !tunnel[i])break;
            fallingUntil[i]=now+48;
        }
    }
    int FallCost(int cell){return FallingPath && fallingUntil[cell]>pathTime?350:0;}
    public static bool SideGem;
    bool SideApproach(int id){
        if(!SideGem || remaining>2 || id<15 || !gems[id] || !bags[id-15] ||
           id%15==0 || id%15==14 || FallCost(id)>0)return false;
        for(int p=id-1;p<=id+1;p+=2)
            if(!tunnel[p] || bags[p] || bags[p-15] || FallCost(p)>0 || Danger(p)>16)return false;
        return true;
    }
    public static bool ChainGems;
    int ChainTurn(int here){
        if(moving<0 || !gems[goal] || Crowd(here,3)>0 || FallCost(goal)>0 ||
           bags[goal] || (goal>=15 && bags[goal-15]))return -1;
        int a=20+20*(goal%15)-x,b=25+18*(goal/15)-y;
        int ahead=a*dx[moving]+b*dy[moving];
        if(ahead<7 || ahead>15 || Math.Abs(a*dy[moving]-b*dx[moving])>3)return -1;
        int straight=Next(goal,moving);
        if(straight>=0 && gems[straight])return -1;
        int choice=-1;
        for(int d=(moving+1)%2;d<4;d+=2){
            int n=Next(goal,d);
            if(n<0 || !gems[n] || bags[n] || (n>=15 && bags[n-15]) ||
               FallCost(n)>0 || Danger(n)>15 || Crowd(n,2)>0)continue;
            if(choice>=0)return -1;
            choice=d;
        }
        return choice;
    }
    int EnterGem(int here){
        if(moving<0 || !gems[goal] || Crowd(here,2)>0)return -1;
        int a=20+20*(goal%15)-x,b=25+18*(goal/15)-y;
        int ahead=a*dx[moving]+b*dy[moving];
        int cross=Math.Abs(a*dy[moving]-b*dx[moving]);
        // Hold the turn before the next junction, not after passing it.
        if(ahead<1 || ahead>14 || cross<12 || cross>25)return -1;
        int dir=moving%2==0?(b>0?3:1):(a>0?0:2);
        if(dir==1 && SideApproach(goal))return -1;
        int turn=Next(goal,(dir+2)%4);
        if(turn<0 || FallCost(turn)>0 || FallCost(goal)>0 || bags[turn] || (turn>=15 && bags[turn-15]) || Danger(turn)>15)return -1;
        return dir;
    }
    public static bool Intercept,CrossFire,CrossCases;
    bool CrossingShot(int here,int dir){
        if(dir<0 || dir>3 || moving!=dir || heading!=dir || CanShoot())return false;
        for(int i=0;i<enemies.Count && i<velocityX.Count && i<velocityY.Count;i++){
            int a=enemies[i]%320-x,b=enemies[i]/320-y;
            int side=a*dy[dir]-b*dx[dir],ahead=a*dx[dir]+b*dy[dir];
            int speed=velocityX[i]*dy[dir]-velocityY[i]*dx[dir];
            if(ahead<12 || ahead>36 || Math.Abs(side)>19 || side*speed>=0 ||
               Math.Abs(speed)<4 || Math.Abs(side+speed)>7)continue;
            int projected=Col(x+ahead*dx[dir])+15*Row(y+ahead*dy[dir]);
            if(!bags[projected] && tunnel[projected] && ClearShot(here,projected))return true;
        }
        return false;
    }
    bool CrossingAbove(){
        for(int i=0;i<enemies.Count && i<velocityX.Count;i++){
            int side=enemies[i]%320-x,ahead=y-enemies[i]/320;
            int vx=velocityX[i];
            if(ahead<9 || ahead>46 || Math.Abs(side)>19 || side*vx>=0 || Math.Abs(vx)<4)continue;
            if(Math.Abs(side+vx)<=8)return true;
        }
        return false;
    }
    public static bool BridgeTurn;
    int horizontalStep;
    bool TurnDuringGap(int now){
        if((sweep?!BridgeTurn:!BridgeColumn) || leg!=2 || reason!="route_2" || now-seenAt!=3 ||
           now-routeStarted>=270 || heading!=moving || (heading!=0 && heading!=2) ||
           Math.Abs(seenY-exitY)>4 || horizontalStep*dx[heading]<4 || Math.Abs(horizontalStep)>8)return false;
        int distance=(20+routeColumn*20-seenX)*dx[heading];
        // At full speed successive three-tick observations often alternate
        // four and eight pixels. Only bridge one missing observation.
        int predicted=12-Math.Abs(horizontalStep);
        int cell=Row(exitY)*15+routeColumn;
        int lead=!sweep && LeadColumn?14:9;
        return distance>lead && distance-predicted<=lead && !bags[cell] && !bags[cell-15] && FallCost(cell)==0;
    }
    int seenX,seenY,seenAt,moving=-1,escapeDir=-1,escapeCol,escapeUntil;
    // Estimate enemy motion over two observations. Reject ambiguous matches
    // when several sprites cross or split, and never link across respawns.
    readonly List<int>[] tracks={new List<int>(),new List<int>(),new List<int>()};
    readonly int[] stamps={-100,-100,-100};
    readonly List<int> velocityX=new List<int>(),velocityY=new List<int>();
    public static bool Forecast;
    void TrackEnemies(int now){
        int slot=now/3%3,prior=(slot+1)%3;
        if(now==0 || now-seenAt>9 || now<=seenAt)
            for(int i=0;i<3;i++)stamps[i]=-100;
        velocityX.Clear();velocityY.Clear();
        foreach(int e in enemies){
            int a=0,b=0,hits=0;
            if(stamps[prior]==now-6){
                foreach(int old in tracks[prior]){
                    int u=e%320-old%320,v=e/320-old/320;
                    if(Math.Abs(u)+Math.Abs(v)>14)continue;
                    hits++;a=u;b=v;
                }
            }
            if(hits==1){
                foreach(int other in enemies){
                    if(e==other)continue;
                    if(Math.Abs(e%320-a-other%320)+Math.Abs(e/320-b-other/320)<=14)hits++;
                }
            }
            velocityX.Add(hits==1?a:0);velocityY.Add(hits==1?b:0);
        }
        stamps[slot]=now;tracks[slot].Clear();tracks[slot].AddRange(enemies);
    }
    public static bool TurnDelay,JunctionRisk,TestJunction;
    public static bool ClearanceRisk,TestClearance;
    int TurnCell(int here,int d,bool project=false){
        if((!JunctionRisk && !project) || moving<0)return here;
        int distance=TurnDistance(d);
        if(distance==0)return here;
        return Col(x+dx[moving]*distance)+Row(y+dy[moving]*distance)*15;
    }
    int TurnDistance(int d){
        if(moving<0 || (moving+d)%2==0)return 0;
        int gap=moving%2==0?(400-dx[moving]*x)%20:(360-dy[moving]*(y-25))%18;
        return gap<=3 || gap>=16?0:gap;
    }
    int GapAt(int px,int py,int step){
        int gap=80;
        for(int i=0;i<enemies.Count;i++){
            int e=enemies[i];
            int ex=Math.Min(300,Math.Max(20,e%320+Math.Min(step,3)*velocityX[i]));
            int ey=Math.Min(187,Math.Max(25,e/320+Math.Min(step,3)*velocityY[i]));
            int ax=Math.Abs(ex-px),ay=Math.Abs(ey-py);
            gap=Math.Min(gap,Math.Max(ax,ay)+Math.Min(ax,ay)/2);
        }
        return gap;
    }
    bool Passable(int cell){
        return cell>=0 && !bags[cell] && (cell<15 || !bags[cell-15]) && FallCost(cell)==0;
    }
    int EscapeScore(int d,out int options){
        options=0;
        int px=x,py=y,lag=TurnDistance(d);
        if(lag>0){px+=dx[moving]*lag;py+=dy[moving]*lag;}
        int here=Col(px)+15*Row(py),n=Next(here,d);
        if(!Passable(n))return -1;
        int speed=tunnel[n]?10:8,low=80;
        for(int t=1;t<=3;t++){
            int advance=Math.Max(0,t*speed-lag);
            int wait=Math.Max(0,lag-t*speed);
            int sx=px+advance*dx[d],sy=py+advance*dy[d];
            if(wait>0){sx-=wait*dx[moving];sy-=wait*dy[moving];}
            low=Math.Min(low,GapAt(Math.Max(20,Math.Min(300,sx)),Math.Max(25,Math.Min(187,sy)),t));
        }
        int future=0;
        for(int k=0;k<4;k++){
            if(k==(d+2)%4)continue;
            int dest=Next(n,k);
            if(!Passable(dest))continue;
            int gap=GapAt(20+20*(dest%15),25+18*(dest/15),4);
            if(gap>=20)options++;
            future=Math.Max(future,Math.Min(40,gap));
        }
        return Math.Min(45,low)+future/4+options*3;
    }
    public static bool EscapeLookahead,TestEscape;
    public static bool TestTurnShot,WaitForTurn;
    int Clearance(int d,bool forecast,bool project=false){
        int here=TurnCell(Col(x)+Row(y)*15,d,project),n=Next(here,d);
        if(n<0 || bags[n] || (n>=15 && bags[n-15]) || FallCost(n)>0)return -1;
        int closest=120,lag=(TurnDelay || JunctionRisk || project)?TurnDistance(d):0;
        for(int i=0;i<enemies.Count;i++){
            int e=enemies[i],vx=forecast?velocityX[i]:0,vy=forecast?velocityY[i]:0;
            for(int step=1;step<=3;step++){
                int advance=step*(tunnel[n]?10:8);
                int ex=Math.Min(300,Math.Max(20,e%320+step*vx));
                int ey=Math.Min(187,Math.Max(25,e/320+step*vy));
                int drift=Math.Min(lag,advance);
                if(drift>0){ex-=dx[moving]*drift;ey-=dy[moving]*drift;advance-=drift;}
                closest=Math.Min(closest,Math.Abs(ex-x-dx[d]*advance)+Math.Abs(ey-y-dy[d]*advance));
            }
        }
        return closest;
    }
    void Track(int now){
        if(Forecast || Intercept || CrossCases)TrackEnemies(now);
        horizontalStep=now-seenAt==3 && Math.Abs(y-seenY)<=2?x-seenX:0;
        if(now==0 || now-seenAt>9)moving=-1;
        else{
            int a=x-seenX,b=y-seenY;
            if(Math.Abs(a)>Math.Abs(b) && Math.Abs(a)>=3)moving=a>0?0:2;
            if(Math.Abs(b)>Math.Abs(a) && Math.Abs(b)>=3)moving=b>0?3:1;
        }
        seenAt=now;seenX=x;seenY=y;
    }
    int Crowd(int cell,int radius){
        int count=0;
        foreach(int e in enemies)if(Dist(cell,EnemyCell(e))<=radius)count++;
        return count;
    }
    // A turn is only accepted at a grid crossing. Keep the sideways command
    // through the next crossing, even if the falling bag is now between cells.
    int CheckDescent(int here,int now,int direction){
        if(plan.aim!=Aim.Emerald)return direction;
        bool leaving=now<escapeUntil && escapeDir>=0 && Math.Abs(x-escapeCol)<17;
        if(!leaving && (direction!=3 || here<15 || !bags[here-15] ||
            !BagStripe((25+18*(here/15-1))*320+20+20*(here%15))))return direction;
        int side=LeaveShaft(here,now);
        if(side<0)return direction;
        reason="no_descent";
        return side;
    }
    int LeaveShaft(int here,int now){
        if(now<escapeUntil && escapeDir>=0 && Math.Abs(x-escapeCol)<17)return escapeDir;
        escapeDir=-1;
        if(here<15 || !bags[here-15] || Math.Abs(x-20-20*(here%15))>8)return -1;
        int best=int.MinValue;
        for(int d=0;d<=2;d+=2){
            int n=Next(here,d);
            if(n<0 || bags[n])continue;
            int s=(moving==d?60:0)+(heading==d?30:0)+(tunnel[n]?10:0)
                -(bags[n-15]?55:0)-Danger(n)*3+(gems[n]?15:0);
            if(s>best){best=s;escapeDir=d;}
        }
        escapeUntil=now+21;escapeCol=20+20*(here%15);return escapeDir;
    }
    int[] ActionInput(int cell,int d){
        int cellNext=Next(cell,d),ahead=0,left=0,right=0,behind=0,min=120;
        foreach(int e in enemies){
            int a=e%320-x,b=e/320-y,u=a*dx[d]+b*dy[d],v=-a*dy[d]+b*dx[d];
            int dist=Math.Abs(a)+Math.Abs(b);
            min=Math.Min(min,dist);
            int level=Math.Max(0,100-dist);
            if(Math.Abs(v)<=Math.Abs(u)){
                if(u>0)ahead=Math.Max(ahead,level);else behind=Math.Max(behind,level);
            }else if(v>0)right=Math.Max(right,level);else left=Math.Max(left,level);
        }
        bool legal=cellNext>=0;
        return new[]{legal?1:0,d==moving?1:0,(d+2)%4==moving?1:0,
            moving>=0 && d%2!=moving%2?1:0,ahead,left,right,behind,legal?Danger(cellNext):0,
            Crowd(cell,4),cell>=15 && bags[cell-15]?1:0,legal && bags[cellNext]?1:0,
            legal && gems[cellNext]?1:0,legal && tunnel[cellNext]?1:0,min,
            legal && goal>=0?Dist(cell,goal)-Dist(cellNext,goal):0};
    }
    public static Func<int[],double> RiskEstimate;
    public static double RiskThreshold=.18;
    public static bool HoldAdvice,MotionRisk,CrowdRisk;
    int[] RiskInput(int here,int d){
        int[] f=ActionInput(TurnCell(here,d),d);
        if(MotionRisk){
            Array.Resize(ref f,18);
            f[16]=Clearance(d,false);f[17]=Clearance(d,true);
        }
        return f;
    }
    int adviceUntil,adviceDir=-1,adviceX,adviceY;
    public static bool BreakCycle,TestCycle;
    readonly Queue<int> openings=new Queue<int>();
    string openingSet;
    int alternateUntil,alternateDir;
    int ChangeOpening(int now,bool spawn,int here,int direction,bool fire){
        if(spawn){
            alternateUntil=0;
            string set=remaining>0 && remaining<=5 && here==142 && plan.aim==Aim.Emerald?VisibleTargets():null;
            if(set==null || set!=openingSet)openings.Clear();
            openingSet=set;
            if(set==null)return direction;
            if(openings.Count==4){
                var a=openings.ToArray();
                if(a[0]==a[2] && a[1]==a[3] && a[0]!=a[1] && a[0]%4!=a[1]%4 &&
                   !reason.StartsWith("route_")){
                    for(int d=0;d<3;d++){
                        if(d==a[0]%4 || d==a[1]%4)continue;
                        alternateDir=d;alternateUntil=now+24;
                    }
                }
                openings.Dequeue();
            }
        }
        if(now<alternateUntil){
            int next=Next(here,alternateDir);
            if(fire || plan.aim!=Aim.Emerald || next<0 || blocked>=3 || bags[next] ||
               (next>=15 && bags[next-15]) || FallCost(next)>0 || Crowd(next,2)>0 || Danger(next)>12)
                alternateUntil=0;
            else{
                reason="cycle_exit";
                direction=alternateDir;
            }
        }
        if(spawn)openings.Enqueue(goal*4+direction);
        return direction;
    }
    public static bool BagVeto;
    bool AdviceAllowed(int here,int d){
        int next=Next(here,d);
        return next>=0 && (!BagVeto || (!bags[next] && (next<15 || !bags[next-15]) && FallCost(next)==0));
    }
    int SaferExit(int here,int direction){
        int gap=Clearance(direction,true,true);
        if(gap<0 || gap>18)return direction;
        int choice=direction,limit=34;
        for(int d=0;d<4;d++){
            if(d==direction || !AdviceAllowed(here,d))continue;
            int distance=Clearance(d,true,true);
            if(distance>limit){limit=distance;choice=d;}
        }
        return choice;
    }
    int Advise(int here,int now,int direction,bool fire){
        if(fire || plan.aim==Aim.Shoot || plan.aim==Aim.Mine || plan.aim==Aim.Trap ||
            reason=="early_turn" || reason=="chain_turn" || reason=="falling_bag"){adviceDir=-1;return direction;}
        if(now<adviceUntil){
            if(HoldAdvice && adviceDir>=0 && blocked<4 && AdviceAllowed(here,adviceDir) &&
                Math.Abs(x-adviceX)+Math.Abs(y-adviceY)<21){
                reason="risk_hold";return adviceDir;
            }
            adviceDir=-1;return direction;
        }
        if(CrowdRisk && (Crowd(here,4)<2 || Crowd(here,3)<1 || Crowd(here,1)>0))return direction;
        if(Crowd(here,4)==0 && !(here>=15 && bags[here-15]))return direction;
        double threshold=RiskEstimate(RiskInput(here,direction))+RiskThreshold;
        int best=direction;
        for(int d=0;d<4;d++){
            if(d==direction || !AdviceAllowed(here,d))continue;
            double value=RiskEstimate(RiskInput(here,d));
            if(value>threshold){threshold=value;best=d;}
        }
        bool ahead=false;
        if(EscapeLookahead && plan.aim==Aim.Escape){
            int exits;
            int baseScore=EscapeScore(direction,out exits),high=baseScore,choice=direction;
            for(int d=0;d<4;d++){
                if(d==direction || !AdviceAllowed(here,d))continue;
                int score=EscapeScore(d,out exits);
                if(score>high){high=score;choice=d;}
            }
            if(high-baseScore>=10){best=choice;ahead=true;}
        }
        bool clearance=false;
        if(ClearanceRisk && MotionRisk && best==direction && direction>=0){
            best=SaferExit(here,direction);
            clearance=best!=direction;
        }
        if(best!=direction){reason=clearance?"clearance":ahead?"escape_ahead":"risk";adviceUntil=now+(HoldAdvice?21:12);
            adviceDir=best;adviceX=x;adviceY=y;}
        return best;
    }
    int EnemyCell(int e){return Col(e%320)+Row(e/320)*15;}
    int Nearest(int here){
        int near=-1;
        foreach(int e in enemies){
            int id=EnemyCell(e);
            if(near<0 || Dist(here,id)<Dist(here,near))near=id;
        }
        return near;
    }
    public static bool BreakAway,CheckExits;
    int sideUntil,sideDirection,sideRetry;
    static int SideScore(int[] f){
        if(f[0]==0 || f[11]!=0 || f[8]>16)return int.MinValue;
        return f[13]*12+f[12]*14-f[8]*3-f[4];
    }
    public static int FirstSide(string image,int px,int py,int motion,string aim,int direction,bool fire){
        var b=ObserveImage(image);b.moving=motion;
        if(b.x!=px || b.y!=py)throw new System.IO.InvalidDataException("Mismatched position "+image);
        b.plan.aim=(Aim)Enum.Parse(typeof(Aim),aim);
        return b.TurnAway(Col(px)+15*Row(py),0,direction,fire);
    }
    int TurnAway(int here,int now,int direction,bool fire){
        if(fire || plan.aim==Aim.Shoot || plan.aim==Aim.Trap || plan.aim==Aim.Mine ||
           reason=="drop_dodge" || blocked>=3){sideUntil=0;return direction;}
        if(now>=sideUntil){
            if(now<sideRetry || moving!=direction || Crowd(here,4)<2 || Crowd(here,3)<1 || Crowd(here,1)>0)return direction;
            int best=int.MinValue;
            int legalSides=0;
            for(int d=(direction+1)%2;d<4;d+=2){
                int n=Next(here,d);
                if(n<0 || (n>=15 && bags[n-15]) || FallCost(n)>0)continue;
                int score=SideScore(ActionInput(here,d));
                if(score!=int.MinValue)legalSides++;
                if(score>best){best=score;sideDirection=d;}
            }
            if(best==int.MinValue)return direction;
            if(CheckExits && legalSides==1 && ActionInput(here,direction)[14]<48)return direction;
            sideUntil=now+21;sideRetry=now+90;
        }
        int next=Next(here,sideDirection);
        if(next<0 || bags[next] || (next>=15 && bags[next-15]) || Danger(next)>20 || FallCost(next)>0){
            sideUntil=0;return direction;
        }
        Select(Aim.Escape,next,now,"break_away",9);goal=next;
        return sideDirection;
    }
    public static bool KeepLead;
    bool KeepDistance(int here,int enemy){
        if(!KeepLead || moving<0 || blocked>=3 || Crowd(here,4)<2 ||
           GoalDirection(here,enemy)!=(moving+2)%4)return false;
        int n=Next(here,moving);
        if(n<0 || bags[n] || (n>=15 && bags[n-15]) || FallCost(n)>0 || Danger(n)>12)return false;
        if(!tunnel[n] && !gems[n])return false;
        int far=Next(n,moving);
        if(far<0 || bags[far] || (far>=15 && bags[far-15]) || FallCost(far)>0 || Danger(far)>12)return false;
        return true;
    }
    public static bool CrossSafe;
    bool ContinueAcross(int here,int enemy){
        if(!CrossSafe || moving<0 || Dist(here,enemy)>2 || blocked>=3)return false;
        int dir=GoalDirection(here,enemy);
        if(moving%2==dir%2)return false;
        int exit=Next(here,moving);
        if(exit<0 || !tunnel[exit] || bags[exit] || (exit>=15 && bags[exit-15]) ||
           FallCost(exit)>0 || Danger(exit)>12)return false;
        return Danger(exit)<Danger(here);
    }
    static int GoalDirection(int here,int target){
        return target/15==here/15?(target>here?0:2):(target>here?3:1);
    }
    bool ClearShot(int here,int enemy){
        if(enemy<0 || here==enemy || (here%15!=enemy%15 && here/15!=enemy/15))return false;
        int offset=here/15==enemy/15?Math.Sign(enemy-here):15*Math.Sign(enemy-here);
        for(int p=here+offset;p!=enemy;p+=offset)if(!tunnel[p] || bags[p])return false;
        return true;
    }
    void Select(Aim aim,int id,int now,string why,int timeout){
        plan=new Plan{aim=aim,target=id,started=now,until=now+timeout,
            phase=aim==Aim.Shoot?Phase.Align:Phase.Travel};
        reason=why;
    }
    int SafeCell(int here){
        int best=-1,score=int.MinValue;
        for(int i=0;i<150;i++){
            int d=Dist(here,i);
            if(d==0 || d>3 || bags[i] || (i>=15 && bags[i-15]))continue;
            int near=Nearest(i);
            int s=(near<0?0:Dist(i,near)*40)-FallCost(i)-Danger(i)*5-d*8+(gems[i]?12:0);
            if(s>score){best=i;score=s;}
        }
        return best<0?here:best;
    }
    bool TurnBetweenBags(){
        if(plan.aim!=Aim.Mine || plan.phase!=Phase.Clear || plan.exit<15 || bags[plan.exit-15])return false;
        int dir=plan.exit>plan.via?0:2,after=Next(plan.exit,dir);
        int distance=(20+20*(plan.exit%15)-x)*dx[dir];
        return after>=15 && bags[after-15] && moving==dir && heading==dir &&
               Math.Abs(y-25-18*(plan.exit/15))<=4 && distance>=6 && distance<=14;
    }
    public static bool TwinGuard,TestTwin,SafeMine,TestMine;
    bool DropPlan(int here,int now,bool trap){
        // A side approach, an intact supporting tile, a shaft below, and a free exit are required.
        for(int bag=0;bag<120;bag++){
            if(!bags[bag] || (bag==ignoreBag && now<retryAfter))continue;
            int via=bag+15;
            if(tunnel[via] || !tunnel[via+15] || here/15!=via/15 || Dist(here,via)!=1)continue;
            int exit=Next(via,here<via?0:2);
            if(exit<0 || bags[exit] || Danger(exit)>16 || bags[exit-15])continue;
            if(SafeMine && !trap){
                // Finish the previous turn before committing to a horizontal crossing.
                int dir=here<via?0:2;
                int behind=Next(here,dir==0?2:0);
                if(!tunnel[exit] || FallCost(exit)>0 || bags[here-15] ||
                   Math.Abs(y-(25+18*(via/15)))>4 ||
                   (behind>=15 && bags[behind-15] && (x-(20+20*(here%15)))*dx[dir]<0))continue;
            }
            if(TwinGuard && !trap){
                // Input lag can carry us across the intended waiting cell.
                int beyond=Next(exit,exit>via?0:2);
                if(beyond>=15 && bags[beyond-15])continue;
            }
            if(OpenExit && (!tunnel[exit] || FallCost(exit)>0))continue;
            bool victim=false;
            for(int c=via+15;c<150 && tunnel[c];c+=15)
                foreach(int e in enemies)if(EnemyCell(e)==c)victim=true;
            if(victim!=trap)continue;
            Select(trap?Aim.Trap:Aim.Mine,bag,now,trap?"enemy_below":"open_shaft",150);
            plan.via=via;plan.exit=exit;plan.phase=Phase.Undercut;
            ignoreBag=bag;retryAfter=now+240;return true;
        }
        return false;
    }
    int FindGold(int here,int radius){
        int result=-1;
        for(int i=0;i<150;i++)if(gold[i] && Dist(i,here)<=radius && Danger(i)<28 &&
            (result<0 || Dist(i,here)<Dist(result,here)))result=i;
        return result;
    }
    public static bool FinishStraight,SkipAimLast;
    int StraightTarget(int here,int limit=60){
        if(remaining!=1 || moving<0 || blocked>=3 || FallCost(here)>0)return -1;
        int g=Array.IndexOf(gems,true);
        if(g<0)return -1;
        int a=20+20*(g%15)-x,b=25+18*(g/15)-y;
        int along=a*dx[moving]+b*dy[moving];
        if(along<=0 || along>limit || Math.Abs(a*dy[moving]-b*dx[moving])>4)return -1;
        for(int p=here;p!=g;){
            p=Next(p,moving);
            if(p<0 || bags[p] || FallCost(p)>0 || (p!=g && p>=15 && bags[p-15]))return -1;
        }
        foreach(int e in enemies){
            int ex=e%320-x,ey=e/320-y;
            int forward=ex*dx[moving]+ey*dy[moving];
            if(forward>=-5 && forward<=along+13 && Math.Abs(ex*dy[moving]-ey*dx[moving])<17)return -1;
        }
        return g;
    }
    void Strategy(int here,int now,bool ready){
        reason="keep";
        int enemy=Nearest(here);
        int distance=enemy<0?100:Dist(here,enemy);
        if(DodgeDrop || ShaftExit){
            int down=ShaftExit?ContinueDescent(now):-1;
            if(down>=0){
                Select(Aim.Emerald,down,now,"side_descent",12);
                return;
            }
            int evade=ShaftExit?DescentExit(here,now):Dodge(here,now);
            if(evade>=0){
                Select(Aim.Escape,here-here%15+(dodgeX-20)/20+(evade==0?1:-1),now,"drop_dodge",21);
                return;
            }
        }
        if(Guard || ShaftOnly){
            int side=LeaveShaft(here,now);
            if(side>=0){
                Select(Aim.Escape,Next(here,side),now,"falling_bag",21);return;
            }
        }
        if(FinishStraight || boardStraight){
            int last=StraightTarget(here);
            if(last>=0){Select(Aim.Emerald,last,now,"finish_straight",3);return;}
        }
        if(Guard || GroupEscape){
            bool shot=ready && enemy>=0 && ClearShot(here,enemy) && moving==heading && CanShoot();
            if(distance<=3 && Crowd(here,4)>=2 && (Guard || !shot)){
                if(plan.aim!=Aim.Escape || now>=plan.until || here==plan.target || Danger(plan.target)>16)
                    Select(Aim.Escape,SafeCell(here),now,"crowd",36);
                return;
            }
        }
        bool drop=plan.aim==Aim.Trap || plan.aim==Aim.Mine;
        if(drop && now<plan.until && (plan.phase==Phase.Clear || here==plan.via))return;
        if(ready && enemy>=0 && distance<=4 && ClearShot(here,enemy) &&
           (!Guard || distance>=3 || (moving==heading && CanShoot()))){
            if(KeepDistance(here,enemy)){
                Select(Aim.Escape,Next(here,moving),now,"keep_lead",9);
                return;
            }
            if(ContinueAcross(here,enemy)){
                Select(Aim.Escape,Next(here,moving),now,"cross_safe",9);
                return;
            }
            if(plan.aim!=Aim.Shoot || plan.target!=enemy || now>=plan.until)
                Select(Aim.Shoot,enemy,now,"clear_shot",15);
            return;
        }
        if(distance<=2){
            if(plan.aim!=Aim.Escape || here==plan.target || now>=plan.until || Danger(plan.target)>16)
                Select(Aim.Escape,SafeCell(here),now,"threat",45);
            return;
        }
        if(drop && now<plan.until && plan.phase!=Phase.Recover)return;
        if(plan.aim==Aim.Gold && gold[plan.target] && now<plan.until && !At(plan.target))return;
        if(DropPlan(here,now,true))return;
        bool finishFirst=LastGemFirst && remaining==1;
        int item=finishFirst?-1:FindGold(here,4);
        if(item>=0 && !At(item)){Select(Aim.Gold,item,now,"gold_visible",90);return;}
        if(plan.aim==Aim.Escape && now<plan.started+9 && here!=plan.target)return;
        if(!finishFirst && DropPlan(here,now,false))return;
        // Take the gem under the enemy entrance during a clear approach,
        // before a respawn forces a long crossing of open tunnels.
        const int corner=29;
        if(EarlyCorner && ready && remaining>3 && gems[corner] && Dist(here,corner)<=5 &&
           Crowd(corner,3)==0 && blocked<4 && (memory==null || memory.failed[corner]==0)){
            if(plan.aim!=Aim.Emerald || plan.target!=corner || now>=plan.until)
                Select(Aim.Emerald,corner,now,"clear_corner",75);
            return;
        }
        if(plan.aim==Aim.Emerald && now<plan.until && gems[plan.target] && Danger(plan.target)<32 && blocked<6)return;
        string why=plan.aim==Aim.None?"start":now>=plan.until?"timeout":blocked>=6?"blocked":
            plan.aim==Aim.Emerald && !gems[plan.target]?"gem_gone":"replan";
        int target=Target(here);
        if(target>=0)Select(Aim.Emerald,target,now,why,110);
        else Select(Aim.Explore,SafeCell(here),now,"no_target",36);
    }
    bool At(int cell){
        return Math.Abs(x-20-cell%15*20)<=5 && Math.Abs(y-25-cell/15*18)<=5;
    }
    int PathStep(int here,int target){
        if(here==target)return heading;
        bool side=plan.aim==Aim.Emerald && SideApproach(target);
        if(side)reason="side_gem";
        var cost=new int[150];var first=new int[150];var done=new bool[150];
        for(int i=0;i<150;i++)cost[i]=100000;
        cost[here]=0;
        for(int step=0;step<150;step++){
            int a=-1;
            for(int i=0;i<150;i++)if(!done[i] && cost[i]<100000 && (a<0 || cost[i]<cost[a]))a=i;
            if(a<0)break;
            if(a==target)return first[a];
            done[a]=true;
            for(int d=0;d<4;d++){
                int b=Next(a,d);
                if(b<0 || bags[b] || done[b])continue;
                if(side && b==target && d==1)continue;
                int v=cost[a]+20+FallCost(b)+(memory==null?0:memory.avoid[b]*w[7]/10)+Danger(b)*w[3]/4+(b>=15 && bags[b-15]?w[6]:0)
                    +(gems[b]?0:3)+(a==here && d!=heading?w[4]/8:0)+(blocked>=5 && a==here && d==heading?140:0);
                if(v<cost[b]){cost[b]=v;first[b]=a==here?d:first[a];}
            }
        }
        return Rule(here);
    }
    int Tactics(int here,int now,bool aligned,out bool fire){
        fire=false;goal=plan.target;
        if(reason=="finish_straight")return moving;
        if(FollowShot>0 && now<followUntil && remaining==1 && gems[FinishTarget] && blocked<4){
            int forward=Next(here,followDir);
            if(forward>=0 && !bags[forward] && FallCost(forward)==0){
                reason="follow_shot";return followDir;
            }
        }
        if((Guard || ShaftOnly) && reason=="falling_bag")return escapeDir;
        if(reason=="side_descent")return 3;
        if(reason=="drop_dodge")return dodgeDir;
        if(reason=="cross_safe" || reason=="keep_lead")return moving;
        if(plan.aim==Aim.Shoot){
            int dir=GoalDirection(here,goal);
            if(SkipAimLast && dir!=moving && moving>=0 && moving%2==0){
                int last=StraightTarget(here,95);
                if(last>=0){
                    Select(Aim.Emerald,last,now,"skip_aim",3);
                    goal=last;return moving;
                }
            }
            if(dir==heading && (!(Guard || (AimLast && remaining<=3)) || moving==dir) && CanShoot() && ClearShot(here,goal)){
                if(WaitForTurn && moving>=0 && moving%2!=dir%2){reason="wait_turn";return dir;}
                if(FollowShot>0 && remaining==1 && gems[FinishTarget] && moving==dir){
                    followUntil=now+FollowShot;followDir=dir;
                }
                fire=true;plan.phase=Phase.Trigger;return dir;
            }
            return aligned || dir%2==heading%2?dir:heading;
        }
        if(plan.aim==Aim.Mine || plan.aim==Aim.Trap){
            int dir=plan.exit>plan.via?0:2;
            if(plan.phase==Phase.Undercut && (here==plan.via || !bags[goal]))plan.phase=Phase.Clear;
            if(plan.phase==Phase.Clear && here==plan.exit && At(here))plan.phase=Phase.Wait;
            if(plan.phase==Phase.Wait){
                int loot=FindGold(here,7);
                if(loot>=0 && loot%15==goal%15 && loot>goal){
                    plan.phase=Phase.Recover;plan.target=goal=loot;
                }else return (here==plan.exit && Next(here,1)>=0 && !bags[Next(here,1)])?1:heading;
            }
            if(plan.phase!=Phase.Recover)return dir;
        }
        if(VaryStart && plan.aim==Aim.Emerald && memory!=null){
            int waypoint=memory.Opening(now,here,goal);
            if(waypoint>=0){
                int dir=waypoint>here?0:2,step=Next(here,dir);
                if(step>=0 && !bags[step] && !bags[step-15] && FallCost(step)==0 && Danger(step)<12 && blocked<3){
                    reason="vary_start";return dir;
                }
                memory.detour=-1;
            }
        }
        if(EarlyTurns && plan.aim==Aim.Emerald){
            int dir=ChainGems?ChainTurn(here):-1;
            if(dir>=0){reason="chain_turn";return dir;}
            dir=EnterGem(here);
            if(dir>=0){reason="early_turn";return dir;}
        }
        if(!aligned && blocked<4)return heading;
        if(Guard && plan.aim==Aim.Emerald && here==goal && gems[goal]){
            int ax=20+goal%15*20-x,ay=25+goal/15*18-y;
            if(Math.Max(Math.Abs(ax),Math.Abs(ay))>=5){
                reason="finish_gem";
                return Math.Abs(ax)>Math.Abs(ay)?(ax>0?0:2):(ay>0?3:1);
            }
        }
        if(brain!=null && plan.aim==Aim.Emerald && blocked<4)return Predict(here);
        if(FinishColumn>=0 && plan.aim==Aim.Emerald && goal==FinishTarget && remaining==1 &&
           here/15>=goal/15+2 && Dist(here,goal)>3 && blocked<4){
            int column=here/15>FinishBend && FinishBend>=0?14:FinishColumn;
            int lane=15*(here/15)+column;
            int way=here%15==column?lane-15:lane;
            if(!bags[way] && FallCost(way)==0 && Danger(way)<24){
                reason="finish_lane";
                return PathStep(here,way);
            }
        }
        return PathStep(here,goal);
    }
}
