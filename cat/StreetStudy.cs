using System;
using System.IO;
public partial class Cat {
    public static bool AvoidHound;
    long evadeUntil,previousTick;
    int previousHound=-1,escapeKey,wallSide;
    long prepareUntil;
    bool incoming;
    public void ResetEvasion(){
        previousHound=-1;evadeUntil=prepareUntil=0;wallSide=0;
    }
    int[] EvadeIfNeeded(int[] normal,bool street){
        if(!AvoidHound)return normal;
        ReadHound();
        if(Fighting){ResetEvasion();return directions[0];}
        if(Core.Frames<evadeUntil)return directions[escapeKey];
        if(HoundX<0){previousHound=-1;wallSide=0;return normal;}
        int last=previousHound;
        long age=Core.Frames-previousTick;
        previousTick=Core.Frames;previousHound=HoundX;
        if(!street)ReadFloor();
        int cat=street?x:FloorCat;
        int edge=cat<0 || (street && y<350)?0:cat<58?1:cat>582?-1:0;
        if(wallSide==0 && edge!=0 && (HoundX-cat)*edge>0 && Math.Abs(HoundX-cat)<380){
            if(street && (edge>0?HoundX:640-HoundX)<=160){
                escapeKey=edge>0?6:5;
                evadeUntil=Core.Frames+60;previousHound=-1;
                return directions[escapeKey];
            }
            wallSide=edge;prepareUntil=Core.Frames+120;incoming=false;
        }
        if(wallSide!=0){
            int d=wallSide>0?HoundX:640-HoundX;
            int closing=(last-HoundX)*wallSide;
            if(last>=0 && closing>0)incoming=true;
            if(Core.Frames>=prepareUntil || (last>=0 && closing<0))wallSide=0;
            else if(incoming && (!street || prepareUntil-Core.Frames<=102) && d<=(street?192:288)){
                escapeKey=wallSide>0?6:5;
                evadeUntil=Core.Frames+60;previousHound=-1;wallSide=0;
                return directions[escapeKey];
            }else return directions[wallSide>0?3:4];
        }
        if(last<0 || age>18 || last==HoundX)return normal;
        if(cat<0 || (street && y<350))return normal;
        int range=System.Math.Abs(HoundX-cat);
        if(range>(street?176:212) || range>=System.Math.Abs(last-cat))return normal;
        escapeKey=HoundX>cat?6:5;
        evadeUntil=Core.Frames+60;
        previousHound=-1;
        return directions[escapeKey];
    }
    int EscapeTicks(){
        // Hold one uninterrupted key press while preparing at the edge.
        return wallSide!=0 && prepareUntil-Core.Frames==120?18:6;
    }
    public int HoundX;
    public bool Fighting;
    public void ReadHound(){
        int black=0,maxBlack=0,greyWindow=0,most=0;
        var light=new int[20];
        var stripe=new int[32];
        HoundX=-1;
        for(int i=0;i<320;i++){
            int grey=0,dark=0;
            for(int j=352;j<=382;j+=2){
                int c=Color(i*2,j);
                if(c==0xaaaaaa || c==0xaa5500)grey++;
                if(c==0)dark++;
            }
            black+=dark-stripe[i%32];stripe[i%32]=dark;
            maxBlack=Math.Max(maxBlack,black);
            greyWindow+=grey-light[i%20];light[i%20]=grey;
            if(greyWindow>most){most=greyWindow;HoundX=i*2-18;}
        }
        Fighting=maxBlack>=215;
        if(most<150 || Fighting)HoundX=-1;
    }
    public static void SweepEscape(string local,string folder,string file,int rounds){
        var b=new Cat{folder=folder};
        Core.Start(local,"CAT.EXE",3000);
        try{
            b.Step(300);Core.LoadPractice(file);
            using(var log=new StreamWriter(Path.Combine(folder,"delay.csv"))){
                log.WriteLine("trial,delay,key,startX,dog,passed,fight,scene");
                log.AutoFlush=true;
                for(int trial=0;trial<rounds;trial++)for(int k=0;k<12;k++){
                    if(File.Exists(Path.Combine(folder,"STOP")))return;
                    Core.RestoreDecision();b.Step(2);
                    string scene=b.Observe(b.pixels);b.ReadHound();
                    int origin=b.x,dog=b.HoundX;
                    if(scene!="street" || origin<0 || dog<0 || b.Fighting)throw new InvalidDataException("Expected dog approaching the cat");
                    int side=origin<320?1:-1;
                    int delay=Math.Max(0,((side==1?dog:640-dog)-192)/3);
                    int idx=(k+trial*5)%12;
                    delay=Math.Max(0,delay+new[]{-12,-6,0,6,12,18}[idx%6]);
                    int key=idx>=6?1:side>0?6:5;
                    if(delay>0)b.Step(delay,side>0?Left:Right);
                    int passed=0;
                    for(int t=0;t<132;t+=6){
                        b.Step(6,t<60?directions[key]:directions[0]);
                        scene=b.Observe(b.pixels);b.ReadHound();
                        if(scene!="street" || b.Fighting)break;
                        if(b.HoundX>=0 && b.x>=0 && b.y>180 && (b.x-b.HoundX)*side>24)passed=1;
                    }
                    log.WriteLine(string.Join(",",trial,delay,key,origin,dog,passed,b.Fighting?1:0,scene));
                }
            }
        }finally{Core.Close();}
    }
    public static void CompareEscape(string local,string folder,string file,int pairs){
        var b=new Cat{folder=folder};
        Core.Start(local,"CAT.EXE",3000);
        try{
            b.Step(300);Core.LoadPractice(file);
            using(var log=new StreamWriter(Path.Combine(folder,"escape.csv"))){
                log.WriteLine("pair,variant,x,dog,launch,passed,fight,scene");
                for(int pair=0;pair<pairs;pair++)for(int j=0;j<2;j++){
                    int variant=(pair+j)%2;
                    Core.RestoreDecision();b.ResetEvasion();
                    b.Step(2);
                    string scene=b.Observe(b.pixels);b.ReadHound();
                    int origin=b.x,dog=b.HoundX;
                    if(scene!="street" || origin<0 || dog<0 || b.Fighting){
                        log.WriteLine(string.Join(",",pair,variant,origin,dog,-1,0,0,"invalid"));
                        continue;
                    }
                    int side=origin<320?1:-1;
                    int[] jump=directions[side>0?6:5];
                    int launch=variant==0?0:-1,passed=0;
                    for(int t=0;t<270;){
                        int[] cmd=t<60?jump:directions[0];
                        if(variant==1){
                            cmd=b.EvadeIfNeeded(launch<0?jump:directions[0],true);
                            if(launch<0 && (b.evadeUntil>Core.Frames || cmd==jump))launch=t;
                        }
                        int ticks=variant==1?b.EscapeTicks():6;
                        b.Step(ticks,cmd);t+=ticks;
                        scene=b.Observe(b.pixels);b.ReadHound();
                        if(scene!="street" || b.Fighting)break;
                        if(b.HoundX>=0 && b.x>=0 && b.y>180 && (b.x-b.HoundX)*side>24)passed=1;
                    }
                    log.WriteLine(string.Join(",",pair,variant,origin,dog,launch,passed,b.Fighting?1:0,scene));
                    log.Flush();
                }
            }
        }finally{Core.Close();}
    }
    public static void Evade(string local,string folder,string file,int rounds){
        var b=new Cat{folder=folder};
        Core.Start(local,"CAT.EXE",3000);
        try{
            b.Step(300);Core.LoadPractice(file);b.Step(2);
            string start=b.Observe(b.pixels);
            bool street=start=="street";
            if(!street && !HasBroom(start))throw new InvalidDataException(start);
            bool left=street?b.side>0:false;
            int toward=left?Right:Left,away=left?Left:Right;
            using(var log=new StreamWriter(Path.Combine(folder,"evade.csv"))){
                log.WriteLine("trial,t,x,y,dog,fight,scene,launch,edge");
                log.AutoFlush=true;
                for(int trial=0;trial<rounds;trial++){
                    Core.RestoreDecision();
                    b.ResetEvasion();
                    int launch=-1,last=-1,threshold=street?new[]{120,144,168,192,216,240}[trial%6]:new[]{288,240,336,192,384,0}[trial%6];
                    for(int t=0;t<900;t+=6){
                        bool jumping=launch>=0 && t-launch<60;
                        if(AvoidHound && t>0){
                            int[] key=b.EvadeIfNeeded(launch<0?new[]{away}:directions[0],street);
                            if(launch<0 && b.evadeUntil>Core.Frames)launch=t;
                            b.Step(6,key);
                            threshold=-1;
                        }
                        else if(jumping)b.Step(6,toward,Up);
                        else if(launch<0)b.Step(6,away);
                        else b.Step(6);
                        string scene=b.Observe(b.pixels);
                        b.ReadHound();
                        if(!street){b.ReadFloor();b.x=b.FloorCat;}
                        int d=b.HoundX<0?-1:left?b.HoundX:640-b.HoundX;
                        if(!AvoidHound && launch<0 && d>0 && d<=threshold && last>d)launch=t+6;
                        if(d>=0)last=d;
                        log.WriteLine(string.Join(",",trial,t+6,b.x,b.y,b.HoundX,b.Fighting?1:0,scene,launch,threshold));
                        if((t+6)%60==0 || (launch>=0 && t-launch<90 && (t+6-launch)%12==0))b.Save(trial+"-"+(t+6));
                        if(scene!=start || b.Fighting || (launch>=0 && t>launch+180))break;
                    }
                }
            }
        }finally{Core.Close();}
    }
    void RoomWall(){
        using(var log=new StreamWriter(Path.Combine(folder,"room.csv"))){
            log.WriteLine("trial,t,cat,broom,prints,scene");
            log.AutoFlush=true;
            for(int trial=0;trial<12;trial++){
                Core.RestoreDecision();
                Step(48,Right);
                int delay=48+trial/2*42;
                for(int t=0;t<=delay+126;t+=6){
                    if(t<delay)Step(6,trial%2==1?directions[4]:directions[0]);
                    else Step(6,Left,Up);
                    string scene=Observe(pixels);ReadFloor();
                    log.WriteLine(string.Join(",",trial,t-delay+6,FloorCat,BroomX,Prints,scene));
                    if((t-delay+6)%18==0)Save(trial+"-"+(t-delay+6));
                }
            }
        }
    }
    public static void StreetStudy(string local,string folder,string file,bool dodge){
        var b=new Cat{folder=folder};
        Core.Start(local,"CAT.EXE",3000);
        try{
            b.Step(300);
            Core.LoadPractice(file);
            b.Step(2);string first=b.Observe(b.pixels);b.ReadHound();
            if(dodge && HasBroom(first)){b.RoomWall();return;}
            if(b.side==0 || b.Fighting)throw new InvalidDataException("Expected live cat at edge");
            bool left=b.side>0;
            int inward=left?Right:Left,away=left?Left:Right;
            using(var log=new StreamWriter(Path.Combine(folder,"trace.csv"))){
                log.WriteLine("trial,t,x,y,hound,fight,scene");
                log.AutoFlush=true;
                for(int trial=0;trial<(dodge?15:6);trial++){
                    Core.RestoreDecision();
                    int delay=dodge?trial==0?600:210+36*((trial-1)/2):0;
                    bool charge=trial%2==1;
                    if(!dodge){b.Step(14,inward);b.Step(110,Up);}
                    for(int t=0;t<(dodge?570:198);t+=3){
                        if(dodge){
                            if(t<delay)b.Step(3,charge || trial==0?new[]{away}:directions[0]);
                            else if(t<delay+60)b.Step(3,inward,Up);
                            else b.Step(3);
                        }else{
                            if(trial==0 || t<12+trial*6)b.Step(3,inward,Up);
                            else b.Step(3,Up);
                        }
                        string scene=b.Observe(b.pixels);
                        b.ReadHound();
                        int time=t+3+(dodge?0:124);
                        log.WriteLine(string.Join(",",trial,time,b.x,b.y,b.HoundX,b.Fighting?1:0,scene));
                        if(dodge?time>=144 && time%18==0:time<280 && t%6==0)b.Save(trial+"-"+time);
                    }
                }
            }
        }finally{Core.Close();}
    }
}
