using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections.Generic;

// Minimal x64 libretro frontend. Use a separate process for each training run.
public static class Core {
    const string Lib="dosbox_pure_libretro.dll";
    [DllImport("kernel32",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr LoadLibrary(string path);
    delegate bool Env(uint cmd,IntPtr data);
    delegate void Video(IntPtr data,int width,int height,long pitch);
    delegate void Audio(short l,short r);
    delegate long Batch(IntPtr data,long count);
    delegate void Poll();
    delegate short Input(int port,int device,int index,int id);
    delegate void Key(byte down,int code,int ch,ushort mod);
    [StructLayout(LayoutKind.Sequential)] struct Game { public IntPtr path,data,size,meta; }
    [StructLayout(LayoutKind.Sequential)] struct AV { public uint width,height,mw,mh;public float aspect;public double fps,rate; }
    [DllImport(Lib)] static extern void retro_set_environment(Env cb);
    [DllImport(Lib)] static extern void retro_set_video_refresh(Video cb);
    [DllImport(Lib)] static extern void retro_set_audio_sample(Audio cb);
    [DllImport(Lib)] static extern void retro_set_audio_sample_batch(Batch cb);
    [DllImport(Lib)] static extern void retro_set_input_poll(Poll cb);
    [DllImport(Lib)] static extern void retro_set_input_state(Input cb);
    [DllImport(Lib)] static extern void retro_init();
    [DllImport(Lib)] static extern byte retro_load_game(ref Game g);
    [DllImport(Lib)] static extern void retro_get_system_av_info(out AV info);
    [DllImport(Lib)] static extern void retro_run();
    [DllImport(Lib)] static extern void retro_unload_game();
    [DllImport(Lib)] static extern void retro_deinit();
    static Key key;
    static Env env=EnvironmentCallback;
    static Video video=Frame;
    static Audio audio=(l,r)=>{};
    static Batch batch=(p,n)=>n;
    static Poll poll=()=>{};
    static bool[] keys=new bool[512];
    static Input input=(a,b,c,d)=>(short)(b==3 && d<512 && keys[d]?1:0);
    static IntPtr folder,cycles,gamePath;
    static int[] raw=new int[2048*1536];
    static int width,height,stride;
    static bool quit;
    public static double Fps;
    public static long Frames {get;private set;}
    static bool EnvironmentCallback(uint cmd,IntPtr data){
        switch(cmd){
            case 3: Marshal.WriteByte(data,1);return true;
            case 7: quit=true;return true;
            case 9: case 30: case 31: Marshal.WriteIntPtr(data,folder);return true;
            case 10: return Marshal.ReadInt32(data)==1;
            case 12: key=(Key)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(data),typeof(Key));return true;
            case 15:
                if(Marshal.PtrToStringAnsi(Marshal.ReadIntPtr(data))=="dosbox_pure_cycles"){
                    Marshal.WriteIntPtr(data,8,cycles);return true;
                }
                return false;
            case 17: Marshal.WriteByte(data,0);return true;
            case 32: Fps=((AV)Marshal.PtrToStructure(data,typeof(AV))).fps;return true;
            case 37: return true;
            default:return false;
        }
    }
    static void Frame(IntPtr data,int w,int h,long pitch){
        if(data==IntPtr.Zero || pitch*h>raw.Length*4L || w<=0 || h<=0) return;
        width=w;height=h;stride=(int)pitch/4;
        Marshal.Copy(data,raw,0,stride*h);
    }
    public static string LibraryPath;
    public static void Start(string root,string executable,int cpuCycles=3000){
        if(IntPtr.Size!=8 || LoadLibrary(Path.Combine(LibraryPath,Lib))==IntPtr.Zero) throw new Exception("Need DOSBox Pure x64");
        folder=Marshal.StringToHGlobalAnsi(root);
        practiceSize=0;
        cycles=Marshal.StringToHGlobalAnsi(cpuCycles.ToString());
        retro_set_environment(env); retro_set_video_refresh(video); retro_set_audio_sample(audio);
        retro_set_audio_sample_batch(batch);retro_set_input_poll(poll);retro_set_input_state(input);
        retro_init();
        gamePath=Marshal.StringToHGlobalAnsi(Path.Combine(root,"game",executable));
        var g=new Game{path=gamePath};
        if(retro_load_game(ref g)==0) throw new Exception("Cannot start DOS game");
        AV av;retro_get_system_av_info(out av); Fps=av.fps;
        if(key==null) throw new Exception("Core did not register keyboard");
    }
    public static void Tick(int n){for(int i=0;i<n;i++)Run();}
    public static void Tap(int code,int frames=3){Press(code,true);Tick(frames);Press(code,false);}
    public static void Press(int code,bool down){keys[code]=down;key((byte)(down?1:0),code,0,0);}
    public static void Run(){retro_run();Frames++;if(quit)throw new Exception("Core requested shutdown");}
    public static void Close(){retro_unload_game();retro_deinit();Marshal.FreeHGlobal(gamePath);Marshal.FreeHGlobal(branch);Marshal.FreeHGlobal(state);Marshal.FreeHGlobal(folder);Marshal.FreeHGlobal(cycles);}
    public static void Copy(int[] buffer){
        if(width==0)return;
        if(width==320 && height==200){
            for(int y=0;y<200;y++){
                int pos=y*stride, dest=y*1280;
                for(int i=0;i<320;i++,dest+=2){
                    int v=raw[pos+i] | unchecked((int)0xff000000);
                    buffer[dest]=buffer[dest+1]=buffer[dest+640]=buffer[dest+641]=v;
                }
            }
            return;
        }
        for(int y=0;y<400;y++){
            int pos=(y*height/400)*stride;
            for(int x=0;x<640;x++)buffer[y*640+x]=raw[pos+x*width/640] | unchecked((int)0xff000000);
        }
    }
    public static void Save(string path){
        var pixels=new int[640*400];Copy(pixels);
        using(var b=new Bitmap(640,400)){
            var d=b.LockBits(new Rectangle(0,0,640,400),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
            Marshal.Copy(pixels,0,d.Scan0,pixels.Length);b.UnlockBits(d);b.Save(path,ImageFormat.Png);
        }
    }
    [DllImport(Lib)] static extern long retro_serialize_size();
    [DllImport(Lib)] static extern byte retro_serialize(IntPtr p,long size);
    [DllImport(Lib)] static extern byte retro_unserialize(IntPtr p,long size);
    static long size;
    static IntPtr state;
    public static void Snapshot(){
        size=retro_serialize_size();
        if(size<=0 || size>256*1024*1024)throw new Exception("Invalid core state size");
        if(state!=IntPtr.Zero)Marshal.FreeHGlobal(state);
        state=Marshal.AllocHGlobal((int)size);
        if(retro_serialize(state,size)==0)throw new Exception("Unable to save state");
    }
    static IntPtr branch;
    static long branchSize;
    static bool[] branchKeys;
    public static void CaptureDecision(){
        branchSize=retro_serialize_size();
        if(branchSize<=0 || branchSize>256*1024*1024)throw new Exception("Invalid branch size");
        Marshal.FreeHGlobal(branch);
        branch=IntPtr.Zero;
        branch=Marshal.AllocHGlobal((int)branchSize);
        if(retro_serialize(branch,branchSize)==0)throw new Exception("Could not save decision");
        branchKeys=(bool[])keys.Clone();
    }
    // Local training checkpoints only. Take between inputs, with keys released.
    public static void SavePractice(string path){
        if(Array.Exists(keys,k=>k))throw new InvalidOperationException("Release keys before capture");
        // A nested training checkpoint must not replace the active decision branch.
        long length=retro_serialize_size();
        if(length<=0 || length>256*1024*1024)throw new InvalidOperationException("Invalid checkpoint size");
        byte[] bytes=new byte[length];
        var pin=GCHandle.Alloc(bytes,GCHandleType.Pinned);
        try{
            if(retro_serialize(pin.AddrOfPinnedObject(),length)==0)throw new Exception("Could not save practice");
        }finally{pin.Free();}
        using(var file=File.Create(path))
        using(var zip=new System.IO.Compression.GZipStream(file,System.IO.Compression.CompressionMode.Compress))
            zip.Write(bytes,0,bytes.Length);
    }
    static long practiceSize;
    public static void LoadPractice(string path){
        if(practiceSize==0)practiceSize=retro_serialize_size();
        if(practiceSize<=0 || practiceSize>256*1024*1024)throw new InvalidOperationException("Invalid reference size");
        // DOSBox Pure snapshots vary slightly in size between ticks.
        byte[] bytes;
        using(var file=File.OpenRead(path)){
            if(file.Length<18)throw new InvalidDataException("Short practice file");
            file.Seek(-4,SeekOrigin.End);
            byte[] footer=new byte[4];
            if(file.Read(footer,0,4)!=4)throw new InvalidDataException("Missing practice footer");
            long sizeOnDisk=BitConverter.ToUInt32(footer,0);
            if(sizeOnDisk<=0 || Math.Abs(sizeOnDisk-practiceSize)>8192 || sizeOnDisk>256*1024*1024)
                throw new InvalidDataException("Incompatible checkpoint size "+sizeOnDisk+" vs "+practiceSize+" in "+path);
            bytes=new byte[sizeOnDisk];
            file.Position=0;
            using(var zip=new System.IO.Compression.GZipStream(file,System.IO.Compression.CompressionMode.Decompress)){
                int pos=0;
                while(pos<bytes.Length){
                    int got=zip.Read(bytes,pos,bytes.Length-pos);
                    if(got==0)throw new InvalidDataException("Short practice checkpoint");
                    pos+=got;
                }
                if(zip.ReadByte()!=-1)throw new InvalidDataException("Unexpected checkpoint size");
            }
        }
        if(branch==IntPtr.Zero || branchSize!=bytes.Length){
            branch=branch==IntPtr.Zero?Marshal.AllocHGlobal(bytes.Length):Marshal.ReAllocHGlobal(branch,new IntPtr(bytes.Length));
            branchSize=bytes.Length;
        }
        branchKeys=new bool[keys.Length];
        Marshal.Copy(bytes,0,branch,bytes.Length);
        RestoreDecision();
    }
    public static void RestoreDecision(){
        for(int i=0;i<keys.Length;i++) if(keys[i])Press(i,false);
        Run();
        if(retro_unserialize(branch,branchSize)==0)throw new Exception("Could not restore decision");
        Array.Copy(branchKeys,keys,keys.Length);
    }
    public static void Restore(){
        for(int i=0;i<keys.Length;i++) if(keys[i])Press(i,false);
        Run();
        if(retro_unserialize(state,size)==0)throw new Exception("Unable to restore state");
        Run();
    }
}
