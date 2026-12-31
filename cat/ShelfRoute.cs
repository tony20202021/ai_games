using System;
using System.IO;
using System.Collections.Generic;

public partial class Cat {
    public static string RoutesFile;
    int[][] routeSteps;
    int routeUntil,routeChoice;

    static int EncodeAction(string keys){
        bool alt=false;
        if(keys=="308"){alt=true;keys="";}
        else if(keys.EndsWith("+308")){alt=true;keys=keys.Substring(0,keys.Length-4);}
        for(int i=0;i<directions.Length;i++)
            if(string.Join("+",directions[i])==keys)return i+(alt?9:0);
        throw new InvalidDataException("Unknown command "+keys);
    }
    static int[] DecodeAction(int key){
        int[] normal=directions[key%9];
        if(key<9)return normal;
        int[] result=new int[normal.Length+1];
        normal.CopyTo(result,0);result[normal.Length]=Alt;
        return result;
    }
    class RoutePoint {
        public int t,x,y,spider,key,win,missing;
    }
    static int PositionValue(RoutePoint p){
        if(p.x<335)return p.x/4;
        return 84+Math.Max(0,360-p.y);
    }
    static void ExtractRoutes(List<RoutePoint> path,List<int[]> steps){
        // A decision should still be useful after several subsequent jumps.
        int last=-30;
        for(int i=0;i<path.Count;i++){
            var p=path[i];
            if(p.t-last<18)continue;
            int future=0,hold=6;
            for(int j=i+1;j<path.Count;j++){
                var q=path[j];
                if(q.t>p.t+144)break;
                if(q.t-p.t==hold && q.key==p.key && hold<36)hold+=6;
                future=Math.Max(future,PositionValue(q)-(q.t-p.t)/3);
            }
            int gain=future-PositionValue(p);
            if(p.win==0 && gain<70)continue;
            int value=400*p.win+40*p.missing+Math.Min(200,Math.Max(0,gain));
            steps.Add(new[]{p.x,p.y,p.spider,p.key,hold,value});
            last=p.t;
        }
    }
    public static int FitRoutes(string csv,string path){
        var points=new List<RoutePoint>();
        var steps=new List<int[]>();
        string group=null;
        foreach(string row in File.ReadLines(csv)){
            if(row.StartsWith("round,"))continue;
            var a=row.Split(',');
            if(a.Length!=16)throw new InvalidDataException("Unexpected trajectory format");
            string id=string.Join("/",a,0,3);
            if(group!=id){ExtractRoutes(points,steps);points.Clear();group=id;}
            points.Add(new RoutePoint{t=int.Parse(a[3]),x=int.Parse(a[4]),y=int.Parse(a[5]),spider=int.Parse(a[6]),
                key=EncodeAction(a[7]),win=int.Parse(a[13]),missing=int.Parse(a[14])});
        }
        ExtractRoutes(points,steps);
        if(steps.Count==0)throw new InvalidDataException("No successful movement");
        using(var w=new StreamWriter(path))foreach(var step in steps)w.WriteLine(string.Join(",",step));
        return steps.Count;
    }
    void LoadRoutes(){
        if(RoutesFile==null || routeSteps!=null)return;
        routeSteps=Array.ConvertAll(File.ReadAllLines(RoutesFile),line=>Array.ConvertAll(line.Split(','),int.Parse));
        foreach(var s in routeSteps)if(s.Length!=6 || s[0]<0 || s[0]>639 || s[1]<0 || s[1]>399 ||
            s[2]<-1 || s[2]>639 || s[3]<0 || s[3]>=18 || s[4]<6 || s[4]>36 || s[4]%6!=0 || s[5]<0 || s[5]>720)
            throw new InvalidDataException("Invalid shelf route");
    }
    int[] RouteMove(int t,int[] fallback){
        if(RoutesFile==null)return fallback;
        LoadRoutes();
        if(t<routeUntil)return DecodeAction(routeChoice);
        if(climbX<0)return fallback;
        int[] best=null;
        int min=140;
        foreach(var step in routeSteps){
            int d=Math.Abs(step[0]-climbX)+2*Math.Abs(step[1]-climbY);
            if(d>85)continue;
            if(climbY<240 && SpiderX>=0 && step[2]>=0)
                d+=Math.Min(100,Math.Abs(step[2]-SpiderX)/2);
            int cost=d*3-step[5]/4;
            if(cost<min){min=cost;best=step;}
        }
        if(best==null)return fallback;
        routeUntil=t+best[4];routeChoice=best[3];
        return DecodeAction(routeChoice);
    }
}
