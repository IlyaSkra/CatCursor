using System;
using System.Runtime.InteropServices;
using System.Text;
using Forms = System.Windows.Forms;
using Pixel = System.Drawing.Point;

sealed partial class Cat
{
    string coat = "black";
    bool hideFull = true, paused;
    long nextCheck, lastStroke, petAgain;
    double stroke;

    void AddPetMenu(Forms.ContextMenuStrip menu)
    {
        var pets = new Forms.ToolStripMenuItem("Питомец");
        menu.Items.Add(pets);
        foreach (var (key,label) in new[] {
            ("black","Чёрный кот"), ("orange","Рыжий полосатый кот"),
            ("dog","Коричневая собака"), ("pug","Мопс"), ("dachshund","Такса"),
            ("hamster","Золотистый хомяк"), ("rabbit","Кролик") })
        {
            var item = new Forms.ToolStripMenuItem(label) { Checked = key == coat };
            item.Click += (_, _) => {
                foreach (Forms.ToolStripMenuItem other in pets.DropDownItems)
                    other.Checked = other == item;
                coat = key;
                Play("idle",300);
                SyncPanel();
                SaveOptions();
            };
            choices.Add((key,label,item));
            pets.DropDownItems.Add(item);
        }
        var modes = new Forms.ToolStripMenuItem("Поведение");
        foreach (var (key,label) in new[] { ("hunter","Охотник"), ("companion","Спутник"),
                                            ("free","Самостоятельный") })
        {
            var item = new Forms.ToolStripMenuItem(label);
            item.Click += (_,_) => { SetMode(key); SyncPanel(); SaveOptions(); };
            modeItems.Add((key,item));
            modes.DropDownItems.Add(item);
        }
        SetMode(mode);
        menu.Items.Add(modes);
        menu.Items.Add("Курсор…", null, (_,_) => { ShowPanel(); SelectTab(2); });
        revertItem = new Forms.ToolStripMenuItem("Вернуть стрелку Windows") { Visible=false };
        revertItem.Click += (_,_) => ChangePointer("system");
        menu.Items.Add(revertItem);
        var full = new Forms.ToolStripMenuItem("Скрывать в полноэкранном режиме")
            { CheckOnClick=true, Checked=hideFull };
        full.CheckedChanged += (_, _) => { hideFull=full.Checked; nextCheck=0; };
        menu.Items.Add(full);
        LinkSwitch(full);
        menu.Items.Add(new Forms.ToolStripMenuItem("Гладить — Shift + движение мыши") { Enabled=false });
        menu.Items.Add(new Forms.ToolStripMenuItem("Перенести — Shift + левая кнопка") { Enabled=false });
        menu.Items.Add(new Forms.ToolStripSeparator());
    }

    bool PetGesture(Pixel p, int w, long now, int down)
    {
        bool hold = GetAsyncKeyState(0x10) < 0 && down == 0;
        if (!hold || now-lastStroke > 350) stroke=0;
        if (!hold) return false;
        if (Math.Abs(p.X-x-w*.5) < w*.34 && Math.Abs(p.Y-y-w*.52) < w*.28 && p != pointer)
        {
            double dx = p.X-pointer.X, dy=p.Y-pointer.Y;
            stroke += Math.Min(w*.08, Math.Sqrt(dx*dx+dy*dy));
            lastStroke=now;
            if (stroke > w*.45 && now >= petAgain)
            {
                Play("purr360",2600);
                petAgain=now+2700;
                stroke=0;
            }
        }
        return true;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct RectPixels { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr handle,out RectPixels rect);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern int GetClassName(IntPtr handle,StringBuilder name,int length);

    bool Fullscreen(Pixel pos)
    {
        var handle=GetForegroundWindow();
        if (handle==IntPtr.Zero || handle==hwnd || handle==panelHandle || !GetWindowRect(handle,out var r)) return false;
        var name=new StringBuilder(256);
        GetClassName(handle,name,name.Capacity);
        if (name.ToString() is "Progman" or "WorkerW" or "Shell_TrayWnd") return false;
        var screen=Forms.Screen.FromPoint(pos).Bounds;
        return r.Left<=screen.Left && r.Top<=screen.Top &&
               r.Right>=screen.Right && r.Bottom>=screen.Bottom;
    }

    bool PauseForFullscreen(long now, Pixel pos)
    {
        if (now >= nextCheck)
        {
            nextCheck=now+350;
            bool hide=hideFull && Fullscreen(pos);
            if (hide != paused)
            {
                paused=hide;
                image.Opacity=hide ? 0 : 1;
                browser.CoreWebView2.IsMuted=hide;
                timer.Interval=TimeSpan.FromMilliseconds(hide ? 200 : 16);
                if (!hide) { Play("idle",150); previous=0; pointer=pos; }
            }
        }
        return paused;
    }
}
