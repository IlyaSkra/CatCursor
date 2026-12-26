using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Forms = System.Windows.Forms;

sealed partial class Cat
{
    const uint NormalArrow=32512, ImageCursor=2;
    string pointerStyle="system", pointerMessage="";
    readonly Dictionary<string,CursorArtwork> pointers=new();
    bool choosingFile;
    string ownKey="";
    static string OwnFile => Path.Combine(Path.GetDirectoryName(Prefs)!,"Imported.cur");
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
    static int ArrowWidth => Math.Clamp(GetSystemMetrics(13),16,256);
    Forms.ToolStripMenuItem? revertItem;
    IntPtr backupArrow;
    Mutex? arrowLock;

    [DllImport("user32.dll",EntryPoint="LoadCursorW",SetLastError=true)]
    static extern IntPtr LoadCursor(IntPtr module,IntPtr resource);
    [DllImport("user32.dll",SetLastError=true)]
    static extern IntPtr CopyImage(IntPtr image,uint kind,int width,int height,uint flags);
    [DllImport("user32.dll",SetLastError=true)]
    static extern IntPtr CreateIconFromResourceEx(byte[] data,uint size,bool icon,uint version,
        int width,int height,uint flags);
    [DllImport("user32.dll",SetLastError=true)]
    static extern bool SetSystemCursor(IntPtr cursor,uint id);
    [DllImport("user32.dll")] static extern bool DestroyCursor(IntPtr cursor);

    static byte[] CursorBytes(string file)
    {
        using var s=typeof(Cat).Assembly.GetManifestResourceStream(file)
            ?? throw new FileNotFoundException(file);
        using var buf=new MemoryStream();
        s.CopyTo(buf);
        return buf.ToArray();
    }

    static IntPtr CheckHandle(IntPtr h) =>
        h==IntPtr.Zero ? throw new Win32Exception(Marshal.GetLastWin32Error()) : h;

    void SendArtwork(CursorArtwork item,bool select=false)
    {
        pointers[item.Key]=item;
        Post(new {type="cursorArt", key=item.Key,label=item.Label,select,
            personal=item.Key==ownKey, png=Convert.ToBase64String(item.Png),
            width=item.Width,height=item.Height,x=item.HotX,y=item.HotY});
    }

    void LoadPointers()
    {
        // Keep each item independent. A bad personal file must not prevent startup.
        void Load(string label,Func<CursorArtwork> read)
        {
            try { SendArtwork(read()); }
            catch(Exception) { pointerMessage=T("Не удалось открыть указатель «")+T(label)+T("»."); }
        }
        Load("Мышка",()=>CursorArtwork.FromGallery("mouse","Мышка",CursorBytes("Mouse.png"),6,5));
        Load("Рыбка",()=>CursorArtwork.FromGallery("fish","Рыбка",CursorBytes("Fish.png"),0,0));
        Load("Bibata",()=>CursorArtwork.FromCur("bibata","Bibata",CursorBytes("Bibata.cur"),ArrowWidth));
        Load("Лапка",()=>CursorArtwork.FromCur("paw","Лапка",CursorBytes("Paw.cur"),ArrowWidth));
        Load("Клубок",()=>CursorArtwork.FromCur("yarn","Клубок",CursorBytes("Yarn.cur"),ArrowWidth));
        if(File.Exists(OwnFile))
        {
            ownKey="own";
            Load("Свой",()=>CursorArtwork.FromCur(ownKey,"Свой",CursorArtwork.ReadLocal(OwnFile),ArrowWidth));
        }
    }

    void ImportPointer()
    {
        var picker=new Microsoft.Win32.OpenFileDialog {
            Title=T("Выбери свой курсор"), Filter=T("Курсор Windows (*.cur)|*.cur"),
            CheckFileExists=true, Multiselect=false, DefaultExt=".cur"
        };
        if(panel==null || picker.ShowDialog(panel)!=true || closed) return;
        byte[] bytes=CursorArtwork.ReadLocal(picker.FileName);
        var next=CursorArtwork.FromCur("own-"+Guid.NewGuid().ToString("N"),"Свой",bytes,ArrowWidth);
        // Import is preview-only. Even if an older custom cursor is active, leave
        // it in place until the user explicitly applies the new artwork.
        if(ownKey!="") pointers.Remove(ownKey);
        ownKey=next.Key;
        SendArtwork(next,true);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(OwnFile)!);
            string temp=OwnFile+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                File.WriteAllBytes(temp,bytes);
                File.Move(temp,OwnFile,true);
            }
            finally { if(File.Exists(temp)) File.Delete(temp); }
        }
        catch(Exception) { pointerMessage=T("Курсор доступен только до выхода. Не удалось сохранить копию."); }
    }

    void ExportPointer(string key)
    {
        if(!pointers.TryGetValue(key,out var item) || panel==null) return;
        var picker=new Microsoft.Win32.SaveFileDialog {
            Title=T("Сохранить указатель"), Filter=T("Курсор Windows (*.cur)|*.cur"),
            DefaultExt=".cur", AddExtension=true, OverwritePrompt=true,
            FileName=(item.Key==ownKey ? "MyCursor" : item.Key)+".cur"
        };
        if(picker.ShowDialog(panel)!=true || closed) return;
        if(!string.Equals(Path.GetExtension(picker.FileName),".cur",StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(T("Выбери расширение .cur."));
        File.WriteAllBytes(picker.FileName,item.File);
    }

    void ChooseCursorFile(bool import,string key)
    {
        if(choosingFile || tab!=2 || panel?.IsVisible!=true) return;
        choosingFile=true;
        pointerMessage="";
        try
        {
            if(import) ImportPointer();
            else ExportPointer(key);
        }
        catch(InvalidDataException e) { pointerMessage=e.Message; }
        catch(Exception) { pointerMessage=import ? T("Не удалось прочитать этот .cur. Попробуй другой файл.")
                                                : T("Не удалось сохранить файл. Выбери другую папку."); }
        finally { choosingFile=false; SyncPanel(); }
    }

    static IntPtr MakePointer(CursorArtwork item)
    {
        var resource=item.Resource();
        return CheckHandle(CreateIconFromResourceEx(resource,(uint)resource.Length,
            false,0x30000,0,0,0x40)); // LR_DEFAULTSIZE
    }

    static IntPtr CopyPointer(IntPtr original) =>
        CheckHandle(CopyImage(original,ImageCursor,0,0,0));

    void TakeArrowLock()
    {
        var gate=new Mutex(false,@"Local\CatCursor-NormalArrow");
        try
        {
            if(!gate.WaitOne(0))
                throw new InvalidOperationException(T("Другой экземпляр CatCursor уже меняет стрелку."));
        }
        catch(AbandonedMutexException) { /* This thread acquired the abandoned mutex. */ }
        catch { gate.Dispose(); throw; }
        arrowLock=gate;
    }

    void ReleaseBackup()
    {
        if(backupArrow!=IntPtr.Zero) DestroyCursor(backupArrow);
        backupArrow=IntPtr.Zero;
        arrowLock?.ReleaseMutex();
        arrowLock?.Dispose();
        arrowLock=null;
    }

    static void InstallArrow(IntPtr owned)
    {
        // SetSystemCursor takes ownership. Never pass a shared or saved handle.
        if (!SetSystemCursor(owned,NormalArrow))
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    void RestorePointer()
    {
        if(backupArrow==IntPtr.Zero) return;
        try
        {
            InstallArrow(CopyPointer(backupArrow));
            ReleaseBackup();
            pointerStyle="system";
            if(revertItem!=null) revertItem.Visible=false;
        }
        catch(Exception ex)
        {
            pointerMessage=T("Не удалось вернуть стрелку. ")+ex.Message+
                T(" Откройте свойства мыши и примените сохранённую схему указателей.");
        }
    }

    void ChangePointer(string key)
    {
        if (key!="system" && !pointers.ContainsKey(key)) return;
        pointerMessage="";
        if (key=="system") RestorePointer();
        else if (key!=pointerStyle)
        {
            try
            {
                if (backupArrow==IntPtr.Zero)
                {
                    TakeArrowLock();
                    var current=CheckHandle(LoadCursor(IntPtr.Zero,new IntPtr((int)NormalArrow)));
                    backupArrow=CopyPointer(current);
                }
                InstallArrow(MakePointer(pointers[key]));
                pointerStyle=key;
                if(revertItem!=null) revertItem.Visible=true;
            }
            catch(Exception ex)
            {
                if(pointerStyle=="system") ReleaseBackup();
                pointerMessage=T("Не удалось сменить стрелку. ")+ex.Message;
            }
        }
        SyncPanel();
    }
}
