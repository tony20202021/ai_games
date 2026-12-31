using System;
using System.IO;
public static class LifeCheck {
    public static void Run(string root,int frames){
        var pixels=new int[640*400];
        Core.Start(root,"DIGGER.COM",800);
        try{
            Core.Tick(500);Core.Tap(32,6);
            using(var log=new StreamWriter(Path.Combine(root,"lives.csv"))){
                log.WriteLine("frame,reserves,red,green,yellow,black,spawnRed");
                int prev=-1;
                for(int t=0;t<frames;t+=10){
                    Core.Tick(10);Core.Copy(pixels);
                    int n=0,r=0,g=0,y=0,b=0,s=0;
                    for(int i=160;i<=360;i+=40){
                        int red=0;
                        for(int j=0;j<24;j+=2)for(int a=i;a<i+20;a+=2)
                            if((pixels[640*j+a]&0x808000)==0x800000)red++;
                        if(red>12)n++;
                    }
                    for(int j=28;j<400;j+=2)for(int i=0;i<640;i+=2){
                        int color=pixels[640*j+i]&0x808000;
                        if(color==0x800000){r++;if(i>=296 && i<328 && j>=362 && j<390)s++;}
                        else if(color==0x8000)g++;else if(color==0)b++;else y++;
                    }
                    log.WriteLine(string.Join(",",t+10,n,r,g,y,b,s));
                    if(n!=prev || (t+10)%100==0 || (r<500 && (t+10)%50==0)){
                        Core.Save(Path.Combine(root,"frame-"+(t+10)+".png"));prev=n;
                        log.Flush();
                    }
                }
            }
        }finally{Core.Close();}
    }
}
