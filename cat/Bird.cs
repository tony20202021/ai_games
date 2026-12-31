using System;
public partial class Cat {
    public int BirdX {get; private set;}
    public int BirdY {get; private set;}
    readonly int[] marks=new int[320*200],queue=new int[320*200];
    int generation;
    int priorBirdX=-1,priorBirdY=-1;
    int[] Pursue(int[] fallback,int lead,int margin,int alt){
        if(!LocateBird()){priorBirdX=-1;return fallback;}
        int dx=BirdX-x,dy=BirdY-y;
        if(priorBirdX>=0 && Math.Abs(BirdX-priorBirdX)<50 && Math.Abs(BirdY-priorBirdY)<40){
            dx+=(BirdX-priorBirdX)*lead;
            dy+=(BirdY-priorBirdY)*lead;
        }
        priorBirdX=BirdX;priorBirdY=BirdY;
        int direction=Math.Abs(dx)<14?0:dx<0?3:4;
        if(dy<margin)direction=direction==0?1:direction+2;
        else if(dy>65 && y<270)direction=direction==0?2:direction+4;
        int[] keys=directions[direction];
        if(alt==0)return keys;
        var pressed=new int[keys.Length+1];
        keys.CopyTo(pressed,0);pressed[keys.Length]=Alt;
        return pressed;
    }
    public bool LocateBird(){
        BirdX=BirdY=x=y=-1;
        int bestBird=100,bestCat=0;
        generation++;
        for(int j=59;j<197;j++)for(int i=18;i<302;i++){
            int pos=i+320*j,c=Color(2*i,2*j);
            if((j==152 && c==0) || marks[pos]==generation || (c!=0 && c!=0xaa5500))continue;
            int xmin=i,xmax=i,ymin=j,ymax=j,n=1;
            queue[0]=pos;marks[pos]=generation;
            for(int q=0;q<n;q++){
                int a=queue[q]%320,b=queue[q]/320;
                xmin=Math.Min(xmin,a);xmax=Math.Max(xmax,a);
                ymin=Math.Min(ymin,b);ymax=Math.Max(ymax,b);
                for(int u=b-1;u<=b+1;u++)for(int v=a-1;v<=a+1;v++){
                    if((u==152 && c==0) || u<59 || u>=197 || v<18 || v>=302)continue;
                    int z=u*320+v;
                    if(marks[z]!=generation && Color(2*v,2*u)==c){
                        queue[n++]=z;marks[z]=generation;
                    }
                }
            }
            int w=xmax-xmin+1,h=ymax-ymin+1;
            int mx=xmin+xmax,my=ymin+ymax;
            if(mx>=174 && mx<=210 && my>=174 && my<=210)continue;
            if(mx>=32 && mx<=80 && my>=222 && my<=274)continue;
            if(mx>=430 && mx<=562 && my>=170 && my<=226)continue;
            if(c==0xaa5500 && n>=6 && n<=23 && w>=3 && w<=7 && h>=3 && h<=7){
                int distance=Math.Abs(n-10);
                if(distance<bestBird){bestBird=distance;BirdX=xmin+xmax;BirdY=ymin+ymax;}
            }
            if(c==0 && n>=24 && n<=178 && w>=8 && w<=26 && h>=4 && h<=18){
                if(n>bestCat){bestCat=n;x=xmin+xmax;y=ymin+ymax;}
            }
        }
        return BirdX>=0 && x>=0;
    }
}
