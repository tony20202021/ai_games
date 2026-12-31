using System;
using System.IO;
using System.Globalization;
public partial class Cat {
    public static bool OnlineWindows;
    public static int OnlineSeed;
    Random experiment;
    long trialStart,learningOrigin;
    int trialX,trialY,trialDx,trialDy,trialKey=-1,insideCount;
    bool exploratory;
    StreetMotion trialMotion;
    string trialsPath;
    void BeginLearning(){
        learningOrigin=Core.Frames;
        experiment=new Random(OnlineSeed);
        trialsPath=Path.Combine(folder,"online.csv");
        File.WriteAllText(trialsPath,"frame,x,y,dx,dy,action,explore,duration,win,before,after,scene"+Environment.NewLine);
        neural.Save(Path.Combine(folder,"initial.net"));
    }
    int BeginWindowTrial(int dx,int dy,int choice){
        if(trialKey>=0)return choice;
        trialStart=Core.Frames;
        trialMotion=streetMotion;
        trialX=x;trialY=y;trialDx=dx;trialDy=dy;
        insideCount=0;
        exploratory=experiment.NextDouble()<.2;
        trialKey=exploratory?experiment.Next(9):choice;
        return trialKey;
    }
    void LearnOutcome(string scene){
        if(trialKey<0)return;
        long duration=Core.Frames-trialStart;
        insideCount=IsRoom(scene)?insideCount+1:0;
        bool win=insideCount>=4;
        if(!win && duration<210 && scene!="title" && !(scene=="street" && y>285))return;
        double before;
        double after=neural.Reinforce(trialX,trialY,trialDx,trialDy,trialKey,win,trialMotion,out before);
        File.AppendAllText(trialsPath,string.Join(",",trialStart-learningOrigin,trialX,trialY,trialDx,trialDy,trialKey,
            exploratory?1:0,duration,win?1:0,before.ToString("F6",CultureInfo.InvariantCulture),
            after.ToString("F6",CultureInfo.InvariantCulture),scene)+Environment.NewLine);
        string current=Path.Combine(folder,"online.net"),temp=current+".tmp";
        neural.Save(temp);
        if(File.Exists(current))File.Replace(temp,current,null);else File.Move(temp,current);
        trialKey=-1;
    }
}
