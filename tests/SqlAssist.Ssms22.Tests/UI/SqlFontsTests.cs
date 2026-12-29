using System;
using System.Windows;
using System.Windows.Media;
using SqlAssist.Ssms22.UI;
using Xunit;

namespace SqlAssist.Ssms22.Tests.UI;

/// <summary>登記著卻打不開的字型不得交給 WPF 排版，否則量測文字時整個 SSMS 會關閉。</summary>
public sealed class SqlFontsTests
{
    [Fact]
    public void 打不開的字族從清單拿掉_其餘順序不變()
    {
        var font = SqlFonts.Create(
            new[] { "Cascadia Mono", "Consolas", "Courier New" }, family => family.Source != "Cascadia Mono");

        Assert.Equal("Consolas, Courier New", font.Source);
    }

    [Fact]
    public void 全部打不開時退回系統介面字型()
    {
        var font = SqlFonts.Create(new[] { "Cascadia Mono", "Consolas" }, _ => false);

        Assert.Equal(SystemFonts.MessageFontFamily.Source, font.Source);
    }

    [Fact]
    public void 沒安裝的字族不算打不開_由平台自己跳過()
    {
        var font = SqlFonts.Create("SqlAssist 沒有這個字型", "Consolas");

        Assert.Equal("SqlAssist 沒有這個字型, Consolas", font.Source);
    }

    [Fact]
    public void 只有半粗體打不開也算打不開_並留下原因()
    {
        var family = new FontFamily("SqlAssist 測試半粗體");

        Assert.False(SqlFonts.IsUsable(family, typeface =>
        {
            if (typeface.Weight == FontWeights.SemiBold) throw new UnauthorizedAccessException("拒絕存取");
        }));
        Assert.Equal("拒絕存取", SqlFonts.Failures[family.Source]);
    }

    [Fact]
    public void 打不開的字族不重試()
    {
        var family = new FontFamily("SqlAssist 測試不重試");
        var loads = 0;
        void Load(Typeface typeface)
        {
            loads++;
            throw new UnauthorizedAccessException();
        }

        Assert.False(SqlFonts.IsUsable(family, Load));
        Assert.False(SqlFonts.IsUsable(family, Load));
        Assert.Equal(1, loads);
    }
}
