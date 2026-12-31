using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;

// Pairwise logistic ranking. Each junction has unit weight even with four exits.
public static class ChoiceStudy {
    sealed class Sample {
        public int Move,Green;
        public bool Lost,Played;
        public double[] X=new double[16];
        public double Initial;
        public double Score(double[] weights){
            double s=Initial;
            for(int j=0;j<weights.Length;j++)s+=weights[j]*X[j];
            return s;
        }
    }
    static List<List<Sample>> Read(string prefix,int first,int last,RiskNet model,bool allActions,bool motion=false){
        var groups=new List<List<Sample>>();
        for(int batch=first;batch<=last;batch++){
            string[] lines=File.ReadAllLines(Path.Combine(prefix+batch,"probes.csv"));
            if(lines.Length==0 || !lines[0].StartsWith("level,turn,node,choice,dir,expected,first,"))throw new FormatException("Invalid probe file");
            var byTurn=new Dictionary<int,List<Sample>>();
            string[] context=motion?File.ReadAllLines(Path.Combine(prefix+batch,"motion.csv")):null;
            if(motion && context.Length!=lines.Length)throw new FormatException("Incomplete motion log");
            for(int index=1;index<lines.Length;index++){
                string line=lines[index];
                if(line==lines[0])continue;
                string[] cells=line.Split(',');
                if(cells.Length!=26)throw new FormatException("Truncated action");
                int turn=int.Parse(cells[1]);
                if(!byTurn.ContainsKey(turn))byTurn.Add(turn,new List<Sample>());
                // The input may be too late to steer, especially during the death animation.
                if(!allActions && cells[5]!=cells[6])continue;
                var row=new Sample{Move=int.Parse(cells[4]),Green=int.Parse(cells[7]),Lost=cells[8]=="loss",Played=cells[3]==cells[4]};
                for(int j=0;j<16;j++)row.X[j]=double.Parse(cells[10+j],CultureInfo.InvariantCulture);
                double p=model.Predict(row.X);
                row.Initial=Math.Log(Math.Max(1e-10,p)/Math.Max(1e-10,1-p));
                if(motion){
                    string[] m=context[index].Split(',');
                    if(m.Length!=11 || m[0]!=cells[0] || m[1]!=cells[1] || m[2]!=cells[2] || m[3]!=cells[4])
                        throw new FormatException("Motion log and probe differ");
                    Array.Resize(ref row.X,22);
                    for(int j=0;j<4;j++)row.X[16+j]=int.Parse(m[j+7]);
                    int entry=int.Parse(m[4]),node=int.Parse(m[2]);
                    row.X[20]=entry>=0 && entry==node+Board.Step[row.Move]?1:0;
                    row.X[21]=entry>=0 && entry==node-Board.Step[row.Move]?1:0;
                }
                byTurn[turn].Add(row);
            }
            foreach(var group in byTurn.Values)if(group.Count>=2 && group.Exists(x=>x.Played))groups.Add(group);
        }
        return groups;
    }
    static double[] Fit(List<List<Sample>> groups){
        int width=groups.Count==0?16:groups[0][0].X.Length;
        var weights=new double[width];
        var gradient=new double[width];
        for(int epoch=0;epoch<160;epoch++){
            Array.Clear(gradient,0,gradient.Length);
            int useful=0;
            foreach(var group in groups){
                int losses=group.FindAll(x=>x.Lost).Count;
                int pairs=losses*(group.Count-losses);
                if(pairs==0)continue;
                useful++;
                foreach(var loss in group)if(loss.Lost)foreach(var safe in group)if(!safe.Lost){
                    double delta=1/(1+Math.Exp(loss.Score(weights)-safe.Score(weights)))/pairs;
                    for(int j=0;j<weights.Length;j++)gradient[j]+=delta*(loss.X[j]-safe.X[j]);
                }
            }
            if(useful==0)throw new InvalidOperationException("No contrasting outcomes");
            for(int j=0;j<weights.Length;j++)weights[j]+=0.5*(gradient[j]-0.5*weights[j])/useful;
        }
        return weights;
    }
    static void Evaluate(StreamWriter log,string split,List<List<Sample>> groups,double[] weights){
        if(groups.Count==0)throw new InvalidOperationException("No valid junctions in "+split);
        foreach(var name in new[]{"planner","network","ranked"}){
            int losses=0,green=0,changed=0,total=0,useful=0,pairs=0;
            double correct=0;
            foreach(var group in groups){
                var selected=group.Find(x=>x.Played);
                int lost=group.FindAll(x=>x.Lost).Count;
                total+=group.Count;
                if(lost>0 && lost<group.Count)useful++;
                if(name!="planner"){
                    var coef=name=="network"?new double[0]:weights;
                    foreach(var x in group)if(x.Score(coef)<selected.Score(coef))selected=x;
                    foreach(var bad in group)if(bad.Lost)foreach(var safe in group)if(!safe.Lost){
                        double gap=bad.Score(coef)-safe.Score(coef);
                        correct+=gap>0?1:gap==0?0.5:0;
                        pairs++;
                    }
                }
                if(!selected.Played)changed++;
                if(selected.Lost)losses++;
                green+=selected.Green;
            }
            log.WriteLine(string.Join(",",split,name,groups.Count,total,useful,changed,losses,green,pairs,
                pairs==0?"":(correct/pairs).ToString("F4",CultureInfo.InvariantCulture)));
        }
    }
    public static void Train(string prefix,int first,int split,int last,string source,string folder){
        Train(prefix,first,split,last,source,folder,false);
    }
    public static void Train(string prefix,int first,int split,int last,string source,string folder,bool allActions){
        Train(prefix,first,split,last,source,folder,allActions,false);
    }
    public static void Train(string prefix,int first,int split,int last,string source,string folder,bool allActions,bool motion){
        var model=RiskNet.Load(source);
        var train=Read(prefix,first,split,model,allActions,motion);
        var test=Read(prefix,split+1,last,model,allActions,motion);
        var weights=Fit(train);
        File.WriteAllLines(Path.Combine(folder,motion?"motion.txt":"ranked.txt"),Array.ConvertAll(weights,x=>x.ToString("R",CultureInfo.InvariantCulture)));
        using(var log=new StreamWriter(Path.Combine(folder,"metrics.csv"))){
            log.WriteLine("split,policy,junctions,actions,contrasts,changed,losses,green,pairs,concordance");
            Evaluate(log,"train",train,weights);
            Evaluate(log,"test",test,weights);
        }
    }
}
