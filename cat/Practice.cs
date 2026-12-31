using System;
using System.IO;
public partial class Cat {
    const int Down=274;
    static readonly int[][] directions={
        new int[0],new[]{Up},new[]{Down},new[]{Left},new[]{Right},
        new[]{Left,Up},new[]{Right,Up},new[]{Left,Down},new[]{Right,Down}
    };
    public static void Practice(string local,string folder,string checkpoint){
        var bot=new Cat{folder=folder};
        Core.Start(local,"CAT.EXE",3000);
        try{
            bot.Step(300);
            Core.LoadPractice(checkpoint);
            bot.Step(2);
            bot.Save("start");
            Core.CaptureDecision();
            for(int i=0;i<directions.Length;i++){
                Core.RestoreDecision();
                bot.Step(24,directions[i]);bot.Save(i+"-24");
                bot.Step(36,directions[i]);bot.Save(i+"-60");
                bot.Step(60,directions[i]);bot.Save(i+"-120");
            }
        }finally{Core.Close();}
    }
}
