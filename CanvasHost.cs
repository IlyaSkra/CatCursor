using System;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

sealed partial class Cat
{
    readonly WebView2 browser = new() { Width=1, Height=1, Visibility=Visibility.Hidden };
    bool busy, ready, closed, failed;
    long sent;
    int lastSerial=-1;
    bool lastHidden;
    string stage = "Загрузка встроенной страницы";
    ulong? localNavigation;

    static string Resource(string name)
    {
        using var stream = typeof(Cat).Assembly.GetManifestResourceStream(name)
            ?? throw new FileNotFoundException(name);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    void Fail(string message)
    {
        if (closed || failed) return;
        failed = true;
        timer.Stop();
        MessageBox.Show(message, "CatCursor");
        Close();
    }

    async void StartCanvas(object sender, RoutedEventArgs args)
    {
        Loaded -= StartCanvas;
        try
        {
            var path = Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData), "CatCursor", "WebView2");
            var options = new CoreWebView2EnvironmentOptions(
                "--autoplay-policy=no-user-gesture-required");
            var env = await CoreWebView2Environment.CreateAsync(null,path,options);
            if (closed) return;
            await browser.EnsureCoreWebView2Async(env);
            if (closed) return;
            var core = browser.CoreWebView2;
            core.Settings.AreHostObjectsAllowed = false;
            core.Settings.IsWebMessageEnabled = true;
            core.WebMessageReceived += (_, e) => {
                using var doc = JsonDocument.Parse(e.WebMessageAsJson);
                var m = doc.RootElement;
                string fit = ReadText(m,"fit");
                if (closed || fit!=coat+"/"+profiles[coat].hat ||
                    !m.TryGetProperty("points",out var points) || points.ValueKind!=JsonValueKind.Array ||
                    points.GetArrayLength()!=20) return;
                var values = new double[20];
                int index=0;
                foreach(var number in points.EnumerateArray()) {
                    if (number.ValueKind!=JsonValueKind.Number || !number.TryGetDouble(out double value)
                        || !double.IsFinite(value) || value is < -.5 or > 1.5) return;
                    values[index++]=value;
                }
                landmarks[fit]=values;
            };
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.NewWindowRequested += (_, e) => e.Handled = true;
            core.PermissionRequested += (_, e) => e.State = CoreWebView2PermissionState.Deny;
            core.NavigationStarting += (_, e) => {
                // Only the initial NavigateToString document may load.
                if (localNavigation.HasValue || e.IsRedirected)
                {
                    e.Cancel = true;
                    return;
                }
                localNavigation = e.NavigationId;
            };
            core.NavigationCompleted += (_, e) => {
                if (closed || failed || e.NavigationId != localNavigation) return;
                if (!e.IsSuccess)
                {
                    string reason = e.WebErrorStatus.ToString();
                    Dispatcher.InvokeAsync(() => Fail(T("Загрузка Canvas: ") + reason));
                    return;
                }
                stage = "Получение первого кадра";
                ready = true;
                lastAction = clock.ElapsedMilliseconds;
            };
            core.ProcessFailed += (_, e) => {
                string reason = e.ProcessFailedKind.ToString();
                Dispatcher.InvokeAsync(() => Fail("WebView2: " + reason));
            };
            core.NavigateToString(Resource("Canvas.html")
                .Replace("/*ORIGINAL*/",Resource("Original.js"))
                .Replace("/*ANIMALS*/",Resource("Animals.js"))
                .Replace("/*WARDROBE*/",Resource("Wardrobe.js"))
                .Replace("/*SOUNDS*/",Resource("Voices.js"))
                .Replace("/*AUDIO*/",Resource("Audio.js")));
            sent = clock.ElapsedMilliseconds;
            timer.Start();
        }
        catch (Exception ex) { Fail(ex.Message); }
    }

    async void SendFrame(long now)
    {
        bool hidden=image.Opacity==0;
        int interval=hidden ? 160 : pose=="sleep" ? 120 :
            (pose is "idle" or "sit") && now-lastAction>900 && !carrying && crouch==0 ? 60 : 30;
        if (closed || failed || busy || (serial==lastSerial && lastHidden==hidden && now-sent<interval)) return;
        lastHidden=hidden;
        lastSerial=serial;
        sent = now;
        busy = true;
        try
        {
            var state = JsonSerializer.Serialize(
                new { name=pose, ms=now-started, direction, id=serial, sound, soft, coat,
                    hat=profiles[coat].hat, neck=profiles[coat].neck, volume, settle, stalk=mode=="hunter",
                    carrying, crouch, wiggle, gazeX, gazeY, hidden, pawSounds });
            var result = await browser.CoreWebView2.ExecuteScriptAsync(
                "(() => { try { return window.bootError || window.renderCat(" + state +
                "); } catch (err) { return String(err.stack || err); } })()");
            if (closed || failed) return;
            string data = JsonSerializer.Deserialize<string>(result)
                ?? throw new InvalidDataException(T("Canvas не вернул изображение."));
            if(hidden && data=="hidden"){busy=false;return;}
            const string prefix = "data:image/png;base64,";
            if (!data.StartsWith(prefix, StringComparison.Ordinal))
                throw new InvalidDataException(data);
            using var input = new MemoryStream(Convert.FromBase64String(data[prefix.Length..]));
            var frame = new BitmapImage();
            frame.BeginInit();
            frame.CacheOption = BitmapCacheOption.OnLoad;
            frame.StreamSource = input;
            frame.EndInit();
            frame.Freeze();
            image.Source = frame;
            stage = "Обновление кадров";
            busy = false;
        }
        catch (Exception ex) { Fail(T(stage) + " (" + pose + "): " + ex.Message); }
    }
}
