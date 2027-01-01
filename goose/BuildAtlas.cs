using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

// One observation per strip and traversal. Repeated frames are not independent votes.
public static class BuildAtlas {
    class Sample {
        public int d,x,t,life,pass,level,part;
        public string road,ev;
        public string[] marks;
        public string supply="O";
        public int[] bars;
        public Sample(string line){
            string[] a=line.Split(',');
            level=int.Parse(a[0]);life=int.Parse(a[1]);pass=int.Parse(a[2]);part=int.Parse(a[3]);
            t=int.Parse(a[4]);d=int.Parse(a[5]);road=a[8];x=int.Parse(a[10]);ev=a[12];
            marks=a[9].Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
            bars=a.Skip(13).Select(int.Parse).ToArray();
        }
    }
    class Strip {
        public int count,loss;
        public int[] holes=new int[10],risk=new int[10];
        public Dictionary<string,int> votes=new Dictionary<string,int>();
        public int lane;
        public string Terrain(){
            return new string(holes.Select(h=>count==0?'?':h*2>=count?'#':h*5>=count?'?':'.').ToArray());
        }
        public string[] Reliable(){
            return votes.Where(v=>v.Key[0]=='+' || (v.Value>=2 && v.Value*3>=count)).Select(v=>v.Key).OrderBy(s=>s).ToArray();
        }
    }
    static int Lane(int x){return Math.Max(0,Math.Min(9,(x-80)/48));}
    static int Bin(int d){return Math.Max(0,(d+16)/32);}
    class Section {
        public SortedDictionary<int,Strip> rows=new SortedDictionary<int,Strip>();
        public int visits;
        public Strip At(int n){
            if(!rows.ContainsKey(n))rows[n]=new Strip();
            return rows[n];
        }
        int Align(List<Sample> samples){
            // Distances restart at a tunnel exit. Correct a small residual shift using gaps and fixed fixtures.
            int delta=0,best=0;
            for(int j=-4;j<=4;j++){
                int score=-Math.Abs(j)*3;
                foreach(var s in samples){
                    Strip row;
                    if(!rows.TryGetValue(Bin(s.d)+j,out row) || row.count==0)continue;
                    for(int i=0;i<s.road.Length;i++){
                        if(s.road[i]=='#')score+=row.holes[i]*2>=row.count?2:-1;
                    }
                    foreach(string mark in s.marks)if("ST".Contains(mark[0]) && row.votes.ContainsKey(mark))score+=3;
                }
                if(score>best){best=score;delta=j;}
            }
            return delta;
        }
        public void Add(List<Sample> samples){
            int shift=Align(samples);
            var entry=samples.LastOrDefault(s=>s.ev=="enter");
            visits++;
            foreach(var group in samples.Where(s=>s.road.Length==10).GroupBy(s=>Bin(s.d)+shift)){
                if(group.Key<0)continue;
                var r=At(group.Key);r.count++;
                int n=group.Count();
                for(int i=0;i<10;i++)if(group.Count(s=>s.road[i]=='#')*2>=n)r.holes[i]++;
                var marks=group.SelectMany(s=>s.marks).Distinct().ToList();
                foreach(var m in marks){
                    if(m[0]=='M' && marks.Any(a=>"OS".Contains(a[0]) && Math.Abs(int.Parse(a.Substring(1))-int.Parse(m.Substring(1)))<=24))continue;
                    if(m[0]=='G')Vote(r,"g"+m.Substring(1));
                    if(m[0]=='O' && entry!=null && entry.d-group.First().d<=280 && entry.supply!="O"){
                        Vote(r,entry.supply+m.Substring(1));
                    }else if("OSTM".Contains(m[0]))Vote(r,m);
                }
            }
            foreach(var s in samples){
                if(s.ev=="loss"){
                    var r=At(Math.Max(0,Bin(s.d-128)+shift));r.loss++;
                    if(s.x>=0)r.risk[Lane(s.x)]++;
                }
                if(!s.ev.StartsWith("pickup"))continue;
                int bits=int.Parse(s.ev.Substring(6));
                for(int k=0;k<6;k++){
                    if((bits&(1<<k))==0)continue;
                    char color="YPRBGC"[k];
                    // Infer location from a matching colour seen before the HUD changed.
                    var hit=(from p in samples where p.t<=s.t && s.d-p.d>=64 && s.d-p.d<=340
                             from m in p.marks where m[0]==color
                             orderby Math.Abs(s.d-p.d-170)
                             select new {p.d, x=int.Parse(m.Substring(1))}).FirstOrDefault();
                    var prev=samples.LastOrDefault(p=>p.t<=s.t-24 && p.x>=0);
                    int x=hit!=null?hit.x:prev!=null?prev.x:s.x;
                    int d=hit!=null?hit.d:s.d-170;
                    if(x>0)Vote(At(Math.Max(0,Bin(d)+shift)),"+"+color+(104+48*Lane(x))+(hit==null?"~":""));
                }
            }
        }
        static void Vote(Strip r,string m){if(!r.votes.ContainsKey(m))r.votes[m]=0;r.votes[m]++;}
        public void Plan(int fuel,int ammo,int shield,int stock){
            // Dynamic programming, up to one lane of horizontal motion per strip.
            foreach(var pair in rows){
                // Portal edges and colourful gems occasionally satisfy the mine detector.
                var r=pair.Value;
                foreach(string g in r.votes.Keys.Where(m=>m[0]=='g').ToArray()){
                    if(rows.Any(p=>Math.Abs(p.Key-pair.Key)<=1 && p.Value.votes.Keys.Any(a=>a.TrimEnd('~')=="+G"+g.Substring(1))))r.votes.Remove(g);
                }
                foreach(string m in r.votes.Keys.Where(m=>m[0]=='M').ToArray()){
                    int x=int.Parse(m.Substring(1));
                    if(rows.Any(p=>Math.Abs(p.Key-pair.Key)<=1 && p.Value.votes.Keys.Any(a=>
                        a.StartsWith("+")?int.Parse(a.Substring(2).TrimEnd('~'))==x:
                        "OAFHS".Contains(a[0]) && Math.Abs(int.Parse(a.Substring(1))-x)<=24)))r.votes.Remove(m);
                }
            }
            int end=rows.Keys.Max();
            int[,] from=new int[end+1,10];
            int[] cost=new int[10];
            for(int n=0;n<=end;n++){
                var r=At(n);var road=r.Terrain();int[] next=new int[10];
                for(int i=0;i<10;i++){
                    int best=int.MaxValue;
                    for(int j=Math.Max(0,i-1);j<=Math.Min(9,i+1);j++){
                        int c=cost[j]+Math.Abs(j-i)*5;
                        if(c<best){best=c;from[n,i]=j;}
                    }
                    int price=road[i]=='#'?10000:road[i]=='?'?36:0;
                    price+=Math.Min(150,r.risk[i]*30);
                    foreach(var mark in r.Reliable()){
                        int x=int.Parse(mark.Substring(mark[0]=='+'?2:1).TrimEnd('~'));
                        int dx=Math.Abs(x-(104+48*i));
                        if(dx>24)continue;
                        switch(mark[0]){
                            case '+':price-=40+60*Math.Min(r.count,r.votes[mark])/Math.Max(1,r.count);break;
                            case 'g':price-=25;break;
                            case 'M':price+=shield<50?120:75;break;
                            case 'T':price+=ammo<35?110:65;break;
                            case 'S':if(stock<4)price-=40;break;
                            case 'A':if(ammo<50)price-=25;break;
                            case 'F':if(fuel<50)price-=25;break;
                            case 'H':if(shield<60)price-=25;break;
                        }
                    }
                    // Prefer central lanes in featureless regions, without overriding known pickups.
                    next[i]=best+price+(i==4 || i==5?0:1);
                }
                cost=next;
            }
            int lane=Array.IndexOf(cost,cost.Min());
            for(int n=end;n>=0;n--){rows[n].lane=rows[n].count==0 || rows[n].Terrain()[lane]!='.'?-1:lane;lane=from[n,lane];}
        }
    }
    public static void Build(string[] files,string folder,int fuel,int ammo,int shield,int rockets){
        var sections=new SortedDictionary<string,Section>();
        var events=new List<string>{"run,level,life,pass,frame,kind,x,distance,fuel,ammo,shield,rockets"};
        var gaps=new List<string>{"run,level,life,pass,frame,exit,resource,fuelDelta,ammoDelta,shieldDelta"};
        var unique=new HashSet<string>();
        foreach(string file in files){
            var raw=File.ReadAllText(file);
            if(!unique.Add(raw))continue;
            string name=Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(file)))+"-"+Path.GetFileNameWithoutExtension(file);
            var samples=raw.Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries).Skip(1).Select(a=>new Sample(a.TrimEnd())).ToList();
            Sample entry=null;
            foreach(var s in samples.Where(p=>p.ev!="")){
                events.Add(string.Join(",",name,s.level,s.life,s.pass,s.t,s.ev,s.x,s.d,string.Join(",",s.bars)));
                if(s.ev=="enter")entry=s;
                else if(s.ev=="exit" && entry!=null && s.life==entry.life && s.level==entry.level){
                    int[] gains=Enumerable.Range(0,3).Select(i=>s.bars[i]-entry.bars[i]).ToArray();
                    string type=gains.Max()>=6?new[]{"FUEL","AMMO","SHIELD"}[Array.IndexOf(gains,gains.Max())]:"unknown";
                    entry.supply=type=="FUEL"?"F":type=="AMMO"?"A":type=="SHIELD"?"H":"O";
                    gaps.Add(string.Join(",",name,s.level,s.life,entry.pass,entry.t,s.t,type,string.Join(",",gains)));
                    entry=null;
                }
            }
            foreach(var leg in samples.GroupBy(s=>new{s.level,s.life,s.pass})){
                // Do not stitch across an uncertain camera cut.
                var piece=leg.TakeWhile(s=>s.ev!="cut").ToList();
                if(piece.Count<5 || piece.Max(s=>s.d)<96)continue;
                string key=leg.Key.level+","+(leg.Key.life==3?"main":"retry")+","+leg.Key.pass;
                if(!sections.ContainsKey(key))sections[key]=new Section();
                sections[key].Add(piece);
            }
        }
        if(sections.Count==0)throw new InvalidDataException("No usable chart data");
        Directory.CreateDirectory(folder);
        var map=new List<string>{"level,mode,pass,distance,observations,terrain,marks,losses,lossByLane,suggestX"};
        foreach(var pair in sections){
            pair.Value.Plan(fuel,ammo,shield,rockets);
            foreach(var row in pair.Value.rows){
                Strip r=row.Value;
                string symbols=string.Join(" ",r.Reliable().Select(m=>m+":"+r.votes[m]));
                map.Add(string.Join(",",pair.Key,row.Key*32,r.count,r.Terrain(),symbols,r.loss,string.Join(" ",r.risk),r.lane<0?-1:104+48*r.lane));
            }
        }
        File.WriteAllLines(Path.Combine(folder,"map.csv"),map);
        File.WriteAllLines(Path.Combine(folder,"events.csv"),events);
        File.WriteAllLines(Path.Combine(folder,"tunnels.csv"),gaps);
    }
}
