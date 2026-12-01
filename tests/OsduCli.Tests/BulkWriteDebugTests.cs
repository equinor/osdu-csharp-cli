using System.CommandLine;
using Equinor.OsduCli.Commands;
using Equinor.OsduCli.Commands.Generated;
using Equinor.OsduCli.Runtime;
using Xunit;

namespace OsduCli.Tests;

/// <summary>
/// <c>--debug</c> on a bulk write, or a read saved as Parquet, leaves bodies out: the client reads
/// a body whole to log it, and these are files of curves, gigabytes of them.
/// </summary>
[Collection(nameof(EnvironmentCollection))]
public class BulkWriteDebugTests : ConfigTestDirectories
{
    [Theory]
    [InlineData("welllog data add --id dev:x:1 --file {0}")]
    [InlineData("trajectory data session send --id dev:x:1 --session 4b2e1c3a-1111-2222-3333-444455556666 --file {0}")]
    public async Task AnUploadKeepsItsBodiesOutOfDebug(string line)
    {
        // The missing file stops the command after its logging is set up and before anything is sent.
        var missing = Path.Combine(Path.GetTempPath(), $"osducs-missing-{Guid.NewGuid():N}.parquet");

        var (code, error) = await Debug(string.Format(line, missing));

        Assert.Equal(1, code);
        Assert.Contains($"--debug leaves out request and response bodies here: {WellboreBulkWrite.FileBodies}.", error);
        Assert.Contains("File not found", error);
    }

    [Theory]
    [InlineData("welllog data get --id dev:x:1 --parquet {0}")]
    [InlineData("ppfg version data --id dev:x:1 --version 1 --parquet {0}")]
    public async Task AParquetReadKeepsItsBodiesOutOfDebug(string line)
    {
        // A file already there stops it at the same point, and is left as it was.
        var existing = Path.Combine(Path.GetTempPath(), $"osducs-existing-{Guid.NewGuid():N}.parquet");
        await File.WriteAllTextAsync(existing, "mine", TestContext.Current.CancellationToken);
        try
        {
            var (code, error) = await Debug(string.Format(line, existing));

            Assert.Equal(1, code);
            Assert.Contains($"--debug leaves out request and response bodies here: {WellboreBulkWrite.FileBodies}.", error);
            Assert.Contains("already exists. Pass --force to replace it", error);
            Assert.Equal("mine", await File.ReadAllTextAsync(existing, TestContext.Current.CancellationToken));
        }
        finally
        {
            File.Delete(existing);
        }
    }

    /// <summary>Runs a command line with <c>--debug</c>, and returns its exit code and what it wrote to stderr.</summary>
    private async Task<(int Code, string Error)> Debug(string line)
    {
        // A profile signing in as an application, so nothing opens a browser.
        var profile = WritePythonProfile("ops", "https://osdu.example.com",
            "authentication_mode = msal_non_interactive", "client_secret = not-used");
        var root = new RootCommand("osducs");
        GlobalOptions.AddTo(root);
        foreach (var command in GeneratedCommands.All())
            root.Subcommands.Add(command);
        var error = new StringWriter();
        var original = Console.Error;
        Console.SetError(error);
        try
        {
            var code = await root.Parse([.. line.Split(' '), "--debug", "-c", profile])
                .InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);
            return (code, error.ToString());
        }
        finally
        {
            Console.SetError(original);
        }
    }
}
