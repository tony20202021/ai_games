using System;
using System.IO;
using System.IO.Compression;

public partial class Digger {
    public static int[] LocalPositions(string path,int[] ticks,int[] xs,int[] ys){
        bool old=LocalPlayer;
        try{
            LocalPlayer=true;
            var bot=new Digger();
            int[] result=new int[2*ticks.Length];
            int t=-3;
            using(var src=new GZipStream(File.OpenRead(path),CompressionMode.Decompress)){
                for(int i=0;i<ticks.Length;i++){
                    if(ticks[i]<=t || ticks[i]%3!=0)throw new InvalidDataException("Invalid frame");
                    while(t<ticks[i]){
                        if(!Review.ReadFrame(src,bot.map))throw new EndOfStreamException();
                        t+=3;
                    }
                    bot.x=xs[i];bot.y=ys[i];
                    bot.ReadMap();
                    result[2*i]=bot.x;result[2*i+1]=bot.y;
                }
            }
            return result;
        }finally{LocalPlayer=old;}
    }
}
