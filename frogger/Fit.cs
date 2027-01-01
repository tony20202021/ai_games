using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
public partial class Frog {
    public static void Fit(string[] files,string output,int seed,int epochs){
        var rows=new List<double[]>();
        int wins=0;
        foreach(string path in files){
            foreach(string line in File.ReadLines(path)){
                if(line.StartsWith("visit,"))continue;
                string[] s=line.Split(',');
                if(s.Length!=Width+7)throw new FormatException(path);
                int y=int.Parse(s[6]);
                if(y<0)continue;
                if(y>1)throw new FormatException(path);
                double[] row=new double[Width+1];
                for(int i=0;i<Width;i++)row[i]=double.Parse(s[7+i],CultureInfo.InvariantCulture);
                row[Width]=y;
                wins+=y;
                rows.Add(row);
            }
        }
        if(wins<5 || rows.Count-wins<5)throw new InvalidDataException("Too few successes or failures");
        var random=new Random(seed);
        var weights=new ActionValues(Width,24,1,seed);
        var input=new double[Width];
        for(int epoch=0;epoch<epochs;epoch++){
            for(int j=rows.Count-1;j>0;j--){
                int k=random.Next(j+1);var tmp=rows[j];rows[j]=rows[k];rows[k]=tmp;
            }
            foreach(var r in rows){
                Array.Copy(r,input,Width);
                weights.Predict(input,new double[]{r[Width]},.027/(1+epoch*.09));
            }
        }
        weights.Save(output,Schema);
        Console.WriteLine("observations="+rows.Count+" successes="+wins);
    }
}
