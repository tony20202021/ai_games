using System;
public partial class Cat {
    readonly bool[] staticInk=new bool[320*200];
    readonly int[] inkCells=new int[40*25];
    int climbX,climbY,lastSpider;
    public int SpiderX {get; private set;}
    bool shelfRight,reference;
    public void BeginClimb(){
        reference=false;lastSpider=-1;SpiderX=-1;
        shelfRight=true;routeUntil=0;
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
        Array.Clear(inkCells,0,inkCells.Length);
        int count=0,sx=0,sy=0;
        for(int j=8;j<192;j++)for(int i=18;i<302;i++){
            int k=j*320+i;
            if(Color(2*i,2*j)!=0){staticInk[k]=false;continue;}
            if(staticInk[k] || j==56 && i<168 || j==152 && i<168)continue;
            if(i>=54 && i<=105 && j>=85 && j<=107)continue;
            inkCells[(j/8)*40+i/8]++;
        }
        // Find a local sprite rather than averaging the cat with moving books and footprints.
        int best=0,bx=0,by=0;
        for(int j=1;j<24;j++)for(int i=1;i<39;i++){
            int n=0;
            for(int r=j-1;r<=j+1;r++){
                int k=r*40+i;
                n+=inkCells[k-1]+inkCells[k]+inkCells[k+1];
            }
            if(n>best){best=n;bx=i;by=j;}
        }
        if(best>=30)for(int j=Math.Max(8,by*8-8);j<Math.Min(192,by*8+16);j++)
            for(int i=Math.Max(18,bx*8-8);i<Math.Min(302,bx*8+16);i++){
                if(Color(i*2,j*2)!=0 || staticInk[j*320+i])continue;
                if((j==56 || j==152) && i<168 || i>=54 && i<=105 && j>=85 && j<=107)continue;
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
