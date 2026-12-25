using LechYTDLP.Core;

namespace LechYTDLP.Tests;

public class JsRuntimeArgTests
{
    [Theory]
    [InlineData("", @"C:\Uygulama Klasörü\Tools\deno.exe", @"""deno:C:\Uygulama Klasörü\Tools\deno.exe""")]
    [InlineData(null, @"C:\a\deno.exe", @"""deno:C:\a\deno.exe""")]
    [InlineData("node", @"C:\a\deno.exe", "node")]
    [InlineData("deno", @"C:\a\deno.exe", "deno")]
    [InlineData("", null, "")] // x86 package
    public void Build(string? setting, string? path, string expected) =>
        Assert.Equal(expected, JsRuntimeArg.Build(setting, path));
}
