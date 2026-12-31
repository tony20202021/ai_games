using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading;

// Show DOSBox Pure frames in real time. Frames and keyboard input remain in-process.
public sealed class FrameWindow : Form {
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr handle,int command);
    readonly Bitmap image=new Bitmap(640,400,PixelFormat.Format32bppArgb);
    readonly Stopwatch clock=new Stopwatch();
    long start;
    public FrameWindow(string title){
        Text=title;
        ClientSize=new Size(960,600);
        MinimumSize=new Size(336,240);
        StartPosition=FormStartPosition.CenterScreen;
        DoubleBuffered=true;
        BackColor=Color.Black;
        Show();
        ShowWindow(Handle,5);
        start=Core.Frames;clock.Start();
    }
    public bool Present(int[] pixels){
        if(IsDisposed)return false;
        var data=image.LockBits(new Rectangle(0,0,640,400),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
        try{Marshal.Copy(pixels,0,data.Scan0,pixels.Length);}
        finally{image.UnlockBits(data);}
        Invalidate();
        double due=(Core.Frames-start)*1000.0/Core.Fps;
        do{
            Application.DoEvents();
            if(IsDisposed)return false;
            if(clock.ElapsedMilliseconds>=due)break;
            Thread.Sleep(2);
        }while(true);
        if(clock.ElapsedMilliseconds>due+200){start=Core.Frames;clock.Restart();}
        return true;
    }
    protected override void OnPaint(PaintEventArgs e){
        int w=Math.Min(ClientSize.Width,ClientSize.Height*8/5),h=w*5/8;
        e.Graphics.InterpolationMode=InterpolationMode.NearestNeighbor;
        e.Graphics.PixelOffsetMode=PixelOffsetMode.Half;
        e.Graphics.DrawImage(image,(ClientSize.Width-w)/2,(ClientSize.Height-h)/2,w,h);
    }
    protected override void Dispose(bool disposing){
        if(disposing)image.Dispose();
        base.Dispose(disposing);
    }
}
