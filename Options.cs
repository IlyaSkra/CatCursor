using System;
using System.IO;
using System.Collections.Generic;
using System.Text.Json;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

sealed partial class Cat
{
    sealed record Profile(string name,string hat="",string neck="",string nature="playful",bool renamed=false);
    string Nature => profiles[coat].nature;
    bool sleepAtBar=true;
    bool pawSounds=true;
    int opacity=100;
    readonly Dictionary<string,Profile> profiles = new() {
        ["black"]=new("Уголёк"), ["orange"]=new("Рыжик"), ["dog"]=new("Бублик"),
        ["pug"]=new("Пончик"), ["dachshund"]=new("Ириска"),
        ["hamster"]=new("Семечко"), ["rabbit"]=new("Снежок")
    };
    readonly List<(string key,string label,Forms.ToolStripMenuItem menu)> choices = new();
    readonly List<Forms.ToolStripMenuItem> switches = new();
    readonly List<(string key,Forms.ToolStripMenuItem item)> modeItems = new();
    string mode="hunter";
    int gap=12;
    void SetMode(string choice)
    {
        if(choice is not ("hunter" or "companion" or "free")) return;
        if (choice!=mode) lastAction=clock.ElapsedMilliseconds;
        mode=choice;
        foreach(var entry in modeItems) entry.item.Checked=entry.key==mode;
    }
    int volume=65, followSpeed=100;
    string weather="auto";
    bool restoring=true, pending;
    static readonly string Prefs=Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData),"CatCursor","options-v5.json");
    readonly DispatcherTimer writer=new() { Interval=TimeSpan.FromMilliseconds(300) };

    void LinkSwitch(Forms.ToolStripMenuItem item)
    {
        switches.Add(item);
        item.CheckedChanged += (_,_) => { SyncPanel(); SaveOptions(); };
    }

    static string ReadText(JsonElement input,string key,string fallback="")
        => input.ValueKind==JsonValueKind.Object && input.TryGetProperty(key,out var v)
            && v.ValueKind==JsonValueKind.String ? v.GetString() ?? fallback : fallback;

    static int Number(JsonElement input,string key,int fallback,int low,int high)
        => input.TryGetProperty(key,out var v) && v.ValueKind==JsonValueKind.Number && v.TryGetInt32(out int n)
            ? Math.Clamp(n,low,high) : fallback;

    static string ValidHat(string s) => s is "santa" or "knit" or "crown" or "witch" or "frog" or "pumpkin" ? s : "";
    static string ValidNeck(string s) => s is "bow" or "bell" or "scarf" or "bandana" or "sailor" or "bat" ? s : "";
    static string ValidWeather(string s) => s is "rain" or "snow" or "clear" ? s : "auto";

    void SetProfile(string key,JsonElement input)
    {
        if (!profiles.TryGetValue(key,out var old)) return;
        string name=ReadText(input,"name",old.name).Trim();
        if(name.Length is <1 or >24 || name.Contains('\n') || name.Contains('\r')) name=old.name;
        string nature=ReadText(input,"nature",old.nature);
        if(nature is not ("lazy" or "playful" or "clingy")) nature=old.nature;
        profiles[key]=new Profile(name,ValidHat(ReadText(input,"hat",old.hat)),
            ValidNeck(ReadText(input,"neck",old.neck)),nature,old.renamed || name!=old.name ||
              (input.ValueKind==JsonValueKind.Object && input.TryGetProperty("renamed",out var renamed) && renamed.ValueKind==JsonValueKind.True));
    }

    object Snapshot() => new { coat,profiles, size=petSize,seconds=SleepAfter/1000,
        mode,gap,hideFull,sound,volume,followSpeed,weather,sleepAtBar,language,pawSounds,opacity };

    void ReadPetOptions(JsonElement input)
    {
        opacity=Number(input,"opacity",opacity,20,100);
        if(input.TryGetProperty("pawSounds",out var taps) &&
           taps.ValueKind is JsonValueKind.True or JsonValueKind.False)
            pawSounds=taps.GetBoolean();
        if(input.TryGetProperty("sleepAtBar",out var value) &&
           value.ValueKind is JsonValueKind.True or JsonValueKind.False)
            sleepAtBar=value.GetBoolean();
    }

    void RestoreOptions()
    {
        writer.Tick+=(_,_)=>FlushOptions();
        try
        {
            var file=File.Exists(Prefs)?Prefs:Path.Combine(Path.GetDirectoryName(Prefs)!,"options.json");
            if (!File.Exists(file)) return;
            using var doc=JsonDocument.Parse(File.ReadAllText(file));
            var root=doc.RootElement;
            if(root.ValueKind!=JsonValueKind.Object) return;
            ReadLanguage(root);
            if(root.TryGetProperty("profiles",out var map) && map.ValueKind==JsonValueKind.Object)
                foreach(var p in map.EnumerateObject()) SetProfile(p.Name,p.Value);
            foreach(var p in choices) if(p.key==ReadText(root,"coat")) p.menu.PerformClick();
            petSize=Number(root,"size",128,80,208);
            Width=Height=petSize;
            SleepAfter=Number(root,"seconds",12,6,60)*1000;
            volume=Number(root,"volume",65,0,100);
            followSpeed=Number(root,"followSpeed",100,40,200);
            weather=ValidWeather(ReadText(root,"weather"));
            ReadPetOptions(root);
            SetMode(ReadText(root,"mode","hunter"));
            gap=Number(root,"gap",12,4,48);
            foreach(var (key,index) in new[]{("hideFull",0),("sound",1)})
                if(root.TryGetProperty(key,out var flag) && flag.ValueKind is JsonValueKind.True or JsonValueKind.False)
                    switches[index].Checked=flag.GetBoolean();
        }
        catch(Exception) { settingsError="Не удалось прочитать настройки"; }
        finally { restoring=false; }
    }

    void SaveOptions()
    {
        if(restoring || closed) return;
        pending=true;
        writer.Stop();
        writer.Start();
    }

    void FlushOptions()
    {
        writer.Stop();
        if(!pending) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Prefs)!);
            File.WriteAllText(Prefs+".tmp",JsonSerializer.Serialize(Snapshot()));
            File.Move(Prefs+".tmp",Prefs,true);
            pending=false;
            if(settingsError!="") { settingsError=""; SyncPanel(); }
        }
        catch(Exception) { settingsError="Настройки действуют до выхода"; SyncPanel(); }
    }
}
