using System;
using System.IO;
using System.Reflection;
using System.Windows;
using Microsoft.Win32;
#if !REMOVE
using System.Collections.Generic;
using System.IO.Compression;
using System.Security.Cryptography;
#endif

[assembly: AssemblyVersion("5.4.0.0")]
[assembly: AssemblyFileVersion("5.4.0.0")]
[assembly: AssemblyProduct("CatCursor")]
#if REMOVE
[assembly: AssemblyTitle("Удаление CatCursor")]
#else
[assembly: AssemblyTitle("Установка CatCursor")]
#endif

internal static class Package
{
#if LITE
    internal const int InstalledKB = 4800, SpaceMB = 10, AppLength = 4744071;
#else
    internal const int InstalledKB = 162560, SpaceMB = 180, AppLength = 166301596;
#endif
    internal static string Tr(string ru,string en)
    {
        return System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="ru" ? ru : en;
    }
    internal static readonly string Home = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "CatCursor");
    internal static readonly string Exe = Path.Combine(Home, "CatCursor.exe");
    static readonly string RemoveExe = Path.Combine(Home, "Uninstall.exe");
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\CatCursor";
    static readonly string[] Folders = { "CursorArt", "DotNet", "WindowsDesktop", "WebView2" };
    static readonly string[] Files = {
        "CatCursor.exe", @"CursorArt\LICENSE-Bibata.txt", @"CursorArt\SOURCES.md",
        @"CursorArt\left_ptr.svg", @"CursorArt\win_rg.build.toml", @"DotNet\LICENSE.TXT",
        @"DotNet\THIRD-PARTY-NOTICES.TXT", @"WindowsDesktop\LICENSE.txt",
        @"WebView2\LICENSE.txt", @"WebView2\NOTICE.txt"
    };
    static bool Same(string a, string b) { return String.Equals(a,b,StringComparison.OrdinalIgnoreCase); }
    static string Link(bool desktop)
    {
        string folder = Environment.GetFolderPath(desktop ? Environment.SpecialFolder.DesktopDirectory :
            Environment.SpecialFolder.Programs);
        if (String.IsNullOrEmpty(folder)) throw new IOException(Package.Tr("Папка для ярлыка недоступна.","The shortcut folder is unavailable."));
        return Path.Combine(folder,"CatCursor.lnk");
    }
    static dynamic Shortcut(string file)
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
        return shell.CreateShortcut(file);
    }
    static void DeleteLink(bool desktop)
    {
        string link = Link(desktop);
        if (File.Exists(link) && Same((string)Shortcut(link).TargetPath,Exe)) File.Delete(link);
    }
    static void EmptyFolder(string folder)
    {
        if (Directory.Exists(folder) && Directory.GetFileSystemEntries(folder).Length == 0)
            Directory.Delete(folder);
    }
    static void CheckFolder(string folder)
    {
        if (Directory.Exists(folder) && (File.GetAttributes(folder) & FileAttributes.ReparsePoint)!=0)
            throw new IOException(Package.Tr("Папка перенаправлена. Операция отменена.\n","This folder is redirected. Installation canceled.\n") + folder);
    }
    // Only remove files included in this package. Never recurse through the user's folders.
    static void ClearFiles(string root)
    {
        CheckFolder(root);
        foreach(string dir in Folders) CheckFolder(Path.Combine(root,dir));
        foreach(string file in Files)
        {
            var path=Path.Combine(root,file);
            if(File.Exists(path)) File.Delete(path);
        }
        foreach(string dir in Folders) EmptyFolder(Path.Combine(root,dir));
    }

#if REMOVE
    [STAThread]
    static void Main()
    {
        try
        {
            if (!Same(Assembly.GetExecutingAssembly().Location,RemoveExe))
                throw new IOException(Package.Tr("Откройте удаление CatCursor через параметры Windows.","Remove CatCursor from Windows Settings."));
            using (var item = Registry.CurrentUser.OpenSubKey(Key))
            {
                if(item==null || !Same(item.GetValue("InstallLocation") as string,Home))
                    throw new IOException(Package.Tr("Запись об установке CatCursor не найдена.","No CatCursor installation record was found."));
                if(MessageBox.Show(Package.Tr("Удалить CatCursor и его ярлыки?\nИмена, наряды и настройки сохранятся.","Remove CatCursor and its shortcuts?\nYour pet names, outfits and preferences will be kept."),
                    "CatCursor", MessageBoxButton.YesNo, MessageBoxImage.Question,MessageBoxResult.No)
                    != MessageBoxResult.Yes) return;
                if (File.Exists(Exe))
                {
                    try { using (File.Open(Exe,FileMode.Open,FileAccess.ReadWrite,FileShare.None)) {} }
                    catch(IOException) { throw new IOException(Package.Tr("Закройте CatCursor через «Выход» возле часов и повторите удаление.","Quit CatCursor from the system tray and try again.")); }
                }
                ClearFiles(Home);
                if ((int)item.GetValue("MenuLink",0)==1) DeleteLink(false);
                if ((int)item.GetValue("DesktopLink",0)==1) DeleteLink(true);
            }
            // Windows keeps the running image mapped. Retire it as a small temp file.
            string temp = Path.Combine(Path.GetTempPath(),"CatCursor-" + Guid.NewGuid().ToString("N") + ".tmp");
            bool retired=false;
            try { File.Move(RemoveExe,temp); retired=true; }
            catch(IOException) {}
            catch(UnauthorizedAccessException) {}
            try { Registry.CurrentUser.DeleteSubKey(Key,false); }
            catch { if(retired) File.Move(temp,RemoveExe); throw; }
            try { EmptyFolder(Home); } catch (IOException) {}
            MessageBox.Show(retired ? Package.Tr("CatCursor удалён.","CatCursor has been removed.") :
                Package.Tr("CatCursor удалён. После закрытия окна можно удалить файл\n","CatCursor has been removed. Once this window closes, you can delete\n")+RemoveExe,
                "CatCursor",MessageBoxButton.OK,MessageBoxImage.Information);
        }
        catch(Exception error)
        {
            MessageBox.Show(error.Message,Package.Tr("Удаление CatCursor","Uninstall CatCursor"),MessageBoxButton.OK,MessageBoxImage.Warning);
        }
    }
#else
#if LITE
    const string AppHash = "39DA9FA7A77E74F7C76D33970A798ECFB9AABE66D68DB1B91910438535F551DE";
#else
    const string AppHash = "8E3B8527FD8B6905A9F1983D0B7F3D957541D0A70FF64F9C47EF00F93F1B1E87";
#endif
    internal static bool HasWebView()
    {
        const string client=@"\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}";
        foreach(string path in new[]{@"HKEY_CURRENT_USER\Software", @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node"})
        {
            try
            {
                Version v;
                if(Version.TryParse(Registry.GetValue(path+client,"pv",null) as string,out v) &&
                    v>new Version(0,0,0,0)) return true;
            }
            catch(System.Security.SecurityException) {}
            catch(UnauthorizedAccessException) {}
            catch(IOException) {}
        }
        return false;
    }
    static bool MakeLink(bool desktop)
    {
        string file=Link(desktop);
        if(File.Exists(file)) return false;
        dynamic link=Shortcut(file);
        link.TargetPath=Exe;
        link.WorkingDirectory=Home;
        link.Description="CatCursor";
        link.Save();
        return File.Exists(file);
    }
    internal static void Preflight()
    {
        CheckFolder(Home);
        using (var existing=Registry.CurrentUser.OpenSubKey(Key))
        {
            if(existing!=null)
                throw new IOException(Package.Tr("CatCursor уже установлен. Для переустановки сначала удалите его через параметры Windows. Настройки сохранятся.","CatCursor is already installed. Uninstall it in Windows Settings before reinstalling. Your preferences will be kept."));
        }
        if(Directory.Exists(Home) || File.Exists(Home))
            throw new IOException(Package.Tr("Папка уже занята. Установщик не будет заменять её содержимое.\n","This folder is already in use. Setup will leave its contents untouched.\n") + Home);
        var disk=new DriveInfo(Path.GetPathRoot(Home));
        if(disk.IsReady && disk.AvailableFreeSpace<SpaceMB*1024L*1024L)
            throw new IOException(Package.Tr("Недостаточно места на диске ","Not enough space on drive ") + disk.Name);
    }
    internal static Stream Resource(string name)
    {
        var data=Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if(data==null) throw new InvalidDataException(Package.Tr("Не найден компонент установки ","Missing setup component ") + name);
        return data;
    }
    static void Extract(string stage, IProgress<int> progress)
    {
        var required = new HashSet<string>(Files, StringComparer.OrdinalIgnoreCase);
        foreach(string dir in Folders) Directory.CreateDirectory(Path.Combine(stage,dir));
        using (var data=Resource("App.zip"))
        using (var zip=new ZipArchive(data,ZipArchiveMode.Read))
        {
            byte[] block=new byte[131072];
            long written=0;
            int shown=0;
            foreach(ZipArchiveEntry entry in zip.Entries)
            {
                string name=entry.FullName.Replace('/','\\');
                if(!required.Remove(name)) throw new InvalidDataException(Package.Tr("Неожиданный файл в пакете.","Unexpected file in the package."));
                using (var src=entry.Open())
                using (var dst=File.Open(Path.Combine(stage,name),FileMode.CreateNew,FileAccess.Write))
                {
                    int n;
                    while ((n=src.Read(block,0,block.Length))>0)
                    {
                        dst.Write(block,0,n);
                        written+=n;
                        int percent=(int)Math.Min(88,written*88/AppLength);
                        if(percent!=shown) { shown=percent; progress.Report(shown); }
                    }
                }
            }
        }
        if(required.Count!=0) throw new InvalidDataException(Package.Tr("В пакете отсутствуют файлы.","Some files are missing from the package."));
        using(var src=Resource("Uninstall.exe"))
        using(var dst=File.Open(Path.Combine(stage,"Uninstall.exe"),FileMode.CreateNew,FileAccess.Write))
            src.CopyTo(dst);
        using(var sha=SHA256.Create())
        using(var app=File.OpenRead(Path.Combine(stage,"CatCursor.exe")))
            if(!Same(BitConverter.ToString(sha.ComputeHash(app)).Replace("-",""),AppHash))
                throw new InvalidDataException(Package.Tr("Файл CatCursor.exe повреждён. Скачайте установщик заново.","CatCursor.exe is damaged. Download the installer again."));
        progress.Report(95);
    }
    internal static void Install(bool desktop, IProgress<int> progress)
    {
        Preflight();
        string parent=Path.GetDirectoryName(Home);
        Directory.CreateDirectory(parent);
        string stage=Path.Combine(parent,"CatCursor-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        bool committed=false, registered=false, menu=false, desk=false;
        try
        {
            Extract(stage,progress);
            Directory.Move(stage,Home);
            committed=true;
            using (var item=Registry.CurrentUser.CreateSubKey(Key))
            {
                registered=true;
                item.SetValue("DisplayName","CatCursor");
                item.SetValue("DisplayVersion","5.4.0");
                item.SetValue("InstallLocation",Home);
                item.SetValue("DisplayIcon","\""+Exe+"\",0");
                item.SetValue("UninstallString","\""+RemoveExe+"\"");
                item.SetValue("EstimatedSize",InstalledKB);
                item.SetValue("NoModify",1);
                item.SetValue("NoRepair",1);
                menu=MakeLink(false);
                item.SetValue("MenuLink",menu ? 1 : 0);
                if(desktop) desk=MakeLink(true);
                item.SetValue("DesktopLink",desk ? 1 : 0);
            }
            progress.Report(100);
        }
        catch
        {
            string folder=committed ? Home : stage;
            try { if(menu) DeleteLink(false); } catch {}
            try { if(desk) DeleteLink(true); } catch {}
            try { if(registered) Registry.CurrentUser.DeleteSubKey(Key,false); } catch {}
            try
            {
                ClearFiles(folder);
                File.Delete(Path.Combine(folder,"Uninstall.exe"));
                EmptyFolder(folder);
            }
            catch {}
            throw;
        }
    }
#endif
}
