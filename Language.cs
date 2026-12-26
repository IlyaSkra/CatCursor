using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Windows.Controls;
using Forms=System.Windows.Forms;

sealed partial class Cat
{
    static readonly string systemLanguage=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="ru" ? "ru" : "en";
    static string language="auto";
    static readonly Dictionary<string,string> english=JsonSerializer.Deserialize<Dictionary<string,string>>(Resource("English.json"))!;
    internal static string T(string text) =>
        (language=="auto" ? systemLanguage : language)=="en" && english.TryGetValue(text,out var translation)
        ? translation : text;
    readonly Dictionary<Forms.ToolStripItem,string> menuTexts=new();
    readonly Dictionary<Button,string> captions=new();

    void RefreshLanguage()
    {
        void Update(Forms.ToolStripItemCollection group)
        {
            foreach(Forms.ToolStripItem item in group)
            {
                if(item is not Forms.ToolStripMenuItem entry) continue;
                menuTexts.TryAdd(entry,entry.Text??"");
                entry.Text=T(menuTexts[entry]);
                if(entry.HasDropDownItems) Update(entry.DropDownItems);
            }
        }
        if(tray?.ContextMenuStrip!=null) Update(tray.ContextMenuStrip.Items);
        for(int i=0;i<tabs.Length;i++)
            if(tabs[i]!=null)tabs[i].Content=T(TabTitles[i]);
        foreach(var pair in captions)pair.Key.ToolTip=T(pair.Value);
    }

    void ReadLanguage(JsonElement data)
    {
        var value=ReadText(data,"language",language);
        if(value==language || value is not ("auto" or "ru" or "en"))return;
        language=value;
        pointerMessage="";
        RefreshLanguage();
    }
}
