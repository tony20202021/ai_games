using System;
public partial class Cat {
    public int PartnerX {get; private set;}
    public bool LocatePair(){
        // Exclude the rows of broken hearts, which are black like the player.
        int n=0,sx=0,sy=0,target=0,brown=0;
        for(int j=40;j<142;j+=2){
            if(j>=94 && j<112)continue;
            for(int i=66;i<574;i+=2){
                int c=Color(i,j);
                if(c==0){n++;sx+=i;sy+=j;}
                if(j>=62 && j<94 && c==0xaa5500){brown++;target+=i;}
            }
        }
        PartnerX=brown>=12?target/brown:-1;
        if(n<15)return false;
        x=sx/n;y=sy/n;
        return PartnerX>=0;
    }
    int[] Approach(int[] fallback,int trigger,int jump,int tolerance){
        if(!LocatePair() || y>trigger)return fallback;
        int offset=PartnerX-x;
        bool up=y>=jump || Math.Abs(offset)>140;
        if(Math.Abs(offset)<=tolerance)return up?new[]{Up,Alt}:new[]{Alt};
        int dir=offset>0?Right:Left;
        return up?new[]{dir,Up,Alt}:new[]{dir,Alt};
    }
}
