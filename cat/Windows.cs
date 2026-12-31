using System;
using System.IO;
public partial class Cat {
    public static string WindowModel,Challenger;
    WindowNet neural;
    StreetMotion streetMotion;
    static bool IsRoom(string scene){
        return scene=="room" || scene=="dogs" || scene=="bird" || scene=="shelf" || scene=="cheese" ||
            scene=="fishbowl" || scene=="hearts" || scene=="aquarium";
    }
    int[][] jumps;
    long jumpUntil;
    int jumpKey;
    public void LoadWindows(){
        if(WindowModel!=null){neural=new WindowNet();neural.Load(WindowModel);}
        if(string.IsNullOrEmpty(Policies))return;
        string path=Path.Combine(Policies,"windows.txt");
        if(!File.Exists(path))return;
        jumps=Array.ConvertAll(File.ReadAllLines(path),line=>Array.ConvertAll(line.Split(','),int.Parse));
        foreach(var a in jumps)if(a.Length!=3 || a[0]<0 || a[0]>640 || a[1]<-400 || a[1]>400 || a[2]<0 || a[2]>8)
            throw new InvalidDataException("Invalid window example");
    }
    public int Match(int dx,int dy){
        int score=47,choice=-1;
        if(jumps!=null)foreach(var a in jumps){
            int d=Math.Abs(Math.Abs(dx)-a[0])+4*Math.Abs(dy-a[1]);
            if(d<score){score=d;choice=a[2];}
        }
        if(dx<0 && choice>=3)choice+=choice%2==1?1:-1;
        return choice;
    }
    public static void StudyWindow(string local,string folder,string checkpoint,int rounds,int seed,bool compare){
        var bot=new Cat{folder=folder};
        if(compare){
            bot.LoadWindows();
            if(bot.jumps==null)throw new FileNotFoundException("No windows.txt");
        }
        Core.Start(local,"CAT.EXE",3000);
        try{
            bot.Step(300);
            if(Directory.Exists(checkpoint)){
                var files=Directory.GetFiles(checkpoint,"window-*.gz");
                if(files.Length==0)throw new FileNotFoundException("No window snapshots");
                Array.Sort(files,StringComparer.Ordinal);
                foreach(var file in files){
                    if(File.Exists(Path.Combine(folder,"STOP")))break;
                    bot.folder=Directory.CreateDirectory(Path.Combine(folder,Path.GetFileNameWithoutExtension(file))).FullName;
                    bot.WindowTrials(file,rounds,seed,folder);
                }
            }else bot.WindowTrials(checkpoint,rounds,seed,folder);
        }finally{Core.Close();}
    }
    void WindowTrials(string checkpoint,int rounds,int seed,string root){
        var bot=this;
        Core.LoadPractice(checkpoint);
        bot.Step(2);
        bool valid=bot.Observe(bot.pixels)=="street";
        bot.Save("start");
        int originX=bot.x,originY=bot.y,targets=bot.windows;
        string frame=Path.GetFileNameWithoutExtension(checkpoint).Replace("window-","");
        string csv=Path.Combine(Path.GetDirectoryName(checkpoint),"play.csv");
        var initialMotion=new StreetMotion();
        long at;
        var history=new StreetMotion();
        if(long.TryParse(frame,out at) && File.Exists(csv))foreach(string line in File.ReadLines(csv)){
            if(line.StartsWith("frame,"))continue;
            string[] values=line.Split(',');
            if(values.Length<5)continue;
            history.Observe(values[1],int.Parse(values[2]),int.Parse(values[3]),long.Parse(values[0]));
            if(values[0]!=frame || values[1]!="street")continue;
            initialMotion=history;
            valid=true;
            originX=int.Parse(values[2]);originY=int.Parse(values[3]);targets=int.Parse(values[4]);
            break;
        }
        if(!valid)throw new InvalidDataException("Expected street");
        var examples=jumps;
        var model=neural;
        WindowNet secondModel=null;
        if(Challenger!=null){secondModel=new WindowNet();secondModel.Load(Challenger);}
        var rng=new Random(seed);
        int best=0;
        using(var log=new StreamWriter(Path.Combine(folder,"windows.csv"))){
            log.WriteLine("trial,x,y,windows,action,duration,second,win,frames,scene");
            log.AutoFlush=true;
            for(int trial=0;rounds==0 || trial<rounds;trial++){
                if(File.Exists(Path.Combine(root,"STOP")))break;
                int first=trial%9,duration=trial<9?24:rng.Next(1,11)*6;
                int next=trial<9?first:rng.Next(9);
                Core.RestoreDecision();
                int inside=0,t=0,menu=0;
                jumpUntil=descendUntil=0;
                x=originX;y=originY;windows=targets;
                streetMotion=initialMotion;
                int label=trial;
                if(secondModel!=null){
                    // Reverse the running order on alternate pairs, retaining even/odd labels.
                    if(trial/2%2==1 && (rounds==0 || trial%2==1 || trial+1<rounds))label=trial^1;
                    neural=label%2==1?secondModel:model;
                }
                else if(model!=null)neural=trial%2==1?model:null;
                else if(examples!=null)jumps=trial%2==1?examples:null;
                string scene="";
                for(;t<210;){
                    int[] cmd=examples==null?directions[t<duration?first:next]:null;
                    if(examples!=null){
                        cmd=AimAtWindow(originX<320?Right:Left);
                        if(t==0){
                            first=Array.FindIndex(directions,k=>string.Join("+",k)==string.Join("+",cmd));
                            duration=0;next=-1;
                        }
                    }
                    bot.Step(6,cmd);t+=6;
                    scene=bot.Observe(bot.pixels);
                    streetMotion.Observe(scene,x,y,at+t);
                    inside=IsRoom(scene)?inside+1:0;
                    menu=scene=="title"?menu+1:0;
                if(scene=="dogs" && inside>=4 && !File.Exists(Path.Combine(folder,"dogs.gz"))){
                    bot.Save("dogs");
                    Core.SavePractice(Path.Combine(folder,"dogs.gz"));
                }
                if(inside>=4 || (scene=="street" && bot.y>285) || menu>=4)break;
                }
                int win=inside>=4?1:0;
                log.WriteLine(string.Join(",",label,originX,originY,targets,first,duration,next,win,t,scene));
                if(win==1 && (best==0 || t<best)){
                    bot.Save("success");best=t;
                    File.WriteAllText(Path.Combine(folder,"best.txt"),first+","+duration+","+next+Environment.NewLine);
                }
            }
        }
        jumps=examples;neural=model;
    }
}
