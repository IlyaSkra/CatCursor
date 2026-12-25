using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

sealed partial class Cat : Window
{
    int petSize = 128, SleepAfter = 12000;
    // Eye height in the standing side view, relative to the full transparent frame.
    const double EyeHeight = 0.47;
    int direction = -1, serial;
    bool sound = true, soft;
    string pose = "idle";
    long until;
    readonly Image image = new() { Stretch = Stretch.Uniform };
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    Forms.NotifyIcon? tray;
    IntPtr hwnd;
    long lastAction, started, previous;
    int buttons;
    double x, y;
    System.Drawing.Point pointer;

    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int index, int value);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after,
        int x, int y, int w, int height, uint flags);

    [STAThread]
    static void Main()
    {
        try { new Application().Run(new Cat()); }
        catch (Exception e) { MessageBox.Show(e.Message, "CatCursor"); }
    }

    void Play(string name, int duration, bool quiet = false)
    {
        pose = name;
        soft = quiet;
        started = lastAction = clock.ElapsedMilliseconds;
        until = started + duration;
        serial++;
    }

    Cat()
    {
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = ShowActivated = false;
        Topmost = true;
        Width = Height = petSize;
        Content = new Grid { Children = { browser, image } };
        Loaded += StartCanvas;
        Loaded += (_, _) => ShowPanel();
        timer.Tick += (_, _) => {
            try { UpdateCat(); }
            catch (Exception ex) { Fail(ex.Message); }
        };
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        hwnd = new WindowInteropHelper(this).Handle;
        // Transparent layered window, tool window, no activation.
        const int style = -20;
        SetWindowLong(hwnd, style, GetWindowLong(hwnd, style) | 0x20 | 0x80 | 0x08000000);
        pointer = Forms.Cursor.Position;
        x = pointer.X + 20;
        y = pointer.Y - Math.Round(petSize * VisualTreeHelper.GetDpi(this).DpiScaleY * EyeHeight);
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Открыть CatCursor", null, (_, _) => ShowPanel());
        menu.Items.Add(new Forms.ToolStripSeparator());
        AddPetMenu(menu);
        var audio = new Forms.ToolStripMenuItem("Звук") { Checked=true, CheckOnClick=true };
        audio.CheckedChanged += (_, _) => sound = audio.Checked;
        menu.Items.Add(audio);
        LinkSwitch(audio);
        menu.Items.Add("Подать голос", null, (_, _) => Play("meow",1100));
        menu.Items.Add("Тихий голос", null, (_, _) => Play("meow",1100,true));
        menu.Items.Add("Порадоваться", null, (_, _) => Play("purr360",2600));
        menu.Items.Add("Потянуться", null, (_, _) => Play("stretch",2800));
        menu.Items.Add("Перекат", null, (_, _) => Play("roll",640));
        menu.Items.Add("Закружиться и упасть", null, (_, _) => Play("spinFall",3600));
        menu.Items.Add("Выход", null, (_, _) => Close());
        tray = new Forms.NotifyIcon {
            Icon = System.Drawing.SystemIcons.Application, Text = "CatCursor",
            ContextMenuStrip = menu, Visible = true
        };
        tray.MouseClick += (_, args) => { if (args.Button == Forms.MouseButtons.Left) ShowPanel(); };
        RestoreOptions();
    }

    void UpdateCat()
    {
        long now = clock.ElapsedMilliseconds;
        if ((!ready || busy) && now-sent > 15000)
        {
            Fail("WebView2 не ответил за 15 с. Этап: " + stage + " (" + pose + ").");
            return;
        }
        if (!ready) return;
        var pos = Forms.Cursor.Position;
        if (PauseForFullscreen(now,pos)) return;
        int w = (int)Math.Round(petSize * VisualTreeHelper.GetDpi(this).DpiScaleX);
        int down = (GetAsyncKeyState(1) < 0 ? 1 : 0) | (GetAsyncKeyState(2) < 0 ? 2 : 0)
            | (GetAsyncKeyState(4) < 0 ? 4 : 0);
        int pressed = down & ~buttons;
        bool press = pressed != 0;
        buttons = down;
        bool hold = PetGesture(pos,w,now,down);
        if (pos != pointer || down != 0 || hold) roaming = false;
        if (press && (down >= 3)) Play("pawBoth",520);
        else if (press) Play(pressed == 1 ? "pawLeft" : "pawRight",420);
        else if ((pose == "sleep" || pose == "lieDown") && pos != pointer) Play("wake",2800);
        if (pos != pointer || down != 0 || hold) lastAction = now;
        pointer = pos;

        var area = Forms.Screen.FromPoint(pos).WorkingArea;
        int tx = pos.X + 20 + w <= area.Right ? pos.X + 20 : pos.X - 20 - w;
        int ty = pos.Y - (int)Math.Round(petSize * VisualTreeHelper.GetDpi(this).DpiScaleY * EyeHeight);
        if (hold) { tx = (int)Math.Round(x); ty = (int)Math.Round(y); }
        else if (autonomous && now >= until && now-lastAction >= 3000)
        {
            if (!roaming)
            {
                roaming = true;
                roamStart = tx;
                roamDistance = (tx + 2*w < area.Right ? 1 : -1) * w;
            }
            double progress = Math.Clamp((now-lastAction-3000)/2200.0,0,1);
            tx = roamStart + (int)Math.Round(roamDistance * progress);
        }
        tx = Math.Clamp(tx, area.Left, Math.Max(area.Left, area.Right - w));
        ty = Math.Clamp(ty, area.Top, Math.Max(area.Top, area.Bottom - w));
        double dx = tx - x, dy = ty - y;
        bool moving = dx * dx + dy * dy > 4;
        if (Math.Abs(dx) > 2) direction = Math.Sign(dx);
        double factor = moving ? 1 - Math.Exp(-(now - previous) / 85.0) : 1;
        previous = now;
        x += dx * factor;
        y += dy * factor;
        SetWindowPos(hwnd, IntPtr.Zero, (int)Math.Round(x), (int)Math.Round(y), 0, 0, 0x15);

        if (now >= until)
        {
            long idle = now-lastAction;
            string next = idle >= SleepAfter+2100 ? "sleep" : idle >= SleepAfter ? "lieDown" :
                roaming && idle >= 5400 ? "sit" :
                dx*dx + dy*dy > 10000 ? "run" : moving ? "walk" : "idle";
            if (pose != next) { pose=next; started=now; serial++; }
        }
        SendFrame(Math.Max(now,started));
    }

    protected override void OnClosed(EventArgs e)
    {
        closed = true;
        panel?.Close();
        timer.Stop();
        browser.Dispose();
        tray?.ContextMenuStrip?.Dispose();
        tray?.Dispose();
        base.OnClosed(e);
    }
}
