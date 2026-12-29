using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace SqlAssist.Ssms22.UI;

/// <summary>交給 WPF 之前先試載字型；本擴充建立 <see cref="FontFamily"/> 只走這裡。</summary>
/// <remarks>
/// WPF 的備援清單只跳過「沒安裝」的字族。登記著卻打不開的字族會在量測文字時擲出例外，
/// 而量測由派送佇列呼叫，沒有人接得到，症狀是整個 SSMS 關閉。Windows Terminal 更新之後還沒重新啟動時，
/// 它分享給系統的 Cascadia Mono 就會落在這個狀態。
///
/// 這個型別不參照 VS SDK，純 WPF 測試才能直接編譯它；失敗留在 <see cref="Failures"/>，由套件寫進紀錄。
/// </remarks>
internal static class SqlFonts
{
    /// <summary>自製介面用到的樣式。同一個字族的每一種樣式各是一個檔案，只試一般體會漏掉打不開的粗體。</summary>
    private static readonly (FontStyle Style, FontWeight Weight)[] Faces =
    {
        (FontStyles.Normal, FontWeights.Normal),
        (FontStyles.Normal, FontWeights.SemiBold),
        (FontStyles.Normal, FontWeights.Bold),
        (FontStyles.Italic, FontWeights.Normal)
    };

    private static readonly ConcurrentDictionary<string, string> Failed = new();

    /// <summary>打不開的字族與原因。</summary>
    public static IReadOnlyDictionary<string, string> Failures => Failed;

    /// <summary>依序備援的字型清單，去掉打不開的；沒安裝的照樣留著，由 WPF 自己跳過。</summary>
    public static FontFamily Create(params string[] names) => Create(names, IsUsable);

    /// <param name="isUsable">測試用來指定哪幾個字族打不開。</param>
    internal static FontFamily Create(IEnumerable<string> names, Func<FontFamily, bool> isUsable)
    {
        var usable = names.Where(name => isUsable(Family(name))).ToArray();
        return usable.Length == 0 ? SystemFonts.MessageFontFamily : Family(string.Join(", ", usable));
    }

    /// <summary>這個字族交給 WPF 排版會不會擲出例外；借來的字型（編輯器設定）採用前也要問。</summary>
    public static bool IsUsable(FontFamily family) =>
        IsUsable(family, typeface => typeface.TryGetGlyphTypeface(out _));

    /// <param name="load">測試用來換掉真正的載入。</param>
    internal static bool IsUsable(FontFamily family, Action<Typeface> load)
    {
        // 不讀 Source：沒有名稱的字族在那裡是 null，借來的字型可能就是。
        var name = family.ToString();
        // 失敗記到行程結束：換主題會再問一次，每次都重試就每次都多一個例外。
        if (Failed.ContainsKey(name)) return false;

        try
        {
            foreach (var (style, weight) in Faces) load(new Typeface(family, style, weight, FontStretches.Normal));
            return true;
        }
        catch (Exception exception)
        {
            // 不篩例外型別：字型檔壞掉的方式各有各的例外，而每一種留到排版時都一樣關掉 SSMS。
            Failed.TryAdd(name, exception.Message);
            return false;
        }
    }

#pragma warning disable RS0030 // 唯一允許的呼叫點，理由見上。
    private static FontFamily Family(string source) => new(source);
#pragma warning restore RS0030
}
