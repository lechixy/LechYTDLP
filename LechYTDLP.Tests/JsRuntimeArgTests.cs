using LechYTDLP.Core;

namespace LechYTDLP.Tests;

public class JsRuntimeArgTests
{
    [Theory]
    [InlineData("", @"C:\Uygulama Klasörü\Tools\deno.exe", true, @"""deno:C:\Uygulama Klasörü\Tools\deno.exe""")]
    [InlineData(null, @"C:\a\deno.exe", true, @"""deno:C:\a\deno.exe""")]
    [InlineData("node", @"C:\a\deno.exe", true, "node")]
    [InlineData("deno", @"C:\a\deno.exe", true, "deno")]
    [InlineData("node", @"C:\a\deno.exe", false, @"""deno:C:\a\deno.exe""")]
    [InlineData("deno", @"C:\a\deno.exe", false, @"""deno:C:\a\deno.exe""")]
    [InlineData("", null, false, "")] // x86 package
    [InlineData("node", null, false, "node")]
    public void Build(string? setting, string? path, bool isInstalled, string expected) =>
        Assert.Equal(expected, JsRuntimeArg.Build(setting, path, _ => isInstalled));

    [Theory]
    [InlineData("node", "node.exe", true)]
    [InlineData("deno", "deno.cmd", true)]
    [InlineData("quickjs", "qjs.exe", true)]
    [InlineData("bun", "node.exe", false)]
    public void IsOnPath(string runtime, string installedFile, bool expected)
    {
        var folder = Directory.CreateTempSubdirectory("lech ş ").FullName;
        try
        {
            File.WriteAllText(Path.Combine(folder, installedFile), "");
            Assert.Equal(expected, JsRuntimeArg.IsOnPath(runtime, $@"C:\yok;;""{folder}"""));
        }
        finally { Directory.Delete(folder, true); }
    }

    [Fact]
    public void IsOnPath_without_a_path_variable() => Assert.False(JsRuntimeArg.IsOnPath("node", null));
}
