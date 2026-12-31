public partial class Cat {
    public static int Tracks,RoomHold;
    int wallKey,wallTicks;
    int[] FromWall(int t,int[] normal){
        if(t==0){wallKey=0;wallTicks=0;}
        if(t>RoomHold+210 || wallKey<0)return normal;
        ReadFloor();ReadHound();
        if(Fighting || HoundX>=0){wallKey=-1;return normal;}
        if(wallKey==0){
            if(FloorCat<0){if(t>=36)wallKey=-1;return directions[0];}
            wallKey=FloorCat>=320?4:3;
        }
        if(wallTicks>=RoomHold){
            wallTicks+=6;
            if(wallTicks<=RoomHold+90)return directions[wallKey==4?5:6];
            wallKey=-1;return normal;
        }
        if(FloorCat<0 || (BroomX>=0 && System.Math.Abs(BroomX-FloorCat)<80)){
            wallKey=-1;return normal;
        }
        if(wallKey==3?FloorCat<=56:FloorCat>=584)wallTicks+=6;
        return directions[wallKey];
    }
    public int BroomX,FloorCat,Prints;
    int running;
    public void ReadFloor(){
        int brush=0,bx=0,body=0,cx=0;
        Prints=0;
        for(int i=2;i<638;i+=2){
            for(int j=306;j<388;j+=2){
                int c=Color(i,j);
                if((c==0xaa5500 || c==0xaaaaaa) && j>=350){brush++;bx+=i;}
                if(c==0 && j>=358){body++;cx+=i;}
            }
            for(int j=388;j<=390;j+=2)
                if(Color(i,j)==0 && Color(i-2,j)!=0 && Color(i+2,j)!=0)Prints++;
        }
        BroomX=brush<10?-1:bx/brush;
        FloorCat=body<28?-1:cx/body;
    }
    static bool HasBroom(string scene){return scene=="bird" || scene=="shelf" || scene=="cheese";}
    int[] LeaveTracks(int t,int[] normal){
        if(t==0)running=0;
        if(t>=108 || running<0)return normal;
        ReadFloor();
        if(FloorCat<0){
            if(running>0)running=-1;
            return normal;
        }
        if(running==0)running=FloorCat>=320?3:4;
        if(Prints>=Tracks || (running==3?FloorCat<72:FloorCat>568) ||
            (BroomX>=0 && System.Math.Abs(FloorCat-BroomX)<90)){
            running=-1;
            return normal;
        }
        return directions[running];
    }
}
