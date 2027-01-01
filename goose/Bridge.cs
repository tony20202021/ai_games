using System;
using System.IO;
public static partial class Goose {
    public static bool Bridge;
    // Search from the same observation before yellow. Only continuous runs count for promotion.
    static void TryBridge(string dir,int prev,int held,Resources current){
        Core.CaptureDecision();
        int[] initial=(int[])frame.Clone();
        var rng=new Random(115);
        using(var file=new StreamWriter(Path.Combine(dir,"bridge.csv"))){
            file.WriteLine("trial,turn,left,change,right,return,boost,last,mask,tube,shield");
            for(int i=0;i<130;i++){
                Core.RestoreDecision();Array.Copy(initial,frame,frame.Length);
                var controller=current.Fork();
                int a=3*rng.Next(293,311),left=96+16*rng.Next(0,29),b=3*rng.Next(311,328),right=96+16*rng.Next(0,29),c=3*rng.Next(333,356);
                int boost=i%3==0?0:3*rng.Next(9,43);
                int steer=held,last=prev,tube=0,gap=0,mask=0,shield=0,t=840;
                for(;t<1350;t+=3){
                    if(t>840){Core.Tick(3);Core.Copy(frame);}
                    if(t%12==0){
                        if(Lives()<3)break;
                        mask=Collected();shield=Count(130,386,108,12,0x5555ff);
                    }
                    if(boost>0 && (t==a || t==a+boost))Core.Press(273,t==a);
                    tube=Grid(tube,ref gap);
                    if(tube>45)break;
                    int x=Ship(last),v=x<0?0:Math.Max(-18,Math.Min(18,x-last));
                    if(x>=0)last=x;
                    int goal=t<a?440:t<b?left:t<c?right:320,key=0;
                    controller.Update(t,x,v,tube,mask,ref goal,ref key,2);
                    if(tube==0){
                        goal=t<a?440:t<b?left:t<c?right:320;
                        key=x<0 || Math.Abs(x+3*v-goal)<14?0:(x+3*v>goal?276:275);
                    }
                    if(steer!=key){
                        if(steer!=0)Core.Press(steer,false);
                        if(key!=0)Core.Press(key,true);
                        steer=key;
                    }
                }
                file.WriteLine(string.Join(",",i,a,left,b,right,c,boost,t,mask,tube,shield));file.Flush();
                if(tube>45 && mask==1)Core.Save(Path.Combine(dir,"hit"+i+".png"));
            }
        }
    }
}
