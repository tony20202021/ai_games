using System;
using System.IO;
using System.Collections.Generic;
public static partial class Goose {
    public static bool Survey;
    public static int Wait;
    public static string Second;
    public static string Map;
    sealed class Route {
        readonly Dictionary<string,string> turns=new Dictionary<string,string>();
        int coastUntil=-1,blueAt=-1,complete=-1;
        int lastSeen=-1000, entry=-1, lastExit=-1000, seenLives=3;
        string order="normal",area="start";
        bool inTunnel;
        readonly int level;
        int spawn=-1,passes;
        bool retry,goGreen;
        readonly List<int> times=new List<int>(),lanes=new List<int>();
        public Route(int stage=1){
            level=stage;
            if(!string.IsNullOrEmpty(Map)){
                string file=stage==1?Map:Path.Combine(Path.GetDirectoryName(Map),"level"+stage+".csv");
                if(stage==2 && Second!=null)file=Second;
                if(stage>1 && !File.Exists(file))return;
                foreach(string line in File.ReadAllLines(file)){
                    if(line.StartsWith("#") || line.Length==0)continue;
                    string[] parts=line.Split(',');
                    if(parts.Length!=2)throw new FormatException(line);
                    if(parts[0].StartsWith("@")){
                        int tick=int.Parse(parts[0].Substring(1)),lane=int.Parse(parts[1]);
                        if(tick<0 || (times.Count>0 && tick<=times[times.Count-1]) || lane<84 || lane>556)throw new FormatException(line);
                        times.Add(tick);lanes.Add(lane);
                    }else turns.Add(parts[0],parts[1]);
                }
            }
        }
        // Portal crest on the centre lane, before the ship reaches the gate.
        public static bool Portal(int cx){
            for(int y=26;y<=140;y+=8){
                if(Count(cx-30,y,60,32,0x5555ff)>95 && Count(cx-30,y,60,32,0x0000aa)>34)return true;
            }
            return false;
        }
        public string Observe(int t,int tube){
            if(t%12==0){
                int lives=LifeIndex();
                if(lives<seenLives){passes=0;goGreen=level==2 && (Collected()&7)==7 && (Collected()&16)==0;retry=true;spawn=t;area="start";order="normal";entry=-1;blueAt=-1;complete=-1;inTunnel=false;lastSeen=-1000;}
                seenLives=lives;
            }
            if(tube>=36)inTunnel=true;
            if(tube==0 && inTunnel){
                inTunnel=false;lastExit=t;passes++;
            }
            if(tube==0 && t-lastExit>150 && t-lastSeen>420 && t%6==0 && (Portal(320) || (area=="shield" && Portal(224)))){
                area=area=="start"?"ammo":area=="ammo"?"shield":area=="shield"?"fuel":"unknown";
                entry=lastSeen=t;
                if(!turns.TryGetValue(area,out order))order="normal";
                return area;
            }
            return null;
        }
        public bool Accelerate(int t){
            if(level!=2 || spawn<0)return false;
            if(retry && turns.ContainsKey("retryFast"))return t-spawn<int.Parse(turns["retryFast"]);
            if(!turns.ContainsKey("boost"))return false;
            int age=t-spawn-int.Parse(turns["boost"]);
            return age>=0 && age<int.Parse(turns["duration"]);
        }
        public void Set(string turn){order=turn;}
        public Route Clone(){return (Route)MemberwiseClone();}
        public void Steer(int t,int tube,int x,int delta,ref int goal,ref int key,int gap=0){
            if(level>1){
                if(spawn<0)spawn=t;
                if(retry && turns.ContainsKey("retryLane") && tube==0){
                    goal=t-spawn<int.Parse(turns["retryTurn"])?int.Parse(turns["retryLane"]):320;
                    if((Collected()&7)==7 && lastExit>spawn && t-lastExit<660 && turns.ContainsKey("afterPink"))goal=int.Parse(turns["afterPink"]);
                    if(passes>=2 && turns.ContainsKey("afterFuel"))goal=int.Parse(turns["afterFuel"]);
                    if(passes==2 && turns.ContainsKey("cross") && turns.ContainsKey("bank") && t-lastExit>=int.Parse(turns["cross"])){
                        goal=int.Parse(turns["bank"]);
                        if(turns.ContainsKey("returnAt") && t-lastExit>=int.Parse(turns["returnAt"]))goal=int.Parse(turns["returnLane"]);
                    }
                    if(passes==1 && goGreen && turns.ContainsKey("green") && t-lastExit>=90 && lastExit>spawn && t-lastExit<520)goal=int.Parse(turns["green"]);
                    int stop=x+delta*3;
                    key=x<0 || Math.Abs(stop-goal)<14?0:stop>goal?276:275;
                    return;
                }
                if(times.Count>0 && tube==0){
                    for(int i=times.Count-1;i>=0;i--){
                        if(t-spawn<times[i])continue;
                        goal=lanes[i];
                        int stop=x+delta*3;
                        key=x<0 || Math.Abs(stop-goal)<14?0:stop>goal?276:275;
                        return;
                    }
                }
                if(tube==0 && turns.ContainsKey("yellow") && (Collected()&1)==0 && t-lastSeen>420){
                    goal=int.Parse(turns["yellow"]);
                    int aim=x+delta*3;
                    key=x<0 || Math.Abs(aim-goal)<14?0:aim>goal?276:275;
                }
                return;
            }
            if(complete>=0 && t-complete>240 && (tube>300 || (tube==0 && lastExit>complete && t-lastExit<125))){
                goal=320;key=0;return;
            }
            if(tube==0 && area=="fuel" && turns.ContainsKey("gap") && Collected()==63){
                if(complete<0)complete=t;
                bool hole=Count(286,110,68,182,0x000000)>1200;
                goal=(hole || t-complete<114)?int.Parse(turns["gap"]):320;
                int aim=x+delta*3;
                key=x<0 || Math.Abs(aim-goal)<16?0:aim>goal?276:275;
                return;
            }
            if(area=="shield" && order=="exit-left" && tube>=60 && gap>=15){
                goal=200;key=276;return;
            }
            if(area=="fuel" && turns.ContainsKey("pink") && tube>=60 && gap>=3){
                goal=392;key=275;return;
            }
            if(tube>0)return;
            if(area=="start" && turns.ContainsKey("yellow") && t<1100){
                goal=(Collected()&1)==0 && t>=555?200:320;
                int aim=x+delta*3;
                key=x<0 || Math.Abs(aim-goal)<15?0:aim>goal?276:275;
                return;
            }
            if(area=="ammo" && lastExit>entry && t-lastExit<420){
                if(t-lastExit>120 && x>=304 && x<=336 && Math.Abs(delta)<5 && Count(276,132,88,160,0xffffff)>32)coastUntil=t+96;
                if(t<coastUntil){goal=320;key=0;return;}
            }
            if(area=="shield" && order=="exit-left" && lastExit<entry && t-entry<315){
                // During the shield approach the gate and a moving enemy can both look like the hull.
                goal=320;key=0;return;
            }
            if(area=="fuel" && order=="enter"){
                if(lastExit>=entry){
                    if(!turns.ContainsKey("pink"))return;
                    int age=t-lastExit;
                    int collected=Collected();
                    if(age<160 && (collected&2)==0)goal=int.Parse(turns["pink"]);
                    else if(age<620 && (collected&8)==0)goal=int.Parse(turns["blue"]);
                    else if(age<1010 && (collected&32)==0){
                        if(blueAt<0)blueAt=t;
                        goal=t-blueAt<Wait?408:int.Parse(turns["cyan"]);
                    }
                    else return;
                    if(age<12 && x<0){key=275;return;}
                }else goal=224;
                int aim=x+delta*3;
                key=x<0 || Math.Abs(aim-goal)<14?0:aim>goal?276:275;
                return;
            }
            if(entry<0 || order=="normal")return;
            bool skip=order.StartsWith("skip");
            int elapsed=t-(skip?entry:lastExit);
            if(skip ? elapsed>=210 || lastExit>=entry : lastExit<entry || elapsed>=(area=="shield"?390:126))return;
            bool left=order.EndsWith("left");
            goal=left?(elapsed>=108?220:200):440;
            if(elapsed<(area=="shield"?18:21))key=left?276:275;
            else{
                int stop=x+delta*3;
                key=x<0 || Math.Abs(goal-stop)<15?0:stop>goal?276:275;
            }
        }
    }
    static void Compare(string dir,string area,int t,int prev,int steer,int mask,Resources source,Route current){
        Core.CaptureDecision();
        int[] pixels=(int[])frame.Clone();
        using(var file=new StreamWriter(Path.Combine(dir,area+".csv"))){
            file.WriteLine("turn,start,entry,exit,death,minLives,shield,mask");
            foreach(string turn in new[]{"normal","exit-left","exit-right","skip-left","skip-right"}){
                Core.RestoreDecision();
                Array.Copy(pixels,frame,pixels.Length);
                var controller=source.Fork();
                var route=current.Clone();route.Set(turn);
                int startLives=Lives(),min=startLives,death=-1,began=-1,end=-1;
                int last=prev,held=steer,tube=0,gap=0,shield=0,observed=mask;
                for(int dt=0;dt<=1080;dt+=3){
                    if(dt>0){Core.Tick(3);Core.Copy(frame);}
                    tube=Grid(tube,ref gap);
                    if(tube==36 && began<0)began=dt;
                    if(tube==0 && began>=0 && end<0)end=dt;
                    if(dt%12==0){
                        min=Math.Min(min,Lives());
                        if(min<startLives){death=dt;break;}
                        shield=Count(130,386,108,12,0x5555ff);
                        observed=Collected();
                    }
                    int x=Ship(last),v=x<0?0:Math.Max(-18,Math.Min(18,x-last));
                    if(x>=0)last=x;
                    int goal=320,stop=x+3*v;
                    int key=x<0 || Math.Abs(stop-goal)<15?0:stop>goal?276:275;
                    controller.Update(t+dt,x,v,tube,observed,ref goal,ref key);
                    if(dt>0)route.Observe(t+dt,tube);
                    route.Steer(t+dt,tube,x,v,ref goal,ref key);
                    if(held!=key){
                        if(held!=0)Core.Press(held,false);
                        if(key!=0)Core.Press(key,true);
                        held=key;
                    }
                    if(dt==180 || (end>=0 && (dt-end==42 || dt-end==120)))
                        Core.Save(Path.Combine(dir,area+"-"+turn+"-"+(dt==180?"in":(dt-end).ToString())+".png"));
                }
                file.WriteLine("{0},{1},{2},{3},{4},{5},{6},{7}",turn,t,began,end,death,min,shield,observed);
                file.Flush();
            }
        }
        Core.RestoreDecision();Array.Copy(pixels,frame,pixels.Length);
    }
    static int Grid(int tube,ref int lostGrid){
        int lines=Count(64,20,508,200,0x00aa00)+Count(64,20,508,200,0x0000aa)+Count(64,20,508,200,0xaa0000);
        bool inside=lines>450 && Count(64,20,508,200,0x000000)>13000;
        lostGrid=inside?0:lostGrid+3;
        return inside || (tube>=36 && lostGrid<=18)?tube+3:0;
    }
}
