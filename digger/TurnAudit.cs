using System;
using System.IO;
using System.Globalization;

public partial class Digger {
    // Replay the direction scores from a saved decision. Discard frames
    // whose image cannot reconstruct the original features exactly.
    public static bool ScoreTurn(string folder,string id,Func<int[],double> predict,TextWriter report){
        string[] fields=File.ReadAllLines(Path.Combine(folder,"case.csv"))[1].Split(',');
        var b=ObserveImage(Path.Combine(folder,"fork.png"));
        if(b.x!=int.Parse(fields[2]) || b.y!=int.Parse(fields[3]))return false;
        b.goal=int.Parse(fields[7]);b.moving=int.Parse(fields[8]);
        string[] tracks=File.ReadAllLines(Path.Combine(folder,"tracks.csv"));
        if(tracks.Length!=b.enemies.Count+1)return false;
        for(int i=1;i<tracks.Length;i++){
            int[] p=Array.ConvertAll(tracks[i].Split(','),int.Parse);
            if(b.enemies[i-1]!=p[0]+320*p[1])return false;
            b.velocityX.Add(p[2]);b.velocityY.Add(p[3]);
        }
        int cell=Col(b.x)+15*Row(b.y);
        string[] features=File.ReadAllLines(Path.Combine(folder,"features.csv"));
        string[] forecasts=File.ReadAllLines(Path.Combine(folder,"forecast.csv"));
        bool old=JunctionRisk,motion=MotionRisk;
        var buffer=new StringWriter(CultureInfo.InvariantCulture);
        try{
            MotionRisk=true;
            foreach(bool adjust in new[]{false,true}){
                JunctionRisk=adjust;
                for(int d=0;d<4;d++){
                    int[] inputs=b.RiskInput(cell,d);
                    if(!adjust){
                        var raw=features[1+d].Split(',');
                        var travel=forecasts[1+d].Split(',');
                        for(int j=0;j<18;j++)
                            if(inputs[j]!=int.Parse(j<16?raw[j+1]:travel[j-15]))return false;
                    }
                    buffer.WriteLine(string.Join(",",id,adjust?1:0,"RULD"[d],cell,b.TurnCell(cell,d),
                        inputs[16],inputs[17],predict(inputs).ToString("F5",CultureInfo.InvariantCulture)));
                }
            }
        }finally{JunctionRisk=old;MotionRisk=motion;}
        report.Write(buffer.ToString());
        return true;
    }
}
