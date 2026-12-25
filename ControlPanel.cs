using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;

sealed partial class Cat
{
    readonly List<(string key,string label,Forms.ToolStripMenuItem menu)> choices = new();
    readonly List<Forms.ToolStripMenuItem> switches = new();
    readonly List<CheckBox> boxes = new();
    readonly List<(Button button,Image icon)> cards = new();
    readonly TextBlock selection = new() { FontSize=20, FontWeight=FontWeights.SemiBold };
    readonly TextBlock status = new() { TextWrapping=TextWrapping.Wrap, FontSize=12 };
    Window? panel;
    bool restoring = true;
    static readonly string Prefs = Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData),"CatCursor","options.json");

    void LinkSwitch(Forms.ToolStripMenuItem item)
    {
        switches.Add(item);
        item.CheckedChanged += (_,_) => { SyncPanel(); SaveOptions(); };
    }

    void RestoreOptions()
    {
        try
        {
            if (!File.Exists(Prefs)) return;
            using var doc = JsonDocument.Parse(File.ReadAllText(Prefs));
            var root = doc.RootElement;
            string? chosen = root.GetProperty("coat").GetString();
            foreach (var p in choices) if (p.key == chosen) p.menu.PerformClick();
            petSize = Math.Clamp(root.GetProperty("size").GetInt32(),80,208);
            Width=Height=petSize;
            SleepAfter = Math.Clamp(root.GetProperty("seconds").GetInt32(),6,60)*1000;
            foreach (var (name,index) in new[]{("walk",0),("hideFull",1),("sound",2)})
                switches[index].Checked=root.GetProperty(name).GetBoolean();
        }
        catch (Exception) { status.Text="Не удалось прочитать сохранённые настройки."; }
        finally { restoring=false; }
    }

    void SaveOptions()
    {
        if (restoring || closed) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Prefs)!);
            File.WriteAllText(Prefs, JsonSerializer.Serialize(new {
                coat, size=petSize, seconds=SleepAfter/1000, walk=autonomous, hideFull, sound
            }));
            status.Text="Настройки сохранены";
        }
        catch (Exception) { status.Text="Настройки действуют только до выхода."; }
    }

    static SolidColorBrush Ink(string hex) =>
        new((Color)ColorConverter.ConvertFromString(hex));

    void SyncPanel()
    {
        for (int i=0;i<cards.Count;i++)
        {
            bool active=choices[i].key==coat;
            var b=cards[i].button;
            b.Background=Ink(active ? "#FFF0C4" : "#FFFFFF");
            b.BorderBrush=Ink(active ? "#C27B00" : "#DEDFE4");
            b.BorderThickness=new Thickness(active ? 2 : 1);
            if (active) selection.Text=choices[i].label;
        }
        for(int i=0;i<boxes.Count;i++) boxes[i].IsChecked=switches[i].Checked;
    }

    async void LoadPortraits()
    {
        for(int i=0;i<cards.Count && !closed;i++)
        {
            try
            {
                string arg=JsonSerializer.Serialize(choices[i].key);
                var result=await browser.CoreWebView2.ExecuteScriptAsync("window.petPortrait("+arg+")");
                if (closed) return;
                var png=JsonSerializer.Deserialize<string>(result);
                const string prefix="data:image/png;base64,";
                if (png==null || !png.StartsWith(prefix,StringComparison.Ordinal)) continue;
                using var stream=new MemoryStream(Convert.FromBase64String(png[prefix.Length..]));
                cards[i].icon.Source = new PngBitmapDecoder(stream, BitmapCreateOptions.None,
                    BitmapCacheOption.OnLoad).Frames[0];
            }
            catch (Exception) { if (!closed) status.Text="Можно выбрать питомца по имени."; }
        }
    }

    void ShowPanel()
    {
        if (closed) return;
        if (panel==null) BuildPanel();
        panel!.Show();
        panel.WindowState=WindowState.Normal;
        panel.Activate();
    }

    void BuildPanel()
    {
        var body=new StackPanel { Margin=new Thickness(22,18,22,18) };
        panel=new Window {
            Title="CatCursor", Width=560, MinWidth=460, Height=635,
            MaxHeight=SystemParameters.WorkArea.Height, WindowStartupLocation=WindowStartupLocation.CenterScreen,
            Background=Ink("#F6F6F8"), Foreground=Ink("#242433"), FontSize=14,
            Content=new ScrollViewer { Content=body, VerticalScrollBarVisibility=ScrollBarVisibility.Auto }
        };
        panel.Closing += (_,e) => { if (!closed) { e.Cancel=true; panel.Hide(); } };
        body.Children.Add(new TextBlock { Text="МОЙ ПИТОМЕЦ", FontSize=11,
            FontWeight=FontWeights.Bold, Foreground=Ink("#6A637B") });
        body.Children.Add(selection);
        var gallery=new UniformGrid { Columns=4, Margin=new Thickness(-4,10,-4,10) };
        body.Children.Add(gallery);
        foreach (var p in choices)
        {
            var content=new StackPanel();
            var icon=new Image { Width=68, Height=62 };
            content.Children.Add(icon);
            string label=p.key switch { "black"=>"Чёрный кот", "orange"=>"Рыжий кот",
                "dog"=>"Собака", "hamster"=>"Хомяк", _=>p.label };
            content.Children.Add(new TextBlock { Text=label, FontSize=12, TextAlignment=TextAlignment.Center });
            var card=new Button { Content=content, Height=94, Margin=new Thickness(4), ToolTip=p.label };
            card.Click += (_,_) => p.menu.PerformClick();
            gallery.Children.Add(card);
            cards.Add((card,icon));
        }
        var voice=new Button { Content="Подать голос", Margin=new Thickness(4),
            Background=Ink("#E8E4F8"), BorderBrush=Ink("#C6BDE9"), FontSize=12 };
        voice.Click += (_,_) => Play("meow",1100);
        gallery.Children.Add(voice);
        void AddSlider(string title,int min,int max,int step,int current,string unit,Action<int> change)
        {
            var row=new DockPanel { Margin=new Thickness(0,5,0,7) };
            var value=new TextBlock { Width=70, TextAlignment=TextAlignment.Right, Text=current+unit };
            DockPanel.SetDock(value,Dock.Right);
            row.Children.Add(value);
            row.Children.Add(new TextBlock { Width=142, Text=title });
            var slider=new Slider { Minimum=min,Maximum=max,TickFrequency=step,
                IsSnapToTickEnabled=true, Value=current, IsMoveToPointEnabled=true };
            slider.ValueChanged += (_,e) => {
                int n=(int)Math.Round(e.NewValue);
                value.Text=n+unit;
                change(n);
                SaveOptions();
            };
            row.Children.Add(slider);
            body.Children.Add(row);
        }
        AddSlider("Размер",80,208,8,petSize,"",n=>{petSize=n; Width=Height=n;});
        AddSlider("До сна",6,60,1,SleepAfter/1000," с",n=>SleepAfter=n*1000);
        foreach (var option in switches)
        {
            var box=new CheckBox { Content=option.Text, Margin=new Thickness(0,5,0,5),
                VerticalContentAlignment=VerticalAlignment.Center };
            box.Click += (_,_) => option.Checked=box.IsChecked==true;
            body.Children.Add(box);
            boxes.Add(box);
        }
        body.Children.Add(new TextBlock { Text="Погладить питомца — зажми Shift и проведи мышью по спинке.",
            TextWrapping=TextWrapping.Wrap, Foreground=Ink("#565366"), FontSize=13, Margin=new Thickness(0,10,0,14) });
        var bottom=new DockPanel();
        var hide=new Button { Content="Скрыть окно", Padding=new Thickness(14,7,14,7),
            Background=Ink("#423765"), Foreground=Brushes.White, BorderThickness=new Thickness(0) };
        hide.Click += (_,_) => panel.Hide();
        var quit=new Button { Content="Выйти", Padding=new Thickness(10,7,10,7), Margin=new Thickness(0,0,8,0) };
        quit.Click += (_,_) => Close();
        DockPanel.SetDock(hide,Dock.Right);
        DockPanel.SetDock(quit,Dock.Right);
        bottom.Children.Add(hide);
        bottom.Children.Add(quit);
        if (status.Text.Length==0) status.Text="Изменения сохраняются автоматически";
        status.VerticalAlignment=VerticalAlignment.Center;
        bottom.Children.Add(status);
        body.Children.Add(bottom);
        SyncPanel();
        if (ready) LoadPortraits();
    }
}
