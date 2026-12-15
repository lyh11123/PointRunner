using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
class IconDesign {
 static byte[] Frame(int size){
  using(Bitmap bmp=new Bitmap(size,size,PixelFormat.Format32bppArgb))
  using(Graphics g=Graphics.FromImage(bmp)){
    g.SmoothingMode=SmoothingMode.AntiAlias;
    g.ScaleTransform(size/64f,size/64f);
    var path=new GraphicsPath();
    foreach(int[] a in new int[][]{new[]{2,2,180},new[]{36,2,270},new[]{36,36,0},new[]{2,36,90}})path.AddArc(a[0],a[1],26,26,a[2],90);
    path.CloseFigure();
    using(var b=new LinearGradientBrush(new Rectangle(0,0,64,64),Color.FromArgb(15,157,130),Color.FromArgb(4,77,78),55f))g.FillPath(b,path);
    using(var p=new Pen(Color.FromArgb(171,252,225),3.5f)){g.DrawEllipse(p,10,10,32,32);}
    using(var p=new Pen(Color.White,3.25f))g.DrawEllipse(p,18,18,16,16);
    PointF[] ptr={new PointF(25,25),new PointF(55,37),new PointF(45,41),new PointF(53,52),new PointF(46,57),new PointF(38,46),new PointF(32,55)};
    using(var outline=new Pen(Color.FromArgb(4,92,79),4)){outline.LineJoin=LineJoin.Round;g.DrawPolygon(outline,ptr);}
    g.FillPolygon(Brushes.White,ptr);
    using(var mem=new MemoryStream()){bmp.Save(mem,ImageFormat.Png);return mem.ToArray();}
  }
 }
 static void Main(){
   int[] sizes={16,20,24,32,40,48,64,96,128,256};var frames=new List<byte[]>();
   using(var writer=new BinaryWriter(File.Create(@"src\Pointer.ico"))){
    writer.Write((ushort)0);writer.Write((ushort)1);writer.Write((ushort)sizes.Length);
    int ofs=6+16*sizes.Length;
    foreach(int size in sizes){byte[] b=Frame(size);frames.Add(b);writer.Write((byte)(size%256));writer.Write((byte)(size%256));
      writer.Write((ushort)0);writer.Write((ushort)1);writer.Write((ushort)32);writer.Write(b.Length);writer.Write(ofs);ofs+=b.Length;}
    foreach(var b in frames)writer.Write(b);
   }
 }
}
