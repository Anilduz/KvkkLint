using System.Text.Json;
using KvkkLint.Cli;

namespace KvkkLint.Tests;

public class CliTests
{
    private static (int Code, string Out, string Err) Run(params string[] args)
    {
        var stdout = new StringWriter();
        var stderr = new StringWriter();
        var code = CliApp.Run(args, stdout, stderr);
        return (code, stdout.ToString(), stderr.ToString());
    }

    private static string Samples(string name) => Path.Combine(Lint.RepoRoot(), "samples", name);

    [Fact]
    public void Bad_site_exits_with_1()
    {
        var (code, output, _) = Run("scan", Samples("bad-site"));
        Assert.Equal(CliApp.FindingsFound, code);
        Assert.Contains("KVKK001", output);
    }

    [Fact]
    public void Good_site_exits_with_0()
    {
        var (code, output, _) = Run("scan", Samples("good-site"));
        Assert.Equal(CliApp.Ok, code);
        Assert.Contains("no problems found", output);
    }

    [Fact]
    public void Warnings_only_pass_by_default_but_fail_with_fail_on_warning()
    {
        using var dir = new TempDir();
        dir.Write("a.html", """<form><a href="/kvkk">KVKK</a><input name="tckn"></form>""");
        Assert.Equal(CliApp.Ok, Run("scan", dir.Path).Code);
        Assert.Equal(CliApp.FindingsFound, Run("scan", dir.Path, "--fail-on", "warning").Code);
    }

    [Fact]
    public void Fail_on_none_always_exits_0()
    {
        Assert.Equal(CliApp.Ok, Run("scan", Samples("bad-site"), "--fail-on", "none").Code);
    }

    [Fact]
    public void Missing_path_exits_with_2()
    {
        var (code, _, err) = Run("scan", "/definitely/not/here");
        Assert.Equal(CliApp.UsageError, code);
        Assert.Contains("not found", err);
    }

    [Theory]
    [InlineData("scan", ".", "--format", "xml")]
    [InlineData("scan", ".", "--bogus")]
    [InlineData("frobnicate")]
    public void Bad_arguments_exit_with_2(params string[] args)
    {
        Assert.Equal(CliApp.UsageError, Run(args).Code);
    }

    [Fact]
    public void Sarif_output_file_is_written()
    {
        using var dir = new TempDir();
        var output = Path.Combine(dir.Path, "out.sarif");
        var (code, stdout, _) = Run("scan", Samples("bad-site"), "--format", "sarif", "--output", output);
        Assert.Equal(CliApp.FindingsFound, code);
        Assert.Contains("report written", stdout);
        using var doc = JsonDocument.Parse(File.ReadAllText(output));
        Assert.True(doc.RootElement.GetProperty("runs")[0].GetProperty("results").GetArrayLength() > 0);
    }

    [Fact]
    public void Json_format_goes_to_stdout()
    {
        var (_, stdout, _) = Run("scan", Samples("good-site"), "-f", "json");
        using var doc = JsonDocument.Parse(stdout);
        Assert.Equal(0, doc.RootElement.GetProperty("findings").GetArrayLength());
    }

    [Fact]
    public void Rules_command_lists_all_rules()
    {
        var (code, stdout, _) = Run("rules");
        Assert.Equal(0, code);
        for (var i = 1; i <= 8; i++)
        {
            Assert.Contains($"KVKK00{i}", stdout);
        }
    }

    [Fact]
    public void Turkish_output()
    {
        var (_, stdout, _) = Run("scan", Samples("bad-site"), "--lang", "tr");
        Assert.Contains("aydınlatma metnine", stdout);
        Assert.Contains("hukuki görüş değildir", stdout);
    }
}
