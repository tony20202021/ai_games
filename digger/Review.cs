using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

public static class Review {
    public static int FirstImageDifference(string left,string right,int ticks){
        var a=new byte[320*200];
        var b=new byte[a.Length];
        using(var l=new GZipStream(File.OpenRead(left),CompressionMode.Decompress))
        using(var r=new GZipStream(File.OpenRead(right),CompressionMode.Decompress)){
            for(int t=0;t<ticks;t+=3){
                if(!ReadFrame(l,a) || !ReadFrame(r,b))throw new InvalidDataException("Short paired recording");
                for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return t;
            }
        }
        return -1;
    }
    public static int Grave(byte[] m){
        // A tombstone has two green vertical sides with a yellow base between them.
        for(int k=27*320+7;k<198*320-8;k++){
            if(m[k]!=2 || m[k+12]!=2 || m[k-320]!=2 || m[k-320+12]!=2)continue;
            int row=0;
            for(int i=1;i<12;i++)if(m[k+i]==3)row++;
            if(row<10)continue;
            int height=0;
            for(int j=0;j<10;j++)if(m[k-320*j]==2 && m[k-320*j+12]==2)height++;
            if(height>=9)return k+6-6*320;
        }
        return -1;
    }
    static void Picture(byte[] m,string path){
        int[] colors={0x000000,0xff5555,0x55ff55,0xffff55};
        var a=new int[m.Length];
        for(int i=0;i<a.Length;i++)a[i]=colors[m[i]]|unchecked((int)0xff000000);
        using(var b=new Bitmap(320,200,PixelFormat.Format32bppArgb)){
            var rect=b.LockBits(new Rectangle(0,0,320,200),ImageLockMode.WriteOnly,b.PixelFormat);
            System.Runtime.InteropServices.Marshal.Copy(a,0,rect.Scan0,a.Length);b.UnlockBits(rect);
            b.Save(path,ImageFormat.Png);
        }
    }
    public static bool ReadFrame(Stream s,byte[] buffer){
        int n=0;
        while(n<buffer.Length){
            int result=s.Read(buffer,n,buffer.Length-n);
            if(result==0){if(n==0)return false;throw new InvalidDataException("Partial frame");}
            n+=result;
        }
        return true;
    }
    public static void Extract(string dir,string prefix,int[] snapshots){
        var requested=new HashSet<int>(snapshots);
        foreach(int t in requested)if(t<0 || t%3!=0)throw new ArgumentException("Expected a nonnegative multiple of 3");
        var m=new byte[320*200];
        using(var frames=new GZipStream(File.OpenRead(Path.Combine(dir,prefix+".frames.gz")),CompressionMode.Decompress)){
            for(int t=0;requested.Count>0;t+=3){
                if(!ReadFrame(frames,m))throw new InvalidDataException("Requested frame beyond end");
                if(requested.Remove(t))Picture(m,Path.Combine(dir,prefix+"-"+t+".png"));
            }
        }
    }
    public static void Inspect(string dir,string prefix,int[] snapshots){
        var requested=new HashSet<int>(snapshots);
        var m=new byte[320*200];
        int prev=-1000,events=0,t=0,lastX=-1,lastY=-1,lastSeen=-1000;
        using(var frames=new GZipStream(File.OpenRead(Path.Combine(dir,prefix+".frames.gz")),CompressionMode.Decompress))
        using(var file=new StreamReader(Path.Combine(dir,prefix+".csv")))
        using(var log=new StreamWriter(Path.Combine(dir,prefix+"-events.csv"))){
            file.ReadLine();
            log.WriteLine("frame,event,x,y,lastSeen,lastX,lastY");
            while(ReadFrame(frames,m)){
                var line=file.ReadLine();
                if(line==null)throw new InvalidDataException("Missing action");
                var f=line.Split(',');
                if(int.Parse(f[0])!=t)throw new InvalidDataException("Inconsistent action timestamp");
                if(requested.Contains(t))Picture(m,Path.Combine(dir,prefix+"-"+t+".png"));
                int x=int.Parse(f[1]),y=int.Parse(f[2]);
                if(x>=0){lastX=x;lastY=y;lastSeen=t;}
                int k=Grave(m);
                if(k>=0){
                    if(t-prev>45){
                        events++;
                        log.WriteLine(string.Join(",",t,"grave",k%320,k/320,lastSeen,lastX,lastY));
                    }
                    prev=t;
                }
                t+=3;
            }
            if(file.ReadLine()!=null)throw new InvalidDataException("Missing observation");
        }
        Console.WriteLine("frames={0} graves={1}",t,events);
    }
}
