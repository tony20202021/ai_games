using System;
using System.IO;
using System.Runtime.InteropServices;
public static partial class Goose {
    public static bool Labels,ScanLabels,TraceLoss;
    sealed class LossRecorder {
        readonly int[][] ring=new int[51][];
        readonly string dir;
        int next, size, lastReserve=-1, lastShield=-1;
        public LossRecorder(string path){dir=path;}
        public void Capture(){
            if(ring[next]==null)ring[next]=new int[frame.Length];
            Array.Copy(frame,ring[next],frame.Length);
            next=(next+1)%ring.Length;
            size=Math.Min(size+1,ring.Length);
        }
        public void Check(int t,int reserve,int shield){
            if(reserve<lastReserve || (shield==0 && lastShield>0)){
                string path=Directory.CreateDirectory(Path.Combine(dir,"loss"+t)).FullName;
                using(var bmp=new System.Drawing.Bitmap(640,400,System.Drawing.Imaging.PixelFormat.Format32bppRgb)){
                    for(int i=size-1;i>=0;i--){
                        var data=bmp.LockBits(new System.Drawing.Rectangle(0,0,640,400),System.Drawing.Imaging.ImageLockMode.WriteOnly,bmp.PixelFormat);
                        try{Marshal.Copy(ring[(next+ring.Length-1-i)%ring.Length],0,data.Scan0,frame.Length);}
                        finally{bmp.UnlockBits(data);}
                        bmp.Save(Path.Combine(path,(t-i*6)+".png"),System.Drawing.Imaging.ImageFormat.Png);
                    }
                }
            }
            lastReserve=reserve;lastShield=shield;
        }
    }
    // Read-only samples of the core's serialized state, never policy inputs.
    sealed class Teacher : IDisposable {
        [DllImport("dosbox_pure_libretro.dll")] static extern long retro_serialize_size();
        [DllImport("dosbox_pure_libretro.dll")] static extern byte retro_serialize(IntPtr p,long size);
        readonly StreamWriter log;
        readonly BinaryWriter scan;
        public readonly LossRecorder recorder;
        IntPtr memory;
        long capacity;
        byte[] bytes=new byte[262144];
        public Teacher(string dir){
            if(TraceLoss)recorder=new LossRecorder(dir);
            log=new StreamWriter(Path.Combine(dir,"labels.csv"));
            log.WriteLine("frame,stage,mask,x,tube,reserveHud,stockHud,fuelHud,ammoHud,shieldHud,offset,reserve,stock,fuel,ammo,shield,rawMask,rawLevel,xByte,xEstimate");
            if(ScanLabels)scan=new BinaryWriter(File.Create(Path.Combine(dir,"scan.local")));
        }
        int Word(int i){return bytes[i]+256*bytes[i+1];}
        // Offset calibrated on the local DOSBox Pure build, relative to the reserve initializer.
        bool Valid(int p){
            if(Word(p)>3 || Word(p+2)>6 || Word(p+4)!=0 || Word(p+6)>44 || Word(p+10)>48 || Word(p+14)>56)return false;
            if(Word(p+8)!=0 || Word(p+12)!=0 || Word(p+16)!=0 || Word(p-10)>64)return false;
            for(int j=1;j<=6;j++)if(bytes[p-j]>1)return false;
            return Word(p+6)+Word(p+10)+Word(p+14)>0;
        }
        int Locate(int length){
            int found=-1;
            for(int i=0;i+28843+512<length;i++){
                if(bytes[i]!=0xc7 || bytes[i+1]!=6 || Word(i+2)!=0x9534 || Word(i+4)!=3 || bytes[i+6]!=0xe8)continue;
                int candidate=i+28843;
                if(!Valid(candidate))continue;
                if(found>=0)return -2;
                found=candidate;
            }
            return found;
        }
        public void Sample(int t,int stage,int mask,int x,int tube){
            if(Color(62,14)!=0xffffff)return;
            long len=retro_serialize_size();
            if(len<=0 || len>256*1024*1024)throw new InvalidDataException("Invalid snapshot length");
            if(capacity<len){
                memory=memory==IntPtr.Zero?Marshal.AllocHGlobal((int)len):Marshal.ReAllocHGlobal(memory,new IntPtr(len));
                capacity=len;
            }
            if(retro_serialize(memory,len)==0)throw new InvalidOperationException("Label snapshot failed");
            int n=(int)Math.Min(bytes.Length,len);
            Marshal.Copy(memory,bytes,0,n);
            int reserve=Lives(),stock=0;
            for(int i=0;i<6;i++)if(Count(402+32*i,354,30,24,0xffffff)>15)stock++;
            int p=Locate(n);
            string fields=string.Join(",",t,stage,mask,x,tube,reserve,stock,Count(130,354,108,12,0xff5555),
                Count(130,370,108,12,0x55ff55),Count(130,386,108,12,0x5555ff),p);
            if(p>=0){
                if(recorder!=null && t%6==0)recorder.Check(t,Word(p),Word(p+14));
                int raw=bytes[p-6]+4*bytes[p-5]+16*bytes[p-4]+2*bytes[p-3]+8*bytes[p-2]+32*bytes[p-1];
                log.WriteLine(fields+","+string.Join(",",Word(p),Word(p+2),Word(p+6),Word(p+10),Word(p+14),raw,bytes[p-54],bytes[p-251],2*bytes[p-251]+60));
                if(scan!=null){scan.Write(t);scan.Write(bytes,p-8192,8704);}
            }else log.WriteLine(fields+",,,,,,,,,");
            log.Flush();
        }
        public void Dispose(){
            Marshal.FreeHGlobal(memory);log.Dispose();if(scan!=null)scan.Dispose();
        }
    }
}
