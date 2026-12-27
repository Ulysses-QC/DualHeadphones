using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// Build with .NET Framework csc.exe /r:System.Drawing.dll MakeIcon.cs.
// Run from a scratch directory to generate DualHeadphones.ico.
static class MakeIcon
{
    static readonly int[] sizes = {16,20,24,32,40,48,64,96,128,256};
    static GraphicsPath Tile()
    {
        var path = new GraphicsPath();
        path.StartFigure();
        path.AddBezier(128,4,238,4,252,18,252,128);
        path.AddBezier(252,128,252,238,238,252,128,252);
        path.AddBezier(128,252,18,252,4,238,4,128);
        path.AddBezier(4,128,4,18,18,4,128,4);
        path.CloseFigure();
        return path;
    }

    static void Stroke(Graphics g, Brush b, float x, float y1, float y2, float width)
    {
        using (var pen = new Pen(b,width)) {
            pen.StartCap=pen.EndCap=LineCap.Round;
            g.DrawLine(pen,x,y1,x,y2);
        }
    }

    static Bitmap Draw(int n)
    {
        const int aa = 6;
        var dest = new Bitmap(n,n,PixelFormat.Format32bppArgb);
        using (var hi = new Bitmap(n*aa,n*aa,PixelFormat.Format32bppPArgb))
        using (var g = Graphics.FromImage(hi))
        using (var path = Tile())
        using (var bg = new LinearGradientBrush(new Point(44,0),new Point(190,260),Color.FromArgb(9,102,113),Color.FromArgb(9,22,49)))
        using (var light = new LinearGradientBrush(new Point(0,35),new Point(0,225),Color.White,Color.FromArgb(216,244,255)))
        using (var mint = new LinearGradientBrush(new Point(80,105),new Point(175,180),Color.FromArgb(124,255,206),Color.FromArgb(26,226,220)))
        {
            g.ScaleTransform(n*aa/256f,n*aa/256f);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.FillPath(bg,path);
            if(n>=32) using (var edge = new Pen(Color.FromArgb(52,159,246,255),2.5f)) g.DrawPath(edge,path);
            bool small = n<=24;
            using (var band = new Pen(light,small?24:21))
            using (var arc = new GraphicsPath()) {
                arc.AddLine(53,158,53,127);
                arc.AddBezier(53,127,53,22,203,22,203,127);
                arc.AddLine(203,127,203,158);
                g.DrawPath(band,arc);
            }
            Stroke(g,light,61,151,184,42);
            Stroke(g,light,195,151,184,42);
            float w=small?16:14, gap=small?24:23;
            Stroke(g,mint,128-gap,133,155,w);
            Stroke(g,mint,128,110,178,w);
            Stroke(g,mint,128+gap,127,161,w);
            using(var down=Graphics.FromImage(dest)){
                down.InterpolationMode=InterpolationMode.HighQualityBicubic;
                down.PixelOffsetMode=PixelOffsetMode.Half;
                down.DrawImage(hi,new Rectangle(0,0,n,n),0,0,n*aa,n*aa,GraphicsUnit.Pixel);
            }
        }
        return dest;
    }
    static byte[] Encode(Bitmap image)
    {
        int n=image.Width;
        using(var stream=new MemoryStream())
        using(var w=new BinaryWriter(stream)) {
            if(n>=128) image.Save(stream,ImageFormat.Png);
            else {
                // Classic 32-bit DIB with bottom-up BGRA and DWORD-aligned AND mask.
                int stride=((n+31)/32)*4;
                byte[] mask=new byte[n*stride];
                w.Write(40); w.Write(n); w.Write(2*n); w.Write((ushort)1); w.Write((ushort)32);
                w.Write(0); w.Write(n*n*4); w.Write(new byte[16]);
                for(int row=0;row<n;row++) for(int x=0;x<n;x++) {
                    var c=image.GetPixel(x,n-1-row);
                    w.Write(c.ToArgb());
                    if(c.A==0) mask[row*stride+x/8]|=(byte)(128>>(x%8));
                }
                w.Write(mask);
            }
            return stream.ToArray();
        }
    }
    static void Main()
    {
        byte[][] frames=new byte[sizes.Length][];
        for (int i = 0; i < sizes.Length; i++)
            using (var bmp = Draw(sizes[i])) frames[i] = Encode(bmp);
        using(var w=new BinaryWriter(File.Create("DualHeadphones.ico"))){
            w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)sizes.Length);
            int offset=6+16*sizes.Length;
            for(int i=0;i<sizes.Length;i++){
                int n=sizes[i]%256;
                w.Write((byte)n); w.Write((byte)n); w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)32);
                w.Write(frames[i].Length); w.Write(offset); offset+=frames[i].Length;
            }
            foreach(byte[] frame in frames) w.Write(frame);
        }
    }
}
