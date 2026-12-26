using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using Heguang;
class CreateIcon
{
    static void Main()
    {
        using(var file=new BinaryWriter(File.Create("build/Heguang.ico")))
        {
            int[] sizes={16,24,32,48,64,128,256};
            file.Write((short)0);file.Write((short)1);file.Write((short)sizes.Length);
            int offset=6+16*sizes.Length;
            foreach(int n in sizes)
            using(var bmp=new Bitmap(n,n))
            using(var g=Graphics.FromImage(bmp))
            using(var mem=new MemoryStream())
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                Art.Logo(g,0,0,n);bmp.Save(mem,ImageFormat.Png);
                file.Write((byte)n);file.Write((byte)n);file.Write((short)0);
                file.Write((short)1);file.Write((short)32);file.Write((int)mem.Length);file.Write(offset);
                long pos=file.BaseStream.Position;file.BaseStream.Position=offset;
                file.Write(mem.ToArray());file.BaseStream.Position=pos;offset+=(int)mem.Length;
            }
        }
    }
}
