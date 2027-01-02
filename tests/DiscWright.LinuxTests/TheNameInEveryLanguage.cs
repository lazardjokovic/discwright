using System.Globalization;
using System.Text;

using DiscWright.Machine;

namespace DiscWright.Tests;

/// <summary>
/// What a disc's name is written in when the disc is made on Linux: what a
/// Windows in the same language reads it in.
/// </summary>
public sealed class TheNameInEveryLanguage
{
    [Theory]
    [InlineData("en-US", 1252)]
    [InlineData("de-DE", 1252)]
    [InlineData("", 1252)]
    [InlineData("pl-PL", 1250)]
    [InlineData("sr-Cyrl-RS", 1251)]
    [InlineData("tr-TR", 1254)]
    [InlineData("ja-JP", 932)]
    // These never had one, and .NET would write them in UTF-8 on Linux.
    [InlineData("hi-IN", 1252)]
    [InlineData("ka-GE", 1252)]
    [InlineData("hy-AM", 1252)]
    [InlineData("ta-IN", 1252)]
    [InlineData("kk-KZ", 1252)]
    public void Is_written_as_a_Windows_in_that_language_reads_it(string language, int codepage) =>
        Assert.Equal(codepage, WindowsAutorunEncoding.For(CultureInfo.GetCultureInfo(language)).CodePage);

    [Fact]
    public void Is_never_written_in_UTF8_in_any_language_there_is() =>
        Assert.DoesNotContain(
            CultureInfo.GetCultures(CultureTypes.AllCultures),
            each => WindowsAutorunEncoding.For(each) is UTF8Encoding);
}
