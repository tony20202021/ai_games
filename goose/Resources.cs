using System;
using System.IO;

public static partial class Goose {
    public static bool Manage;
    public static int Swing=54, Launch=195;
    class Resources {
        int yellowAt=-1,lastLives=3,fuel,ammo,shield,stock,gate=-1,gateUntil,burst,cool,begin,armAt=210;
        bool firing=true,pressed,armed;
        int button=110,side=1,run=0,mode,eyes,missiles,shots;
        StreamWriter log;
        public bool Idle {get{return !pressed && !firing;}}
        public Resources Fork(){var c=(Resources)MemberwiseClone();c.log=null;return c;}
        public Resources(StreamWriter output){log=output;
            if(log!=null)log.WriteLine("frame,fuelRed,ammoGreen,shieldBlue,stock,gate,tunnel,eyes,direction,fire,button,launchAttempts,fireFrames");
        }
        int Gate(){
            // Bright horizontal bar over a dark blue frame.
            for(int y=218;y>=30;y-=2)for(int x=100;x<=540;x+=8){
                if(Color(x,y)!=0xffffff || Color(x+6,y)!=0xffffff)continue;
                if(Count(x-26,y,52,2,0xffffff)<18)continue;
                if(Count(x-34,y+4,68,46,0x0000aa)>22){
                    int left=x,right=x;
                    while(left>68 && Color(left-2,y)==0xffffff)left-=2;
                    while(right<572 && Color(right+2,y)==0xffffff)right+=2;
                    return (left+right)/2;
                }
            }
            return -1;
        }
        bool Target(int x){
            if(x<85 || x>555)return false;
            for(int y=48;y<=206;y+=12){
                int red=Count(x-24,y,48,22,0xff5555);
                int grey=Count(x-24,y,48,22,0xaaaaaa);
                int blue=Count(x-24,y,48,22,0x5555ff);
                if((red>=4 && red<42) || grey>60 || (blue>10 && blue<60 && Count(x-24,y,48,22,0x55ffff)>8))return true;
            }
            return false;
        }
        void Send(int code,bool down){
            if(pressed==down)return;
            Core.Press(code,down);pressed=down;
        }
        public void Update(int t,int x,int delta,int tube,int mask,ref int goal,ref int key,int stage=1){
            if(t%12==0){
                int live=LifeIndex();
                if(live<lastLives){armed=false;armAt=t+180;}
                lastLives=live;
                fuel=Count(130,354,108,12,0xff5555);
                ammo=Count(130,370,108,12,0x55ff55);
                shield=Count(130,386,108,12,0x5555ff);
                stock=0;
                for(int i=0;i<6;i++)if(Count(402+32*i,354,30,24,0xffffff)>15)stock++;
            }
            bool inside=tube>=36;
            if(!inside && t%6==0 && stock<6){
                int g=Gate();
                if(g>=0){gate=g;gateUntil=t+75;}
            }
            if(t>=gateUntil)gate=-1;
            if(inside){
                if(run==0){side=1;run=1;gate=-1;}
                // The tunnel revolves around the ship. Reverse periodically to sweep both walls.
                if(run>=Swing){side=-side;run=0;}
                run+=3;
                key=side>0?275:276;
                eyes=Count(130,60,380,144,0x55ffff);
            }else{
                run=0;eyes=0;
                if(gate>=0 && x>0){
                    goal=gate;
                    int stop=x+delta*3;
                    key=Math.Abs(stop-goal)<16?0:stop>goal?276:275;
                }
            }
            bool defend=Map!=null && (mask&21)==21 && ammo<106;
            if(defend && !inside && ammo>12 && (ammo>50 || (mask&8)!=0) && t%42<18 && x>0 && ((Math.Abs(x-200)<33 && (mask&8)==0) || (Math.Abs(x-488)<38 && (mask&32)==0)))burst=t+9;
            if(!inside && (gate<0 || defend) && t>=cool && ammo>10 && Target(x)){
                burst=t+15;cool=t+42;
            }
            bool fire=!inside && t<burst && ammo>0;
            if(stage==2 && !inside && ammo>0){
                // Save a short magazine for the homing launcher beyond yellow.
                if((mask&1)==0 && ammo<26)fire=false;
                if((mask&1)!=0 && yellowAt<0)yellowAt=t;
                if(yellowAt>=0 && t-yellowAt<108 && stock==0)fire=true;
            }
            if(fire!=firing){Core.Press(32,fire);firing=fire;}
            if(fire)shots+=3;
            if(pressed && t>=begin+15)Send(button,false);
            if(!pressed && t>=armAt){
                if(!armed && !inside && gate<0 && stock>0){
                    button=missiles%2==0?110:109;
                    Send(button,true);armed=true;begin=t;armAt=t+54;
                }else if(armed && ((stage==2 && !inside && (mask&1)!=0 && t-begin>120 && x>=170 && x<=235 && Target(x)) || (inside && tube>=Launch && eyes>=18 && mode==0) ||
                          (!inside && ((gate<0 && mask==0 && t>=600 && Target(x) && t-begin>360) || (defend && t-begin>36 && ((Math.Abs(x-200)<34 && (mask&8)==0) || (x>455 && (mask&8)!=0))))))){
                    Send(button,true);armed=false;begin=t;armAt=t+120;missiles++;
                    if(inside)mode=1;
                }
            }
            if(!inside)mode=0;
            if(log!=null && t%12==0)
                log.WriteLine(string.Join(",",t,fuel,ammo,shield,stock,gate,tube,eyes,key,fire?1:0,pressed?button:0,missiles,shots));
        }
    }
}
