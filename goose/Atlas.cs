using System;
using System.IO;
using System.Text;
public static partial class Goose {
    public static bool Chart;
    public static string Guide;
    sealed class Cartographer {
        readonly System.Collections.Generic.Dictionary<int,int> guide=new System.Collections.Generic.Dictionary<int,int>();
        public Cartographer(){
            if(Guide==null)return;
            foreach(string line in File.ReadLines(Guide)){
                var c=line.Split(',');
                if(c.Length==10 && c[0]=="2" && c[1]=="retry" && c[2]=="2" && int.Parse(c[4])>=2){
                    int lane=int.Parse(c[9]);
                    if(lane>=104 && lane<=536 && c[5][(lane-104)/48]=='.')guide[int.Parse(c[3])]=lane;
                }
            }
        }
        public void Navigate(int x,int delta,int tube,int mask,ref int goal,ref int key){
            if(finished || valid==0 || stage!=2 || lives>=3 || pass!=2 || part!=pass || tube!=0 || (mask&15)!=15 || x<0)return;
            int lane;
            // Strip is observed at y=112. Look ahead by about half the distance to the ship.
            if(!guide.TryGetValue(Math.Max(0,(offset-64+16)/32)*32,out lane))return;
            goal=lane;
            int stop=x+delta*3;
            key=Math.Abs(stop-goal)<14?0:stop>goal?276:275;
        }
        int[] last=new int[640*212];
        int stage=-1,lives=-1,part,offset,prior,valid,pass,previousMask,ship=-1;
        bool inside,finished;
        int peak;
        int lastSeenX=-1,lastSeenD;
        readonly int[] recentX=new int[48],recentD=new int[48];int index;
        void Record(int x){
            if(x>=0){lastSeenX=x;lastSeenD=offset;}
            recentX[index%48]=lastSeenX;recentD[index%48]=lastSeenD;index++;
        }
        readonly StringBuilder rows=new StringBuilder("level,life,pass,part,t,distance,shift,quality,terrain,objects,x,mask,event,fuel,ammo,shield,rockets\n");
        // Compare terrain only. Most of the ship and the whole HUD are outside the sample.
        int Scroll(out int quality){
            int best=-1,dy=0;
            for(int d=0;d<=64;d+=2){
                int score=0;
                for(int y=26;y<202;y+=14)for(int x=72+(y%22);x<568;x+=22){
                    int a=last[640*y+x],b=frame[640*(y+d)+x];
                    if(a==b)score++;
                }
                if(score>best || (score==best && Math.Abs(d-prior)<Math.Abs(dy-prior))){best=score;dy=d;}
            }
            quality=best;return dy;
        }
        static char ObjectAt(int x,int y){
            int white=Count(x-16,y-12,32,24,0xffffff);
            if(white>=3 && white<=25){
                for(int i=0;i<6;i++){
                    int n=Count(x-16,y-12,32,24,ink[i]);
                    if(n<43)continue;
                    if(i==5 || i==3){
                        if(Count(x-22,y-18,44,36,ink[i])-n>38)continue;
                    }
                    return "YPRBGC"[i];
                }
            }
            if(Count(x-18,y-14,36,28,0xaaaaaa)>44)return 'T';
            if(Count(x-16,y-12,32,24,0x5555ff)>10 && Count(x-14,y-14,28,24,0x55ffff)>12)return 'M';
            return '.';
        }
        static string Terrain(int y){
            var road=new StringBuilder();
            for(int x=104;x<=536;x+=48){
                int black=Count(x-20,y-8,40,16,0);
                road.Append(black>135?'#':black>75?'?':'.');
            }
            return road.ToString();
        }
        static string Objects(){
            var marks=new StringBuilder();
            for(int x=104;x<=536;x+=48){
                char c=ObjectAt(x,112);
                if(c!='.')marks.Append(c).Append(x).Append(' ');
            }
            for(int x=128;x<=512;x+=48){
                if(Count(x-28,96,56,32,0x5555ff)>95 && Count(x-28,96,56,32,0x0000aa)>34)
                    marks.Append('O').Append(x).Append(' ');
                if(Count(x-30,106,60,12,0xffffff)>32 && Count(x-32,116,64,44,0x0000aa)>22)
                    marks.Append('S').Append(x).Append(' ');
            }
            return marks.ToString().Trim();
        }
        public void Sample(int t,int level,int reserve,int tube,int x,int mask){
            if(finished)return;
            if(Color(62,14)!=0xffffff){valid=0;return;}
            if(!Unlimited && lives==0 && Lives()>0 && level==stage){finished=true;return;}
            string ev="";
            if(level!=stage || lives!=reserve){
                bool loss=level==stage;
                if(loss){
                    int j=(index+48-Math.Min(index,30))%48;
                    if(index>0){ship=recentX[j];offset=recentD[j];}
                    Write(t,"","","loss",0,0);
                }
                index=0;lastSeenX=-1;lastSeenD=0;
                stage=level;lives=reserve;part=pass=offset=valid=prior=0;inside=false;ship=-1;
                previousMask=mask;ev=loss?"respawn":"start";
            }
            if(tube>0 && mask!=previousMask){
                int added=mask & ~previousMask;
                previousMask=mask;
                if(added!=0)Write(t,"","","pickup"+added,0,0);
            }
            if(tube>=36 && !inside){inside=true;valid=0;Write(t,"","","enter",0,0);}
            if(inside){
                if(tube>0)return;
                inside=false;part++;pass++;offset=prior=0;index=0;lastSeenX=-1;lastSeenD=0;ev="exit";
            }
            if(tube>0){valid=0;return;}
            int q=0,d=0;
            if(valid>0){
                d=Scroll(out q);
                if(q<170){part++;offset=prior=d=0;ev="cut";}
            }
            prior=d;offset+=d;
            Array.Copy(frame,640*26,last,640*26,640*176);valid++;
            if(x>=0)ship=x;
            Record(x);
            int scored=6*(level-1)+Bits(mask);
            peak=Math.Max(peak,scored);
            if(mask!=previousMask){ev+="pickup"+(mask & ~previousMask);previousMask=mask;}
            if(d>0 || ev!="" || t%30==0)Write(t,Terrain(112),Objects(),ev,d,q);
        }
        void Write(int t,string terrain,string objects,string ev,int d,int q){
            int stock=0;
            for(int i=0;i<6;i++)if(Count(402+32*i,354,30,24,0xffffff)>15)stock++;
            rows.AppendFormat("{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13},{14},{15},{16}\n",
              stage,lives,pass,part,t,offset,d,q,terrain,objects,ship,previousMask,ev,
              Count(130,354,108,12,0xff5555),Count(130,370,108,12,0x55ff55),Count(130,386,108,12,0x5555ff),stock);
        }
        public void Save(string dir){
            var csv=rows.ToString();
            File.WriteAllText(Path.Combine(dir,"chart.csv"),csv);
            if(!dir.EndsWith("-test",StringComparison.OrdinalIgnoreCase))return;
            // Each worker owns a bounded ring. Keep its first evidence of each milestone too.
            var folder=Directory.CreateDirectory(Path.Combine(dir,"charts")).FullName;
            string cursor=Path.Combine(folder,"cursor");
            int slot=0;
            if(File.Exists(cursor))int.TryParse(File.ReadAllText(cursor),out slot);
            string file=Path.Combine(folder,"slot"+(slot%24)+".csv");
            File.WriteAllText(file+".tmp",csv);
            if(File.Exists(file))File.Replace(file+".tmp",file,null);
            else File.Move(file+".tmp",file);
            File.WriteAllText(cursor,((slot+1)%24).ToString());
            string milestone=Path.Combine(folder,"total"+peak+".csv");
            if(!File.Exists(milestone))File.Copy(file,milestone);
        }
    }
}
