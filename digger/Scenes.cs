using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;

// Schematic training images. The teacher knows the map; the student sees only Read() results.
public partial class Digger {
    const string Version="Digger-Steps-24-48-4-v1";
    ActionValues brain;
    void LoadModel(string file){
        brain=new ActionValues(24,48,4,0);brain.Load(file,Version);
    }
    static int Next(int cell,int d){
        int a=cell%15+dx[d],b=cell/15+dy[d];
        return a<0 || a>=15 || b<0 || b>=10?-1:a+15*b;
    }
    double[] Features(int here){
        double[] input=new double[24];
        for(int d=0;d<4;d++){
            int n=Next(here,d),k=d*6;
            if(n<0)continue;
            input[k]=1;
            input[k+1]=gems[n]?1:0;
            input[k+2]=bags[n]?1:0;
            input[k+3]=Math.Min(1,Danger(n)/44.0);
            input[k+4]=goal>=0 && Dist(n,goal)<Dist(here,goal)?1:0;
            for(int j=0;j<4;j++){
                int far=Next(n,j);
                if(far>=0 && far!=here && !bags[far] && Danger(far)<35)input[k+5]+=1.0/3;
            }
        }
        return input;
    }
    int Predict(int here){
        var scores=brain.Predict(Features(here));
        int a=-1;
        for(int d=0;d<4;d++)if(Next(here,d)>=0 && (a<0 || scores[d]>scores[a]))a=d;
        return a;
    }
    static double[] Teacher(char[] board,int start){
        var dist=new int[150];
        var q=new Queue<int>();
        for(int i=0;i<150;i++){
            dist[i]=board[i]=='G'?0:999;
            if(dist[i]==0)q.Enqueue(i);
        }
        while(q.Count>0){
            int i=q.Dequeue();
            for(int d=0;d<4;d++){
                int n=Next(i,d);
                if(n<0 || board[n]=='B' || board[n]=='M' || dist[n]<=dist[i]+1)continue;
                dist[n]=dist[i]+1;q.Enqueue(n);
            }
        }
        if(dist[start]==999)return null;
        var labels=new double[4];
        for(int d=0;d<4;d++){
            int n=Next(start,d);
            if(n>=0 && dist[n]<dist[start])labels[d]=1;
        }
        return labels;
    }
    void Box(int i,int j,int width,int height,int color){
        for(int b=j;b<j+height;b++)for(int a=i;a<i+width;a++){
            int k=b*1280+a*2;
            pixels[k]=pixels[k+1]=pixels[k+640]=pixels[k+641]=color|unchecked((int)0xff000000);
        }
    }
    void Render(char[] board,Random random){
        const int green=0x54f880,red=0xff4b53,yellow=0xffdc47;
        Box(0,0,320,200,0x101929);
        for(int i=0;i<150;i++){
            int a=20+20*(i%15),b=25+18*(i/15);
            Box(a-9,b-8,19,17,random.Next(2)==0?0x1e3040:0x1c2840);
            int u=a+random.Next(-1,2),v=b+random.Next(-1,2);
            switch(board[i]){
                case '#':
                    for(int j=-7;j<=7;j++)for(int l=-9;l<=9;l++)Box(a+l,b+j,1,1,(j+l)%2==0?yellow:red);
                    break;
                case 'O':
                    Box(a-4,b-3,9,6,yellow);break;
                case 'P':
                    Box(u-4,v-3,9,7,red);Box(u-2,v-5,5,2,yellow);
                    Box(u-3,v+4,2,1,green);Box(u+2,v+4,2,1,green);break;
                case 'G':
                    for(int j=-5;j<=5;j++)Box(u-5+Math.Abs(j),v+j,11-2*Math.Abs(j),1,green);
                    break;
                case 'B':
                    Box(a-5,b-4,11,9,yellow);Box(a-3,b,7,1,0);break;
                case 'M':
                    Box(u,v-4,2,9,green);Box(u-2,v+3,6,2,green);
                    Box(u-3,v-2,3,4,yellow);Box(u+2,v-2,3,4,yellow);
                    Box(u-3,v,1,1,0);Box(u+4,v,1,1,0);break;
            }
        }
    }
    void WriteImage(string path){
        using(var b=new Bitmap(640,400,PixelFormat.Format32bppArgb)){
            var data=b.LockBits(new Rectangle(0,0,640,400),ImageLockMode.WriteOnly,b.PixelFormat);
            System.Runtime.InteropServices.Marshal.Copy(pixels,0,data.Scan0,pixels.Length);
            b.UnlockBits(data);b.Save(path,ImageFormat.Png);
        }
    }
    static char[] Draw(Random r){
        var cells=new char[150];
        for(int i=0;i<150;i++)cells[i]='.';
        int p=r.Next(150);cells[p]='P';
        int count=r.Next(4,24);
        for(int j=0;j<count;j++){
            int i=r.Next(150);
            if(j<3)i=Next(p,r.Next(4));
            if(i>=0 && cells[i]=='.')cells[i]=r.Next(3)==0?'M':'B';
        }
        int gems=r.Next(1,9);
        while(gems>0){
            int i=r.Next(150);
            if(cells[i]!='.')continue;
            cells[i]='G';gems--;
        }
        return cells;
    }
    static char[] Parse(string path){
        string[] lines=File.ReadAllLines(path);
        string cells=string.Join("",lines);
        if(lines.Length!=10 || Array.Exists(lines,s=>s.Length!=15) || cells.IndexOf('P')<0 ||
           cells.IndexOf('P')!=cells.LastIndexOf('P') || !cells.Contains("G") ||
           Array.Exists(cells.ToCharArray(),c=>".PBMGO#".IndexOf(c)<0))throw new InvalidDataException("Expected 10x15 grid, one P, at least one G, optional B M O #");
        return cells.ToCharArray();
    }
    class Example { public double[] input,target; }
    public static void Study(string folder,string policy,string model,int count,int seed,string path){
        var bot=new Digger();
        bot.w=Array.ConvertAll(File.ReadAllText(policy).Trim().Split(','),int.Parse);
        bot.brain=new ActionValues(24,48,4,391);
        var examples=new List<Example>();
        var random=new Random(seed);
        bool custom=path.Length>0;
        if(custom)bot.LoadModel(model);
        int tests=custom?1:Math.Max(100,count/5),rule=0,net=0,seen=0;
        if(custom)count=0;
        using(var log=new StreamWriter(Path.Combine(folder,"test.csv"))){
            log.WriteLine("board,correct,rule,network,recognized");
            for(int i=0;i<count+tests;i++){
                if(i==count && !custom){
                    for(int epoch=0;epoch<30;epoch++){
                        for(int j=examples.Count-1;j>0;j--){
                            int k=random.Next(j+1);var temp=examples[k];examples[k]=examples[j];examples[j]=temp;
                        }
                        foreach(var e in examples)bot.brain.Predict(e.input,e.target,.035/(1+.08*epoch));
                    }
                    bot.brain.Save(Path.Combine(folder,"scenes.net"),Version);
                    random=new Random(seed+7919);
                }
                var board=custom?Parse(path):Draw(random);
                int start=Array.IndexOf(board,'P');
                var labels=Teacher(board,start);
                if(labels==null){if(custom)throw new InvalidDataException("No route");i--;continue;}
                bot.Render(board,random);bot.Read();
                int here=Col(bot.x)+15*Row(bot.y);
                bot.goal=-1;bot.blocked=0;bot.heading=0;
                bot.goal=bot.Target(here);
                if(i<count){examples.Add(new Example{input=bot.Features(here),target=labels});continue;}
                if(i-count<4)bot.WriteImage(Path.Combine(folder,"example-"+(i-count)+".png"));
                int r=bot.Rule(here),n=bot.Predict(here);
                if(custom){
                    bot.Strategy(here,0,true);
                    bool fire;
                    int dir=bot.Tactics(here,0,true,out fire);
                    Console.WriteLine("strategy={0} phase={1} target={2} direction={3} fire={4}",bot.plan.aim,bot.plan.phase,bot.goal,"RULD"[dir],fire);
                }
                bool ok=bot.x>=0 && here==start;
                for(int j=0;j<150;j++){
                    int cell=j;
                    bool enemy=bot.enemies.Exists(k=>Col(k%320)+Row(k/320)*15==cell);
                    if(enemy!=(board[j]=='M') || bot.gems[j]!=(board[j]=='G') || bot.bags[j]!=(board[j]=='B'))ok=false;
                }
                string correct="";
                for(int d=0;d<4;d++)if(labels[d]>0)correct+="RULD"[d];
                log.WriteLine(string.Join(",",new string(board),correct,"RULD"[r],"RULD"[n],ok?1:0));
                if(ok)seen++;if(labels[r]>0)rule++;if(labels[n]>0)net++;
            }
        }
        Console.WriteLine("training={0} tests={1} recognized={2} rule={3} neural={4}",count,tests,seen,rule,net);
    }
}
