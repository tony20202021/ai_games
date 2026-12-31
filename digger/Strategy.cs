using System;
using System.Collections.Generic;

// Strategy is persistent. Tactics returns one movement and an optional fire request.
public partial class Digger {
    enum Aim { None, Emerald, Escape, Shoot, Trap, Mine, Gold, Explore }
    enum Phase { Travel, Undercut, Clear, Wait, Recover, Align, Trigger }
    sealed class Plan {
        public Aim aim;
        public Phase phase;
        public int target=-1,via=-1,exit=-1,started,until;
    }
    Plan plan=new Plan();
    string reason="start";
    bool layered;
    int ignoreBag=-1,retryAfter;
    readonly bool[] tunnel=new bool[150],gold=new bool[150];
    int EnemyCell(int e){return Col(e%320)+Row(e/320)*15;}
    int Nearest(int here){
        int near=-1;
        foreach(int e in enemies){
            int id=EnemyCell(e);
            if(near<0 || Dist(here,id)<Dist(here,near))near=id;
        }
        return near;
    }
    bool ClearShot(int here,int enemy){
        if(enemy<0 || here==enemy || (here%15!=enemy%15 && here/15!=enemy/15))return false;
        int offset=here/15==enemy/15?Math.Sign(enemy-here):15*Math.Sign(enemy-here);
        for(int p=here+offset;p!=enemy;p+=offset)if(!tunnel[p] || bags[p])return false;
        return true;
    }
    void Select(Aim aim,int id,int now,string why,int timeout){
        plan=new Plan{aim=aim,target=id,started=now,until=now+timeout,
            phase=aim==Aim.Shoot?Phase.Align:Phase.Travel};
        reason=why;
    }
    int SafeCell(int here){
        int best=-1,score=int.MinValue;
        for(int i=0;i<150;i++){
            int d=Dist(here,i);
            if(d==0 || d>3 || bags[i] || (i>=15 && bags[i-15]))continue;
            int near=Nearest(i);
            int s=(near<0?0:Dist(i,near)*40)-Danger(i)*5-d*8+(gems[i]?12:0);
            if(s>score){best=i;score=s;}
        }
        return best<0?here:best;
    }
    bool DropPlan(int here,int now,bool trap){
        // A side approach, an intact supporting tile, a shaft below, and a free exit are required.
        for(int bag=0;bag<120;bag++){
            if(!bags[bag] || (bag==ignoreBag && now<retryAfter))continue;
            int via=bag+15;
            if(tunnel[via] || !tunnel[via+15] || here/15!=via/15 || Dist(here,via)!=1)continue;
            int exit=Next(via,here<via?0:2);
            if(exit<0 || bags[exit] || Danger(exit)>16 || bags[exit-15])continue;
            bool victim=false;
            for(int c=via+15;c<150 && tunnel[c];c+=15)
                foreach(int e in enemies)if(EnemyCell(e)==c)victim=true;
            if(victim!=trap)continue;
            Select(trap?Aim.Trap:Aim.Mine,bag,now,trap?"enemy_below":"open_shaft",150);
            plan.via=via;plan.exit=exit;plan.phase=Phase.Undercut;
            ignoreBag=bag;retryAfter=now+240;return true;
        }
        return false;
    }
    int FindGold(int here,int radius){
        int result=-1;
        for(int i=0;i<150;i++)if(gold[i] && Dist(i,here)<=radius && Danger(i)<28 &&
            (result<0 || Dist(i,here)<Dist(result,here)))result=i;
        return result;
    }
    void Strategy(int here,int now,bool ready){
        reason="keep";
        int enemy=Nearest(here);
        int distance=enemy<0?100:Dist(here,enemy);
        bool drop=plan.aim==Aim.Trap || plan.aim==Aim.Mine;
        if(drop && now<plan.until && (plan.phase==Phase.Clear || here==plan.via))return;
        if(ready && enemy>=0 && distance<=4 && ClearShot(here,enemy)){
            if(plan.aim!=Aim.Shoot || plan.target!=enemy || now>=plan.until)
                Select(Aim.Shoot,enemy,now,"clear_shot",15);
            return;
        }
        if(distance<=2){
            if(plan.aim!=Aim.Escape || here==plan.target || now>=plan.until || Danger(plan.target)>16)
                Select(Aim.Escape,SafeCell(here),now,"threat",45);
            return;
        }
        if(drop && now<plan.until && plan.phase!=Phase.Recover)return;
        if(plan.aim==Aim.Gold && gold[plan.target] && now<plan.until && !At(plan.target))return;
        if(DropPlan(here,now,true))return;
        int item=FindGold(here,4);
        if(item>=0 && !At(item)){Select(Aim.Gold,item,now,"gold_visible",90);return;}
        if(plan.aim==Aim.Escape && now<plan.started+9 && here!=plan.target)return;
        if(DropPlan(here,now,false))return;
        if(plan.aim==Aim.Emerald && now<plan.until && gems[plan.target] && Danger(plan.target)<32 && blocked<6)return;
        string why=plan.aim==Aim.None?"start":now>=plan.until?"timeout":blocked>=6?"blocked":
            plan.aim==Aim.Emerald && !gems[plan.target]?"gem_gone":"replan";
        int target=Target(here);
        if(target>=0)Select(Aim.Emerald,target,now,why,110);
        else Select(Aim.Explore,SafeCell(here),now,"no_target",36);
    }
    bool At(int cell){
        return Math.Abs(x-20-cell%15*20)<=5 && Math.Abs(y-25-cell/15*18)<=5;
    }
    int PathStep(int here,int target){
        if(here==target)return heading;
        var cost=new int[150];var first=new int[150];var done=new bool[150];
        for(int i=0;i<150;i++)cost[i]=100000;
        cost[here]=0;
        for(int step=0;step<150;step++){
            int a=-1;
            for(int i=0;i<150;i++)if(!done[i] && cost[i]<100000 && (a<0 || cost[i]<cost[a]))a=i;
            if(a<0)break;
            if(a==target)return first[a];
            done[a]=true;
            for(int d=0;d<4;d++){
                int b=Next(a,d);
                if(b<0 || bags[b] || done[b])continue;
                int v=cost[a]+20+Danger(b)*w[3]/4+(b>=15 && bags[b-15]?w[6]:0)
                    +(gems[b]?0:3)+(a==here && d!=heading?w[4]/8:0)+(blocked>=5 && a==here && d==heading?140:0);
                if(v<cost[b]){cost[b]=v;first[b]=a==here?d:first[a];}
            }
        }
        return Rule(here);
    }
    int Tactics(int here,int now,bool aligned,out bool fire){
        fire=false;goal=plan.target;
        if(plan.aim==Aim.Shoot){
            int dir=goal/15==here/15?(goal>here?0:2):(goal>here?3:1);
            if(dir==heading && CanShoot() && ClearShot(here,goal)){
                fire=true;plan.phase=Phase.Trigger;return dir;
            }
            return aligned || dir%2==heading%2?dir:heading;
        }
        if(plan.aim==Aim.Mine || plan.aim==Aim.Trap){
            int dir=plan.exit>plan.via?0:2;
            if(plan.phase==Phase.Undercut && (here==plan.via || !bags[goal]))plan.phase=Phase.Clear;
            if(plan.phase==Phase.Clear && here==plan.exit && At(here))plan.phase=Phase.Wait;
            if(plan.phase==Phase.Wait){
                int loot=FindGold(here,7);
                if(loot>=0 && loot%15==goal%15 && loot>goal){
                    plan.phase=Phase.Recover;plan.target=goal=loot;
                }else return (here==plan.exit && Next(here,1)>=0 && !bags[Next(here,1)])?1:heading;
            }
            if(plan.phase!=Phase.Recover)return dir;
        }
        if(!aligned && blocked<4)return heading;
        if(brain!=null && plan.aim==Aim.Emerald && blocked<4)return Predict(here);
        return PathStep(here,goal);
    }
}
