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
    public static string Locate(string file){
        var b=new Digger();
        using(var image=new System.Drawing.Bitmap(file)){
            for(int j=0;j<200;j++)for(int i=0;i<320;i++)b.pixels[j*1280+i*2]=image.GetPixel(i,j).ToArgb();
        }
        b.Read();
        return string.Join(",",b.x,b.y,b.BonusVisible());
    }
    public static int ReadScore(string file){
        var b=new Digger();
        using(var image=new System.Drawing.Bitmap(file)){
            for(int j=0;j<24;j+=2)for(int i=0;i<144;i+=2)
                b.pixels[j*640+i]=image.GetPixel(i,j).ToArgb();
        }
        b.Read();
        return b.Points();
    }
    static void CheckScore(){
        var bot=new Digger();
        Check(bot.Points()==-1,"no HUD");
        int[] area={78,31,73,70,52,73,83,43,73,69};
        int[] top={8,2,8,6,2,7,8,8,5,8};
        for(int i=0;i<10;i++)Check(Digit(area[i],top[i])==i,"digit "+i);
        int[] digits={0,3,3,2,5};
        for(int i=0;i<digits.Length;i++){
            int d=digits[i],offset=(i+1)*12;
            for(int j=0;j<top[d];j++)bot.map[offset+j]=2;
            for(int j=0;j<area[d]-top[d];j++)bot.map[offset+320*(1+j/10)+j%10]=2;
        }
        Check(bot.Points()==3325,"HUD composition");
        bot.map[12]=0;
        Check(bot.Points()==-1,"incomplete redraw");
    }
    public static void Checks(string root){
        CheckScore();
        var menu=new Digger();
        menu.Box(80,40,130,9,0xff5555);
        menu.Box(105,70,100,9,0xffff55);
        menu.Box(120,90,80,9,0xffff55);
        menu.Read();
        Check(menu.Screen()=="initials" && menu.MenuKey("initials",0)==98 &&
            menu.MenuKey("initials",12)==111 && menu.MenuKey("initials",24)==116,"initials BOT");
        menu.Box(0,20,60,85,0xff5555);menu.Read();
        Check(menu.Screen()=="","partially drawn level is not initials");
        menu.Box(0,18,320,2,0xff5555);menu.Box(0,179,320,2,0xff5555);
        menu.Box(100,0,120,6,0xffff55);menu.Read();
        Check(menu.Screen()=="title" && menu.MenuKey("title",0)==32,"start next game");
        Console.WriteLine("Initials and restart passed");
        var mem=new RouteMemory();
        mem.Observe(0,142,5,0);
        mem.Observe(180,127,5,0);
        mem.target=42;
        Check(!mem.Observe(540,112,5,12) && mem.penalties==0,"disappearance away from start");
        Check(!mem.Observe(570,142,5,2) && mem.penalties==0,"return without disappearance");
        Check(mem.Observe(600,142,5,45) && mem.failed[42]>0 && mem.avoid[127]>0,"failed route");
        var agent=new Digger{memory=mem,w=new[]{60,4,178,8,24,80,244,360}};
        agent.gems[42]=agent.gems[17]=true;
        Check(agent.Target(142)==17,"choose other target");
        agent.gems[17]=false;
        Check(agent.Target(142)==42,"keep the last reachable gem");
        mem.Observe(690,127,4,0);
        Check(mem.failed[42]==0 && mem.avoid[127]==0,"clear penalties on progress");
        mem.target=17;
        Check(mem.Observe(810,142,4,45) && mem.failed[17]==0,"no penalty after progress");
        Console.WriteLine("Route memory passed");
        var turn=new Digger{x=87,y=25,goal=18,moving=2};
        turn.gems[18]=true;
        Check(turn.EnterGem(3)==3,"hold down before crossing x=80");
        turn.x=79;Check(turn.EnterGem(3)==-1,"do not turn too late");
        turn.x=87;turn.enemies.Add(25*320+100);
        Check(turn.EnterGem(3)==-1,"avoid turning into a threat");
        var escape=new Digger{x=107,y=43,moving=2,heading=3};
        escape.bags[4]=true;
        Check(escape.LeaveShaft(19,138)==2,"escape to left before descending");
        escape.bags[4]=false;escape.x=97;
        Check(escape.LeaveShaft(19,144)==2,"leave falling column");
        escape.x=82;
        Check(escape.LeaveShaft(18,156)==-1,"release after leaving shaft");
        Console.WriteLine("Early turn and falling bag cases passed");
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
        AimLast=true;b.remaining=1;b.moving=3;
        Check(b.Tactics(65,0,true,out fire)==0 && !fire,"wait for physical turn");
        b.moving=0;Check(b.Tactics(65,0,true,out fire)==0 && fire,"fire after physical turn");
        AimLast=false;
        b.Strategy(65,3,false);Check(b.plan.aim==Aim.Escape,"cooldown escape");
        board[66]='#';Case(board,Aim.Escape,model);
        board[67]='.';board[66]='G';b=Case(board,Aim.Emerald,model);
        Check(b.Tactics(65,0,true,out fire)==0 && !fire,"collect gem");
        b.Strategy(65,3,true);Check(b.reason=="keep","persistence");
        b.bags[50]=true;
        int k=(25+18*3)*320+120;
        for(int i=-6;i<=6;i++){b.map[k+i]=0;b.map[k+i-320]=0;b.map[k+i+320]=0;}
        Check(b.CheckDescent(65,6,3)==3,"ignore unconfirmed bag");
        for(int i=-6;i<=6;i++)b.map[k+i+320]=3;
        Check(b.CheckDescent(65,6,0)==0,"keep lateral movement");
        FallingPath=true;
        b.tunnel[80]=true;b.tunnel[95]=false;
        b.NoteBag(65,6);b.bags[50]=false;b.NoteBag(66,30);
        Check(b.FallCost(65)>0 && b.FallCost(80)>0 && b.FallCost(95)==0,"remember falling column to ledge");
        b.NoteBag(66,54);
        Check(b.FallCost(65)==0,"forget cleared column");
        FallingPath=false;b.bags[50]=true;
        int side=b.CheckDescent(65,6,3);
        Check(side==0 || side==2,"leave confirmed bag before descent");
        b.bags[50]=false;
        Check(b.CheckDescent(65,9,3)==side,"hold exit while bag falls");
        b.plan.aim=Aim.Mine;
        Check(b.CheckDescent(65,12,3)==3,"protect intentional undercut");
        b.plan.aim=Aim.Emerald;
        Check(b.CheckDescent(65,30,3)==3,"release after crossing");
        b.adviceDir=2;b.adviceUntil=42;b.adviceX=b.x;b.adviceY=b.y;b.reason="keep";
        HoldAdvice=true;
        Check(b.Advise(65,33,3,false)==2,"hold advice through crossing");
        Check(b.Advise(65,36,3,true)==3,"fire interrupts held advice");
        Check(b.Advise(65,39,3,false)==3,"do not resume cancelled advice");
        HoldAdvice=false;
        var finish=new Digger{w=new[]{60,4,50,8,24,121,75},x=160,y=187,remaining=1};
        finish.gems[29]=true;
        finish.Strategy(142,0,true);
        FinishColumn=14;
        Check(finish.Tactics(142,0,true,out fire)==0 && finish.reason=="finish_lane","reach right column");
        finish.x=300;
        Check(finish.Tactics(149,3,true,out fire)==1,"climb right column");
        FinishColumn=-1;
        finish.x=220;finish.y=43;finish.remaining=9;
        EarlyCorner=true;
        finish.Strategy(25,6,true);
        Check(finish.plan.target==29,"open approach to entrance");
        finish.plan=new Plan();finish.enemies.Add(43*320+300);
        finish.Strategy(25,9,true);
        Check(finish.reason!="clear_corner","no priority when corner occupied");
        EarlyCorner=false;
        var route=new Digger{x=160,y=187,remaining=1};
        route.gems[28]=true;
        LoadRoutes(Path.Combine(root,"results","finish6.route"));
        route.ArmFinish(30);
        Check(route.routeStarted==30 && route.FinishRoute(true,out fire)==0 && !fire,"route at spawn");
        route.x=298;route.y=180;route.heading=route.moving=1;route.enemies.Add(120*320+299);
        Check(route.FinishRoute(true,out fire)==1 && fire,"route opening shot");
        route.y=134;
        Check(route.FinishRoute(false,out fire)==2 && !fire,"route bend");
        route.x=281;Check(route.FinishRoute(false,out fire)==1,"resume climb");
        route.x=160;route.y=187;
        route.ArmFinish(400);route.ArmFinish(800);
        Check(route.routeStarted<0,"stop repeating failed route");
        route.gems[25]=true;route.remaining=2;
        route.ArmFinish(1000);
        Check(route.routeStarted<0,"single target mode skips two gems");
        var pair=new Digger{x=160,y=187,remaining=2};
        pair.gems[25]=pair.gems[28]=true;
        FinishFew=true;pair.ArmFinish(1000);
        Check(pair.routeStarted==1000 && FinishTarget==28,"select known second gem");
        pair.x=80;pair.ArmFinish(1300);
        Check(pair.routeStarted<0,"do not start route outside home");
        FinishFew=false;FinishCluster=true;
        pair.x=160;pair.gems[43]=true;pair.remaining=3;
        pair.ArmFinish(1800);
        Check(pair.routeStarted==1800 && FinishTarget==28,"route through cluster");
        pair.ArmFinish(2200);
        Check(pair.routeStarted<0,"attempt limit holds across cluster sizes");
        FinishCluster=false;
        LoadRoutes(Path.Combine(root,"results","dual6.route"));
        var retry=new Digger{x=160,y=187,remaining=1};
        retry.gems[28]=true;
        retry.ArmFinish(0);Check(retry.routeColumn==13,"first approach");
        retry.ArmFinish(300);Check(retry.routeColumn==12,"try another approach");
        retry.ArmFinish(600);Check(retry.routeStarted<0,"return to ordinary control");
        AvoidRepeat=true;
        var earlyFail=new Digger{x=160,y=187,remaining=1};
        earlyFail.gems[28]=true;
        earlyFail.ArmFinish(0);earlyFail.leg=1;earlyFail.ArmFinish(300);
        Check(earlyFail.routeStarted<0,"skip repeated entry after early death");
        var lateFail=new Digger{x=160,y=187,remaining=1};
        lateFail.gems[28]=true;
        lateFail.ArmFinish(0);lateFail.leg=2;lateFail.ArmFinish(300);
        Check(lateFail.routeStarted==300,"allow changed approach after bend");
        AvoidRepeat=false;
        LoadRoutes(Path.Combine(root,"results","sweep27.route"));
        retry.gems[28]=false;retry.gems[27]=true;
        retry.ArmFinish(900);Check(retry.FinishRoute(true,out fire)==1,"start in center");
        retry.y=151;Check(retry.FinishRoute(true,out fire)==0,"turn right on sweep");
        finishRoutes.Clear();FinishTarget=29;
        var layout=new Digger();
        RouteRows=new[]{0,6,6,6,6,6,6,6,10,0};
        for(int j=0;j<10;j++)for(int i=0;i<RouteRows[j];i++)layout.gems[j*15+i]=true;
        Check(layout.MatchRouteBoard(),"matching row counts");
        layout.gems[15]=false;layout.gems[0]=true;
        Check(!layout.MatchRouteBoard(),"same total on a different board");
        RouteRows=null;
        var vision=new Digger();
        for(int j=18;j<=25;j++)for(int i=296;i<301;i++)vision.map[j*320+i]=2;
        for(int j=27;j<=31;j++)for(int i=294;i<304;i++)vision.map[j*320+i]=1;
        Check(vision.BonusVisible(),"bonus with green stem");
        for(int j=18;j<=25;j++)for(int i=296;i<301;i++)vision.map[j*320+i]=0;
        Check(!vision.BonusVisible(),"red alone is not the bonus");
        Console.WriteLine("Digger goals, tactics, interruptions and persistence passed");
    }
}
