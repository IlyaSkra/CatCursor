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
    int lastX=int.MinValue,lastY=int.MinValue;
    System.Drawing.Point pointer;

    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int index, int value);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after,
        int x, int y, int w, int height, uint flags);

    [STAThread]
    static void Main()
    {
        Cat? pet = null;
        try { var app = new Application(); pet = new Cat(); app.Run(pet); }
        catch (Exception e) { MessageBox.Show(e.Message, "CatCursor"); }
        finally
        {
            pet?.RestorePointer();
            if (pet!=null && pet.backupArrow!=IntPtr.Zero)
                MessageBox.Show(pet.pointerMessage, "CatCursor");
        }
    }

    void Play(string name, int duration, bool quiet = false)
    {
        jumping=false;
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
        PreviewMouseLeftButtonDown+=Grab;
        PreviewMouseLeftButtonUp+=(_,e)=>{ if(carrying) { ReleasePet(true); e.Handled=true; } };
        LostMouseCapture+=(_,_)=>ReleasePet(true);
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
        x = pointer.X;
        y = pointer.Y;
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
        RefreshLanguage();
    }

    void UpdateCat()
    {
        long now = clock.ElapsedMilliseconds;
        if ((!ready || busy) && now-sent > 15000)
        {
            Fail(T("WebView2 не ответил за 15 с. Этап: ") + T(stage) + " (" + pose + ").");
            return;
        }
        if (!ready) return;
        var pos = Forms.Cursor.Position;
        if (PauseForFullscreen(now,pos)) { ReleasePet(false); EnableGrab(false); return; }
        int w = (int)Math.Round(petSize * VisualTreeHelper.GetDpi(this).DpiScaleX);
        int down = (GetAsyncKeyState(1) < 0 ? 1 : 0) | (GetAsyncKeyState(2) < 0 ? 2 : 0)
            | (GetAsyncKeyState(4) < 0 ? 4 : 0);
        int pressed = down & ~buttons;
        bool inPanel = !carrying && (choosingFile || PointerInsidePanel(pos));
        MovePet(pos,w,now,down,inPanel);
        image.Opacity = inPanel ? 0 : opacity/100.0;
        bool press = pressed != 0 && !inPanel && !carrying;
        buttons = down;
        bool hold = carrying || (!inPanel && PetGesture(pos,w,now,down));
        if (press) strikeAt = pos;
        if (press && (down >= 3)) Play("pawBoth",520);
        else if (press) Play(pressed == 1 ? "pawLeft" : "pawRight",420);
        else if ((pose == "sleep" || pose == "lieDown") && pos != pointer && !hold) Play("wake",2800);
        if (pos != pointer || down != 0 || hold || inPanel) lastAction = now;
        Hunt(pos,w,now,hold || inPanel || placed || down!=0 || wasInPanel || previous==0);
        FollowPointer(pos,w,now,hold,inPanel,press);
        LookAt(pos,w,now);
        previous = now;
        pointer = pos;
        int left=(int)Math.Round(x),top=(int)Math.Round(y);
        if(!inPanel && (left!=lastX || top!=lastY) &&
           SetWindowPos(hwnd, IntPtr.Zero, left, top, 0, 0, 0x15))
        { lastX=left; lastY=top; }
        SendFrame(Math.Max(now,started));
    }

    protected override void OnClosed(EventArgs e)
    {
        closed = true;
        ReleasePet(false);
        FlushOptions();
        RestorePointer();
        panel?.Close();
        room?.Dispose();
        timer.Stop();
        browser.Dispose();
        tray?.ContextMenuStrip?.Dispose();
        tray?.Dispose();
        base.OnClosed(e);
    }
}
