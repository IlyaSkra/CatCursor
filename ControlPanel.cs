using System;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

sealed partial class Cat
{
    Window? panel;
    WebView2? room;
    IntPtr panelHandle;
    bool roomReady;
    string settingsError="";
    int tab;
    static readonly string[] TabTitles={"Питомец","Гардероб","Курсор","Настройки"};
    readonly Button[] tabs=new Button[TabTitles.Length];
    static SolidColorBrush BrushOf(string hex) => new((Color)ColorConverter.ConvertFromString(hex));

    bool PointerInsidePanel(System.Drawing.Point p) => panel?.IsVisible==true &&
        GetForegroundWindow()==panelHandle && GetWindowRect(panelHandle,out var r) &&
        p.X>=r.Left && p.X<r.Right && p.Y>=r.Top && p.Y<r.Bottom;

    void ShowPanel()
    {
        if(closed) return;
        if(panel==null) BuildPanel();
        if(panel!.WindowState==WindowState.Minimized) panel.WindowState=WindowState.Normal;
        panel.Show();
        panel.Activate();
        SyncPanel();
    }

    void SelectTab(int index)
    {
        tab=index;
        for(int i=0;i<tabs.Length;i++)
        {
            tabs[i].Foreground=BrushOf(i==tab ? "#FFF6ED" : "#B6AFB9");
            tabs[i].BorderBrush=i==tab ? BrushOf("#D3A7E9") : Brushes.Transparent;
        }
        SyncPanel();
    }

    void BuildPanel()
    {
        var frame=new DockPanel();
        panel=new Window {
            Title="CatCursor",Width=860,Height=Math.Min(608,SystemParameters.WorkArea.Height),
            MinWidth=640,MinHeight=430,WindowStartupLocation=WindowStartupLocation.CenterScreen,
            WindowStyle=WindowStyle.None, ResizeMode=ResizeMode.CanResize,
            Background=BrushOf("#242224"),Content=frame,UseLayoutRounding=true
        };
        WindowChrome.SetWindowChrome(panel,new WindowChrome {
            CaptionHeight=0,ResizeBorderThickness=new Thickness(5),GlassFrameThickness=new Thickness(0),
            CornerRadius=new CornerRadius(0),UseAeroCaptionButtons=false });
        var bar=new DockPanel { Height=50,Background=BrushOf("#201F21"),LastChildFill=false };
        DockPanel.SetDock(bar,Dock.Top);
        frame.Children.Add(bar);
        void Zoom() => panel.WindowState=panel.WindowState==WindowState.Normal ?
            WindowState.Maximized : WindowState.Normal;
        bar.MouseLeftButtonDown+=(_,e)=>{
            if(e.ClickCount==2) Zoom();
            else if(e.LeftButton==MouseButtonState.Pressed) panel.DragMove();
        };
        var brand=new StackPanel { Orientation=Orientation.Horizontal, Margin=new Thickness(17,0,15,0) };
        brand.Children.Add(new System.Windows.Shapes.Path {
            Data=Geometry.Parse("M2,3 L9,7 Q13,6 17,7 L24,3 L23,16 Q13,28 3,16 Z M7,12 L10,12 L10,15 L7,15 Z M16,12 L19,12 L19,15 L16,15 Z"),
            Fill=BrushOf("#F6E2CE"),Width=27,Height=26,VerticalAlignment=VerticalAlignment.Center });
        brand.Children.Add(new TextBlock { Text="CatCursor", Foreground=BrushOf("#FFF6ED"),
            FontSize=18,FontWeight=FontWeights.SemiBold,Margin=new Thickness(7,0,0,0),
            VerticalAlignment=VerticalAlignment.Center });
        bar.Children.Add(brand);
        for(int i=0;i<tabs.Length;i++)
        {
            int target=i;
            var b=tabs[i]=new Button { Content=T(TabTitles[i]),FontSize=15,FontWeight=FontWeights.Medium,
                BorderThickness=new Thickness(0,0,0,3),Background=Brushes.Transparent,
                Margin=new Thickness(9,2,9,0),Padding=new Thickness(2,0,2,0), Cursor=Cursors.Hand };
            b.Click+=(_,_)=>SelectTab(target);
            bar.Children.Add(b);
        }
        void Caption(string glyph,string hint,Action action)
        {
            var b=new Button { Content=glyph,ToolTip=T(hint), Width=40,Foreground=BrushOf("#F6F0EA"),
                Background=Brushes.Transparent,BorderThickness=new Thickness(0),FontFamily=new FontFamily("Segoe MDL2 Assets"),
                FontSize=12 };
            captions[b]=hint;
            b.Click+=(_,_)=>action();
            DockPanel.SetDock(b,Dock.Right);
            bar.Children.Add(b);
        }
        Caption("\uE8BB","Скрыть в трей",()=>panel.Hide());
        Caption("\uE922","Изменить размер окна",Zoom);
        Caption("\uE921","Свернуть",()=>panel.WindowState=WindowState.Minimized);
        room=new WebView2 { DefaultBackgroundColor=System.Drawing.Color.FromArgb(36,34,36) };
        frame.Children.Add(room);
        panel.SourceInitialized+=(_,_)=>panelHandle=new WindowInteropHelper(panel).Handle;
        panel.Closing+=(_,e)=>{ if(!closed) { e.Cancel=true; panel.Hide(); } };
        panel.IsVisibleChanged+=(_,_)=>SendVisibility();
        panel.StateChanged+=(_,_)=>SendVisibility();
        panel.Loaded+=OpenRoom;
        SelectTab(0);
    }

    void SendVisibility()
    {
        if(!roomReady || closed || panel==null) return;
        Post(new { type="visibility",show=panel.IsVisible && panel.WindowState!=WindowState.Minimized });
    }

    void Post(object payload)
    {
        if(!roomReady || closed || room?.CoreWebView2==null) return;
        room.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(payload));
    }
    void SyncPanel()
    {
        if(roomReady && !closed) Post(new { type="state",state=Snapshot(),tab,
            pointerStyle,pointerMessage,error=settingsError,systemLanguage });
    }

    async void OpenRoom(object sender,RoutedEventArgs args)
    {
        panel!.Loaded-=OpenRoom;
        try
        {
            string dir=Path.Combine(Path.GetDirectoryName(Prefs)!,"Room");
            var env=await CoreWebView2Environment.CreateAsync(userDataFolder:dir);
            if(closed) return;
            await room!.EnsureCoreWebView2Async(env);
            if(closed) return;
            var core=room.CoreWebView2;
            core.Settings.AreHostObjectsAllowed=false;
            core.Settings.IsWebMessageEnabled=true;
            core.Settings.AreDefaultContextMenusEnabled=false;
            core.Settings.AreDevToolsEnabled=false;
            core.Settings.IsZoomControlEnabled=false;
            core.NewWindowRequested+=(_,e)=>e.Handled=true;
            core.PermissionRequested+=(_,e)=>e.State=CoreWebView2PermissionState.Deny;
            bool initial=true;
            core.NavigationStarting+=(_,e)=>{ e.Cancel=!initial || e.IsRedirected; initial=false; };
            core.WebMessageReceived+=(_,e)=>{
                string message=e.WebMessageAsJson;
                Dispatcher.InvokeAsync(()=>HandlePanel(message));
            };
            core.NavigationCompleted+=(_,e)=>{
                if(closed) return;
                if(!e.IsSuccess) {
                    string why=e.WebErrorStatus.ToString();
                    Dispatcher.InvokeAsync(()=>Fail(T("Окно CatCursor: ")+why));
                    return;
                }
                roomReady=true;
                LoadPointers();
                SyncPanel();
                SendVisibility();
                using var input=typeof(Cat).Assembly.GetManifestResourceStream("Window.png");
                if(input==null) return;
                using var png=new MemoryStream();
                input.CopyTo(png);
                string data=Convert.ToBase64String(png.ToArray());
                const int chunk=128*1024;
                for(int i=0;i<data.Length;i+=chunk)
                    Post(new {type="art",part=data.Substring(i,Math.Min(chunk,data.Length-i)),last=i+chunk>=data.Length});
            };
            core.NavigateToString(Resource("Room.html")
                .Replace("/*STYLE*/",Resource("Room.css"))
                .Replace("/*ORIGINAL*/",Resource("Original.js"))
                .Replace("/*ANIMALS*/",Resource("Animals.js"))
                .Replace("/*WARDROBE*/",Resource("Wardrobe.js"))
                .Replace("/*LANGUAGE*/",Resource("Language.js").Replace("/*ENGLISH*/",Resource("English.json")))
                .Replace("/*PANEL*/",Resource("Room.js")));
        }
        catch(Exception ex) { Fail(T("Окно CatCursor: ")+ex.Message); }
    }

    void HandlePanel(string message)
    {
        if(closed || message.Length>2048) return;
        using var doc=JsonDocument.Parse(message);
        var m=doc.RootElement;
        if(m.ValueKind!=JsonValueKind.Object) return;
        string key=ReadText(m,"key");
        switch(ReadText(m,"type"))
        {
            case "choose":
                foreach(var p in choices) if(p.key==key) p.menu.PerformClick();
                return;
            case "profile": SetProfile(key,m); break;
            case "openCursor": ChooseCursorFile(true,key); return;
            case "saveCursor": ChooseCursorFile(false,key); return;
            case "pointer":
                if(tab==2 && panel?.IsVisible==true) ChangePointer(key);
                return;
            case "settings":
                ReadLanguage(m);
                petSize=Number(m,"size",petSize,80,208);
                Width=Height=petSize;
                SleepAfter=Number(m,"seconds",SleepAfter/1000,6,60)*1000;
                followSpeed=Number(m,"followSpeed",followSpeed,40,200);
                gap=Number(m,"gap",gap,4,48);
                SetMode(ReadText(m,"mode",mode));
                volume=Number(m,"volume",volume,0,100);
                weather=ValidWeather(ReadText(m,"weather",weather));
                ReadPetOptions(m);
                foreach(var (field,index) in new[]{("hideFull",0),("sound",1)})
                    if(m.TryGetProperty(field,out var toggle) && toggle.ValueKind is JsonValueKind.True or JsonValueKind.False)
                        switches[index].Checked=toggle.GetBoolean();
                break;
            case "action":
                if(key=="meow") Play("meow",1100);
                else if(key=="purr360") Play("purr360",2600);
                else if(key=="roll") Play("roll",1280);
                return;
            case "home": SelectTab(0); return;
            case "hide": panel?.Hide(); return;
            case "exit": Close(); return;
            default: return;
        }
        SaveOptions();
        SyncPanel();
    }
}
