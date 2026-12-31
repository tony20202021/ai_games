using System;
using System.IO;
public partial class Digger {
    static void Check(bool ok,string name){
        if(!ok)throw new Exception(name);
    }
    static Digger Case(char[] cells,Aim expected,string model){
        var b=new Digger{w=new[]{60,4,50,8,24,121,75}};
        b.LoadModel(model);
        b.Render(cells,new Random(12));b.Read();
        int here=Col(b.x)+Row(b.y)*15;
        Check(here==65,"player");
        b.Strategy(here,0,true);
        Check(b.plan.aim==expected,"Expected "+expected+" got "+b.plan.aim);
        return b;
    }
    public static void Checks(string root){
        string model=Path.Combine(root,"results","scenes.net");
        char[] board=Parse(Path.Combine(root,"trap.txt"));
        bool fire;
        var b=Case(board,Aim.Trap,model);
        Check(b.Tactics(65,0,true,out fire)==0 && !fire && b.goal==51,"trap entry");
        b.x=140;b.y=97;
        b.Strategy(66,6,true);
        Check(b.Tactics(66,6,true,out fire)==0 && b.plan.phase==Phase.Clear,"leave danger");
        b.x=160;
        b.Strategy(67,12,true);b.Tactics(67,12,true,out fire);
        Check(b.plan.phase==Phase.Wait,"wait for drop");
        b.gold[96]=true;
        b.Strategy(67,15,true);b.Tactics(67,15,true,out fire);
        Check(b.plan.phase==Phase.Wait,"do not collect while guarded");
        b.enemies.Clear();
        b.Strategy(67,18,true);b.Tactics(67,18,true,out fire);
        Check(b.plan.phase==Phase.Recover && b.goal==96,"recover gold");
        board[96]='.';
        Case(board,Aim.Mine,model);
        board[51]='.';board[66]='.';
        board[67]='O';Case(board,Aim.Gold,model);
        board[67]='M';b=Case(board,Aim.Shoot,model);
        Check(b.Tactics(65,0,true,out fire)==0 && fire,"aligned shot");
        b.Strategy(65,3,false);Check(b.plan.aim==Aim.Escape,"cooldown escape");
        board[66]='#';Case(board,Aim.Escape,model);
        board[67]='.';board[66]='G';b=Case(board,Aim.Emerald,model);
        Check(b.Tactics(65,0,true,out fire)==0 && !fire,"collect gem");
        b.Strategy(65,3,true);Check(b.reason=="keep","persistence");
        Console.WriteLine("Digger goals, tactics, interruptions and persistence passed");
    }
}
