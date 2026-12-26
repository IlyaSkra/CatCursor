using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Input;

internal sealed class SetupWindow : Window
{
    static readonly Brush Paper=Ink("#FFF4E7"), Muted=Ink("#C8BEC8"), Lilac=Ink("#DAC0F1");
    static Brush Ink(string s) { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(s)); }
    bool busy, complete;
    readonly CheckBox desktop=new CheckBox();
    readonly ProgressBar bar=new ProgressBar();
    readonly TextBlock status=new TextBlock();
    readonly Button primary=new Button(), cancel=new Button();
    readonly TextBlock title=Label(Package.Tr("Установка CatCursor","Install CatCursor"),25,Paper);

    [STAThread]
    static void Main()
    {
        try { new Application().Run(new SetupWindow()); }
        catch(Exception ex) { MessageBox.Show(ex.Message,"CatCursor",MessageBoxButton.OK,MessageBoxImage.Error); }
    }

    static TextBlock Label(string value, double size, Brush color)
    {
        return new TextBlock { Text=value, Foreground=color, FontSize=size, TextWrapping=TextWrapping.Wrap };
    }
    // A small sitting cat on the windowsill from the app's wardrobe screen.
    static UIElement WindowScene()
    {
        var picture=new BitmapImage();
        using(var data=Package.Resource("Window.png"))
        {
            picture.BeginInit();
            picture.CacheOption=BitmapCacheOption.OnLoad;
            picture.DecodePixelWidth=1128;
            picture.StreamSource=data;
            picture.EndInit();
        }
        picture.Freeze();
        var canvas=new Canvas {Width=564,Height=188,Background=new ImageBrush(picture),ClipToBounds=true};
        Action<string,string> shape=(d,color)=>canvas.Children.Add(new Path {
            Data=Geometry.Parse(d), Fill=Ink(color) });
        shape("M210,159 C217,150 331,148 352,158 C353,168 213,169 210,159Z","#58361F28");
        shape("M302,137 C332,130 322,153 343,156 Q366,159 371,147 Q373,141 377,144 C384,156 362,167 340,163 Q314,159 302,152Z","#211F2A");
        shape("M249,78 L246,47 Q246,42 250,44 L269,59 Q279,56 290,59 L309,44 Q313,42 312,49 L309,76 C316,94 304,102 296,106 C299,116 316,122 316,142 Q316,157 302,158 L253,158 Q243,158 247,152 Q249,149 253,149 Q250,124 262,105 Q239,96 249,78Z","#191925");
        shape("M251,53 L262,63 L253,68 Z M306,53 L295,63 L305,68 Z","#945A61");
        shape("M257,82 Q262,76 269,81 Q267,91 261,89 Q257,88 257,82 Z M288,81 Q296,76 300,82 Q298,91 292,89 Q287,87 288,81Z","#FFCA68");
        shape("M262,79 Q265,82 263,89 Q260,86 262,79 M293,79 Q296,82 294,89 Q291,86 293,79","#191925");
        shape("M275,91 Q279,89 282,91 L279,94 Z","#F5BAAE");
        shape("M259,105 Q278,110 298,104 L301,111 Q281,118 258,112Z","#C85E50");
        shape("M274,115 a5,5 0 1,0 10,0 a5,5 0 1,0 -10,0","#FFD587");
        shape("M264,127 Q266,148 263,156 L260,156 Q264,145 264,127 M281,129 Q280,146 285,156 L282,156 Q277,151 281,129","#444052");
        return new Viewbox { Child=canvas, Stretch=Stretch.Uniform, HorizontalAlignment=HorizontalAlignment.Stretch };
    }
    static void StyleButton(Button b,string text,bool main)
    {
        b.Content=text;
        b.MinWidth=main?148:92;
        b.Height=39;
        b.Padding=new Thickness(15,0,15,0);
        b.FontSize=15;
        b.FontWeight=FontWeights.SemiBold;
        b.Cursor=Cursors.Hand;
        b.Background=main?Lilac:Ink("#403940");
        b.Foreground=main?Ink("#221B29"):Paper;
        var frame=new FrameworkElementFactory(typeof(Border));
        frame.SetValue(Border.CornerRadiusProperty,new CornerRadius(7));
        frame.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
        frame.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
        var content=new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
        content.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        frame.AppendChild(content);
        b.Template=new ControlTemplate(typeof(Button)) { VisualTree=frame };
        b.MouseEnter+=delegate { b.Background=main?Ink("#EAD6FC"):Ink("#524853"); };
        b.MouseLeave+=delegate { b.Background=main?Lilac:Ink("#403940"); };
        b.IsEnabledChanged+=delegate { b.Opacity=b.IsEnabled ? 1 : .55; };
    }
    internal SetupWindow()
    {
        Title="CatCursor 5.4";
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        ResizeMode=ResizeMode.CanMinimize;
        SizeToContent=SizeToContent.Height;
        MaxHeight=SystemParameters.WorkArea.Height;
        Width=Math.Min(580,SystemParameters.WorkArea.Width);
        FontFamily=new FontFamily("Segoe UI");
        FontSize=15;
        Background=Ink("#242224");
        UseLayoutRounding=true;
        var page=new StackPanel();
        Content=new ScrollViewer {Content=page,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        page.Children.Add(WindowScene());
        var body=new StackPanel { Margin=new Thickness(26,18,26,22) };
        page.Children.Add(body);
        var header=new DockPanel();
        var version=Label("5.4.0   ·   x64",14,Muted);
        version.VerticalAlignment=VerticalAlignment.Center;
        DockPanel.SetDock(version,Dock.Right);
        header.Children.Add(version);
        title.FontWeight=FontWeights.SemiBold;
        header.Children.Add(title);
        body.Children.Add(header);
        var location=Label(Package.Home,14,Muted);
        location.Margin=new Thickness(0,6,0,17);
        body.Children.Add(location);
        desktop.Content=Package.Tr("Создать ярлык на рабочем столе","Create a desktop shortcut");
        desktop.Foreground=Paper;
        desktop.IsChecked=true;
        desktop.VerticalContentAlignment=VerticalAlignment.Center;
        desktop.Padding=new Thickness(6,0,0,0);
        body.Children.Add(desktop);
        bar.Height=6;
        bar.BorderThickness=new Thickness(0);
        bar.Foreground=Lilac;
        bar.Background=Ink("#49424C");
        bar.Visibility=Visibility.Collapsed;
        body.Children.Add(bar);
        status.TextWrapping=TextWrapping.Wrap;
        status.MinHeight=43;
        status.Margin=new Thickness(0,13,0,16);
        status.FontSize=14;
        status.Foreground=Muted;
        status.Text=Package.Tr("Только для вашей учётной записи. Ярлык появится в меню «Пуск».\nДля работы нужен Microsoft Edge WebView2 Runtime.","Install for this account only. A shortcut will appear in the Start menu.\nMicrosoft Edge WebView2 Runtime is required.");
#if LITE
        status.Text=Package.Tr("Для этой версии нужны .NET Desktop Runtime 8 (x64) и WebView2. Установка только для текущего пользователя.",
            "This build requires .NET Desktop Runtime 8 (x64) and WebView2. Installs for the current account only.");
#endif
        body.Children.Add(status);
        var web=Label("",14,Lilac);
        web.Margin=new Thickness(0,0,0,14);
        var link=new System.Windows.Documents.Hyperlink(
            new System.Windows.Documents.Run(Package.Tr("Открыть страницу WebView2 на сайте Microsoft","Get WebView2 from Microsoft"))) {Foreground=Lilac};
        link.Click+=delegate {
            try { Process.Start(new ProcessStartInfo("https://developer.microsoft.com/microsoft-edge/webview2/#download-section") {UseShellExecute=true}); }
            catch(Exception error) { MessageBox.Show(this,error.Message,"WebView2"); }
        };
        web.Inlines.Add(link);
        body.Children.Add(web);
        Activated+=delegate { web.Visibility=Package.HasWebView() ? Visibility.Collapsed : Visibility.Visible; };
        var row=new StackPanel {Orientation=Orientation.Horizontal, HorizontalAlignment=HorizontalAlignment.Right};
        StyleButton(cancel,Package.Tr("Отмена","Cancel"),false);
        StyleButton(primary,Package.Tr("Установить","Install"),true);
        cancel.Margin=new Thickness(0,0,10,0);
        cancel.Click+=delegate { Close(); };
        primary.Click+=Install;
        primary.IsDefault=true;
        cancel.IsCancel=true;
        row.Children.Add(cancel);
        row.Children.Add(primary);
        body.Children.Add(row);
        Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e) { e.Cancel=busy; };
    }

    async void Install(object sender,RoutedEventArgs args)
    {
        if(busy) return;
        if(complete)
        {
            if(!Package.HasWebView() && MessageBox.Show(this,
                Package.Tr("Не удалось найти WebView2 Runtime. Для работы CatCursor он должен быть установлен. Всё равно открыть приложение?","WebView2 Runtime was not found. CatCursor needs it to run. Open the app anyway?"),
                "CatCursor",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes) return;
            try
            {
                Process.Start(new ProcessStartInfo(Package.Exe) {WorkingDirectory=Package.Home,UseShellExecute=false});
                Close();
            }
            catch(Exception ex) { MessageBox.Show(this,ex.Message,"CatCursor"); }
            return;
        }
        bool shortcut=desktop.IsChecked==true;
        busy=true;
        cancel.IsEnabled=primary.IsEnabled=false;
        desktop.Visibility=Visibility.Collapsed;
        bar.Visibility=Visibility.Visible;
        bar.Value=0;
        title.Text=Package.Tr("Устанавливаю CatCursor","Installing CatCursor");
        status.Text=Package.Tr("Распаковываю файлы…","Unpacking files…");
        var progress=new Progress<int>(delegate(int n) {
            if(!busy) return;
            bar.Value=n;
            status.Text=n>=95 ? Package.Tr("Создаю ярлыки…","Creating shortcuts…") : n>=88 ? Package.Tr("Проверяю файлы…","Checking files…") : Package.Tr("Распаковываю файлы…  ","Unpacking files…  ") + n + "%";
        });
        try
        {
            await Task.Run(()=>Package.Install(shortcut,progress));
            complete=true;
            title.Text=Package.Tr("CatCursor установлен","CatCursor is installed");
            status.Text=Package.Tr("После запуска ищите CatCursor рядом с часами. Чтобы открыть настройки, нажмите на значок питомца.","Click the CatCursor icon in your system tray to open settings.");
            if(!Package.HasWebView()) status.Text=Package.Tr("Не удалось найти Microsoft Edge WebView2 Runtime. Перед запуском установите Evergreen Runtime.","Microsoft Edge WebView2 Runtime was not found. Install the Evergreen Runtime before opening CatCursor.");
            primary.Content=Package.Tr("Запустить CatCursor","Open CatCursor");
            cancel.Content=Package.Tr("Закрыть","Close");
            primary.IsDefault=false;
        }
        catch(Exception ex)
        {
            title.Text=Package.Tr("Установка не завершена","Setup did not finish");
            desktop.Visibility=Visibility.Visible;
            status.Text=ex.Message;
            primary.Content=Package.Tr("Повторить","Retry");
        }
        finally
        {
            bar.Visibility=Visibility.Collapsed;
            busy=false;
            cancel.IsEnabled=primary.IsEnabled=true;
            if(complete) cancel.Focus();
        }
    }
}
