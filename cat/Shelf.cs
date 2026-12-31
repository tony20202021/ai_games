using System;
public partial class Cat {
    readonly bool[] staticInk=new bool[320*200];
    int climbX,climbY,lastSpider;
    public int SpiderX {get; private set;}
    bool shelfRight,reference;
    public void BeginClimb(){
        reference=false;lastSpider=-1;SpiderX=-1;
        shelfRight=true;
        climbX=climbY=-1;
    }
    public int ClimbHeight(){
        int total=0,center=0;
        lastSpider=SpiderX;
        for(int j=12;j<46;j+=2)for(int i=38;i<606;i+=2)
            if(Color(i,j)==0x00aaaa){total++;center+=i;}
        SpiderX=total>=10?center/total:-1;
        // Black book covers stay in place. Retain only black pixels added after entry.
        if(!reference){
            for(int j=8;j<192;j++)for(int i=18;i<302;i++){
                staticInk[j*320+i]=Color(2*i,2*j)==0;
            }
            reference=true;
            return 0;
        }
        int count=0,sx=0,sy=0;
        for(int j=8;j<192;j++)for(int i=18;i<302;i++){
            int k=j*320+i;
            if(Color(2*i,2*j)!=0){staticInk[k]=false;continue;}
            if(staticInk[k] || j==56 && i<168 || j==152 && i<168)continue;
            if(i>=54 && i<=105 && j>=85 && j<=107)continue;
            count++;sx+=2*i;sy+=2*j;
        }
        if(count<30 || count>225){climbX=climbY=-1;return 0;}
        climbX=x=sx/count;climbY=y=sy/count;
        return x<330 || x>598?0:Math.Max(0,336-y);
    }
    int[] Climb(int[] fallback,int leftEdge,int rightEdge,int mode){
        if(climbX<0)return fallback;
        if(climbX<leftEdge)shelfRight=true;
        if(climbX>rightEdge)shelfRight=false;
        int direction=shelfRight?Right:Left;
        if(climbY<85)return new[]{direction};
        if(climbX<335 || climbX>590 || mode==0)return new[]{direction,Up};
        if(mode>=4 && SpiderX>=0 && climbY<210){
            int vx=lastSpider<0?0:Math.Max(-20,Math.Min(20,SpiderX-lastSpider));
            int future=SpiderX+vx*3;
            if(Math.Abs(future-climbX)<82 || Math.Abs(SpiderX-climbX)<50){
                if(mode==4)return directions[0];
                if(mode==5)return new[]{future>climbX?Left:Right};
                if(mode==6)return new[]{direction};
                return new[]{future>climbX?Left:Right,Down};
            }
        }
        if(mode==1)return new[]{direction};
        if(mode==2)return new[]{direction,Up,Alt};
        return new[]{Up};
    }
}
