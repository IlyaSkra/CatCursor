using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// A single decoded picture supplies both the preview and the Windows cursor.
// The original directory is retained for export of multi-size CUR files.
sealed record CursorArtwork(string Key,string Label,byte[] File,byte[] Png,
    int Width,int Height,int HotX,int HotY)
{
    public const int MaxFileBytes=4*1024*1024;
    const BitmapCreateOptions Options=BitmapCreateOptions.IgnoreColorProfile;
    static InvalidDataException Invalid() =>
        new(Cat.T("Нужен статичный указатель Windows в формате .cur с видимым рисунком."));

    public static byte[] ReadLocal(string path)
    {
        if(!string.Equals(Path.GetExtension(path),".cur",StringComparison.OrdinalIgnoreCase))
            throw Invalid();
        using var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
        if(input.Length<22 || input.Length>MaxFileBytes)
            throw new InvalidDataException(Cat.T("Выбери непустой файл .cur размером до 4 МБ."));
        var bytes=new byte[(int)input.Length];
        input.ReadExactly(bytes);
        return bytes;
    }

    static byte[] Encode(BitmapSource frame)
    {
        var pixels=new FormatConvertedBitmap(frame,PixelFormats.Bgra32,null,0);
        int stride=pixels.PixelWidth*4;
        var rgba=new byte[stride*pixels.PixelHeight];
        pixels.CopyPixels(rgba,stride,0);
        bool visible=false;
        for(int i=3;i<rgba.Length;i+=4)
            if(rgba[i]!=0) { visible=true; break; }
        if(!visible) throw Invalid();
        var clean=BitmapSource.Create(pixels.PixelWidth,pixels.PixelHeight,96,96,
            PixelFormats.Bgra32,null,rgba,stride);
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(clean));
        using var output=new MemoryStream();
        encoder.Save(output);
        return output.ToArray();
    }

    // RW Designer's 32px artwork is positioned on a 63px transparent canvas.
    // Its hotspot is always (31,31). Remove only the surrounding padding.
    public static CursorArtwork FromGallery(string key,string label,byte[] picture,int x,int y)
    {
        using var input=new MemoryStream(picture,false);
        var frame=new PngBitmapDecoder(input,Options,BitmapCacheOption.OnLoad).Frames[0];
        if(frame.PixelWidth!=63 || frame.PixelHeight!=63) throw Invalid();
        var crop=new CroppedBitmap(frame,new Int32Rect(31-x,31-y,32,32));
        byte[] png=Encode(crop);
        using var file=new MemoryStream();
        using var writer=new BinaryWriter(file);
        writer.Write((ushort)0); writer.Write((ushort)2); writer.Write((ushort)1);
        writer.Write((byte)32); writer.Write((byte)32); writer.Write((ushort)0);
        writer.Write((ushort)x); writer.Write((ushort)y);
        writer.Write(png.Length); writer.Write(22); writer.Write(png);
        writer.Flush();
        return new(key,label,file.ToArray(),png,32,32,x,y);
    }

    public static CursorArtwork FromCur(string key,string label,byte[] file,int target)
    {
        int Word(int offset)=>BitConverter.ToUInt16(file,offset);
        int Int(int offset)=>BitConverter.ToInt32(file,offset);
        if(file.Length<22 || file.Length>MaxFileBytes || Word(0)!=0 || Word(2)!=2)
            throw Invalid();
        int count=Word(4), start=6+16*count;
        if(count is <1 or >128 || start>file.Length) throw Invalid();
        int selected=-1,best=int.MaxValue;
        for(int n=0;n<count;n++)
        {
            int i=6+n*16;
            int w=file[i]==0 ? 256 : file[i], h=file[i+1]==0 ? 256 : file[i+1];
            int size=Int(i+8), offset=Int(i+12);
            if(offset<start || size<24 || size>file.Length-offset ||
               Word(i+4)>=w || Word(i+6)>=h) throw Invalid();
            // Prefer downscaling the larger of two equally close frames.
            int score=2*Math.Abs(Math.Max(w,h)-target)+(Math.Max(w,h)<target ? 1 : 0);
            if(score<best) { best=score; selected=i; }
        }
        int p=selected, at=Int(p+12), length=Int(p+8);
        int width=file[p]==0 ? 256 : file[p],height=file[p+1]==0 ? 256 : file[p+1];
        BitmapFrame frame;
        if(file[at]==137 && file[at+1]==80 && file[at+2]==78 && file[at+3]==71)
        {
            if(System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(at+16,4))!=width ||
               System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(at+20,4))!=height)
                throw Invalid();
            using var input=new MemoryStream(file.AsSpan(at,length).ToArray(),false);
            frame=new PngBitmapDecoder(input,Options,BitmapCacheOption.OnLoad).Frames[0];
        }
        else
        {
            // CUR and ICO share the DIB + AND mask. Give Windows' icon decoder a
            // one-image ICO directory, retaining the two hotspot words separately.
            if(length<40 || Int(at) is not (40 or 52 or 56 or 108 or 124) || Int(at)>length ||
               Int(at+4)!=width || Int(at+8)!=height*2 || Word(at+12)!=1 ||
               Word(at+14) is not (1 or 4 or 8 or 16 or 24 or 32) || Int(at+16) is not (0 or 3))
                throw Invalid();
            var ico=new byte[22+length];
            ico[2]=1; ico[4]=1;
            Buffer.BlockCopy(file,p,ico,6,4);
            ico[10]=1; ico[12]=(byte)Word(at+14);
            Buffer.BlockCopy(file,p+8,ico,14,4);
            ico[18]=22;
            Buffer.BlockCopy(file,at,ico,22,length);
            using var input=new MemoryStream(ico,false);
            frame=new IconBitmapDecoder(input,Options,BitmapCacheOption.OnLoad).Frames[0];
        }
        if(frame.PixelWidth!=width || frame.PixelHeight!=height) throw Invalid();
        return new(key,label,file,Encode(frame),width,height,Word(p+4),Word(p+6));
    }

    public byte[] Resource()
    {
        // RT_CURSOR has a LOCALHEADER directly before the validated PNG.
        var bytes=new byte[4+Png.Length];
        bytes[0]=(byte)HotX; bytes[2]=(byte)HotY;
        Buffer.BlockCopy(Png,0,bytes,4,Png.Length);
        return bytes;
    }
}
