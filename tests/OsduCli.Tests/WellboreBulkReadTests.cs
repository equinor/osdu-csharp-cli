using System.CommandLine;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Web;
using Equinor.OsduCli.Commands;
using Equinor.OsduCli.Commands.Generated;
using Equinor.OsduCli.Runtime;
using Equinor.OsduCsharpClient.Facade;
using Microsoft.Kiota.Abstractions;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Kiota.Abstractions.Serialization;
using Microsoft.Kiota.Http.HttpClientLibrary;
using Microsoft.Kiota.Serialization.Json;
using Xunit;

namespace OsduCli.Tests;

/// <summary>
/// <c>--parquet</c> on the Wellbore DDMS bulk reads: the data as the service sends it, streamed
/// to a file that is either whole or not there.
/// </summary>
public sealed class WellboreBulkReadTests : IDisposable
{
    private const string Record = "dev:work-product-component--WellLog:1";
    private static readonly byte[] ParquetFile = [.. "PAR1"u8, 1, 2, 3, 4, .. "PAR1"u8];

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("osducs-bulk-read-");

    // What CliContext.Create registers before a command runs; Kiota's registries are process-wide.
    public WellboreBulkReadTests()
    {
        ApiClientBuilder.RegisterDefaultSerializer<JsonSerializationWriterFactory>();
        ApiClientBuilder.RegisterDefaultDeserializer<JsonParseNodeFactory>();
        TextBodyParseNodeFactory.Register();
    }

    public void Dispose() => _directory.Delete(recursive: true);

    private string At(string name) => Path.Combine(_directory.FullName, name);

    /// <summary>Wellbore DDMS, answering every read with one response.</summary>
    private sealed class Ddms(HttpContent content, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(status) { Content = content });
        }
    }

    /// <summary>A body that can only be streamed: a client that buffers the response fails the test.</summary>
    private sealed class Streamed(Stream body) : HttpContent
    {
        protected override Task<Stream> CreateContentReadStreamAsync() => Task.FromResult(body);

        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) =>
            throw new InvalidOperationException("The response was buffered.");

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }

    /// <summary>A connection that closes part way through the body.</summary>
    private sealed class Dropped(byte[] sent) : MemoryStream(sent)
    {
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            var read = await base.ReadAsync(buffer, cancellationToken);
            return read > 0 ? read : throw new HttpIOException(HttpRequestError.ResponseEnded, "The response ended prematurely.");
        }
    }

    private static HttpContent Body(byte[] bytes, string mediaType = "application/x-parquet")
    {
        var content = new Streamed(new MemoryStream(bytes));
        content.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
        return content;
    }

    private static Task<long> Save(Ddms ddms, string destination, WellboreBulkReadOptions? options = null,
        int entity = 0, bool force = false) =>
        // Through the adapter every command sends through, which reads a refusal for its reason.
        WellboreBulkRead.SaveAsync(
            new WellboreDdmsBulkClient(new ReasonReadingAdapter(new HttpClientRequestAdapter(
                new AnonymousAuthenticationProvider(), httpClient: new HttpClient(ddms))
            {
                BaseUrl = "https://osdu.example.com/api/os-wellbore-ddms",
            })),
            WellboreBulkWrite.Entities[entity], Record, options ?? new WellboreBulkReadOptions(), destination, force,
            progress: null, TestContext.Current.CancellationToken);

    /// <summary>Nothing but what was there before: no file, no partial file, no directory.</summary>
    private void AssertNothingSaved() => Assert.Empty(_directory.EnumerateFileSystemInfos());

    // ---- what is asked for ------------------------------------------------------------------

    [Theory]
    [InlineData(0, "welllogs")]
    [InlineData(1, "wellboretrajectories")]
    [InlineData(2, "ppfgdataset")]
    [InlineData(3, "wellpressuretestrawmeasurement")]
    public async Task EachTypeIsAskedForInParquet(int entity, string path)
    {
        var ddms = new Ddms(Body(ParquetFile));

        await Save(ddms, At("x.parquet"), entity: entity);

        Assert.Equal(HttpMethod.Get, ddms.Request!.Method);
        Assert.Equal($"/api/os-wellbore-ddms/ddms/v3/{path}/dev%3Awork-product-component--WellLog%3A1/data",
            ddms.Request.RequestUri!.AbsolutePath);
        Assert.Equal("application/x-parquet", Assert.Single(ddms.Request.Headers.Accept).MediaType);
    }

    [Fact]
    public async Task AVersionIsAskedForByItsNumber()
    {
        var ddms = new Ddms(Body(ParquetFile));

        await Save(ddms, At("x.parquet"), new WellboreBulkReadOptions { Version = 1768390656656772 });

        Assert.EndsWith("/versions/1768390656656772/data", ddms.Request!.RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task TheRowsAndColumnsAskedForAreSent()
    {
        var ddms = new Ddms(Body(ParquetFile));

        await Save(ddms, At("x.parquet"), new WellboreBulkReadOptions
        {
            Offset = 5,
            Limit = 10,
            Curves = ["MD,GR"],
            Filter = ["MD:gte:2000"],
        });

        var query = HttpUtility.ParseQueryString(ddms.Request!.RequestUri!.Query);
        Assert.Equal(("5", "10", "MD,GR", "MD:gte:2000"), (query["offset"], query["limit"], query["curves"], query["filter"]));
    }

    // ---- what is saved ----------------------------------------------------------------------

    [Fact]
    public async Task TheBytesAreSavedAsTheyCameFromAnUnbufferedResponse()
    {
        // More than the copy's buffer, so it takes several reads.
        byte[] large = [.. "PAR1"u8, .. new byte[3_000_000], .. "PAR1"u8];

        var bytes = await Save(new Ddms(Body(large)), At("new/x.parquet"));

        Assert.Equal(large.Length, bytes);
        Assert.Equal(large, await File.ReadAllBytesAsync(At("new/x.parquet"), TestContext.Current.CancellationToken));
        Assert.Single(Directory.EnumerateFiles(At("new")));
    }

    [Fact]
    public async Task AFileAlreadyThereIsReplacedOnlyWhenForced()
    {
        await File.WriteAllTextAsync(At("x.parquet"), "mine", TestContext.Current.CancellationToken);

        // Checked before the request too; this is one that appeared while the data arrived.
        await Assert.ThrowsAsync<IOException>(() => Save(new Ddms(Body(ParquetFile)), At("x.parquet")));
        Assert.Equal("mine", await File.ReadAllTextAsync(At("x.parquet"), TestContext.Current.CancellationToken));
        Assert.Single(_directory.EnumerateFileSystemInfos());

        await Save(new Ddms(Body(ParquetFile)), At("x.parquet"), force: true);
        Assert.Equal(ParquetFile, await File.ReadAllBytesAsync(At("x.parquet"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ARefusalSaysWhyAndCreatesNothing()
    {
        var exception = await Assert.ThrowsAnyAsync<ApiException>(() => Save(
            new Ddms(new StringContent("""{"detail":"{\"detail\":\"Bulk error: curves=['DEPT']\"}"}""", Encoding.UTF8, "application/json"),
                HttpStatusCode.NotFound),
            At("new/x.parquet")));

        Assert.Equal(404, exception.ResponseStatusCode);
        Assert.Equal("Bulk error: curves=['DEPT']", CliRunner.Describe(exception));
        AssertNothingSaved();
    }

    [Theory]
    // A gateway's page answered with 200, such as a sign-in screen.
    [InlineData("<html><head><title>Sign in</title></head></html>", "text/html",
        "The service answered with something other than Parquet, so nothing was saved: Sign in")]
    [InlineData("""{"columns":["MD"],"index":[0],"data":[[1.0]]}""", "application/json",
        """The service answered with something other than Parquet, so nothing was saved: {"columns":["MD"],"index":[0],"data":[[1.0]]}""")]
    // Not text, so there is nothing to show of it.
    [InlineData("\u0001\u0002\u0003", "application/octet-stream",
        "The service answered with something other than Parquet, so nothing was saved.")]
    [InlineData("", "application/x-parquet",
        "The service answered with something other than Parquet, so nothing was saved.")]
    // Begins as Parquet and does not end as it.
    [InlineData("PAR1", "application/x-parquet",
        "The Parquet file the service sent is cut short, so nothing was saved. Run the command again.")]
    [InlineData("PAR1PAR1", "application/x-parquet",
        "The Parquet file the service sent is cut short, so nothing was saved. Run the command again.")]
    [InlineData("PAR1 and some of the rows", "application/x-parquet",
        "The Parquet file the service sent is cut short, so nothing was saved. Run the command again.")]
    public async Task AnythingButAWholeParquetFileIsRefused(string body, string mediaType, string expected)
    {
        await File.WriteAllTextAsync(At("x.parquet"), "mine", TestContext.Current.CancellationToken);

        // Even when told to replace it, the file already there is kept.
        var exception = await Assert.ThrowsAsync<OsduException>(() =>
            Save(new Ddms(Body(Encoding.UTF8.GetBytes(body), mediaType)), At("x.parquet"), force: true));

        Assert.Equal(expected, exception.Message);
        Assert.Equal("mine", await File.ReadAllTextAsync(At("x.parquet"), TestContext.Current.CancellationToken));
        Assert.Single(_directory.EnumerateFileSystemInfos());
    }

    [Fact]
    public async Task AConnectionLostPartWayLeavesNothing()
    {
        await Assert.ThrowsAnyAsync<IOException>(() =>
            Save(new Ddms(new Streamed(new Dropped([.. "PAR1"u8, 1, 2, 3]))), At("x.parquet")));

        AssertNothingSaved();
    }

    // ---- what it is called ------------------------------------------------------------------

    [Theory]
    [InlineData("dev:work-product-component--WellLog:da8f1283", null, "da8f1283.parquet")]
    [InlineData("dev:work-product-component--WellLog:da8f1283", 1768390656656772, "da8f1283-1768390656656772.parquet")]
    // An id can hold a colon, or end in one.
    [InlineData("dev:master-data--Wellbore:34-4-19S:1", null, "34-4-19S:1.parquet")]
    [InlineData("dev:work-product-component--WellLog:", null, "dev:work-product-component--WellLog:.parquet")]
    [InlineData("odd", null, "odd.parquet")]
    public void InADirectoryTheFileIsNamedForTheRecord(string id, long? version, string expected) =>
        Assert.Equal(expected, WellboreBulkRead.FileName(id, version));

    [Fact]
    public void TheNameIsMadeSafeToSaveUnder() =>
        Assert.Equal(At("34-4-19S_1.parquet"), FileDownloadCommand.Destination(
            _directory.FullName, WellboreBulkRead.FileName("dev:master-data--Wellbore:34-4-19S:1", null), "dev:x:1"));

    // ---- the options ------------------------------------------------------------------------

    private static readonly string[] Nouns = ["welllog", "trajectory", "ppfg", "pressuretest"];

    public static TheoryData<string> Reads =>
        [.. Nouns.SelectMany(noun => new[] { $"{noun} data get --id x", $"{noun} version data --id x --version 1" })];

    private static RootCommand Root()
    {
        var root = new RootCommand("osducs");
        GlobalOptions.AddTo(root);
        foreach (var command in GeneratedCommands.All())
            root.Subcommands.Add(command);
        return root;
    }

    private static List<string> Errors(string line) =>
        [.. Root().Parse(line.Split(' ')).Errors.Select(error => error.Message)];

    [Theory]
    [MemberData(nameof(Reads))]
    public void EveryBulkReadCanSaveParquet(string read)
    {
        Assert.Empty(Errors(read));
        Assert.Empty(Errors($"{read} --describe --orient columns"));
        Assert.Empty(Errors($"{read} --parquet x.parquet --force --curves MD,GR --filter MD:gte:1 --offset 1 --limit 2 -o json"));

        Assert.Contains("--force applies only with --parquet.", Errors($"{read} --force"));
        Assert.Contains("--describe cannot be combined with --parquet: it returns counts, not data.",
            Errors($"{read} --parquet x.parquet --describe"));
        Assert.Contains("--orient cannot be combined with --parquet: it is the shape of the JSON.",
            Errors($"{read} --parquet x.parquet --orient split"));
    }

    [Theory]
    [MemberData(nameof(Reads))]
    public void ARefusalNamesTheRolesTheHelpDoes(string read)
    {
        // The generated command's, from the spec; the refused request's, from here.
        var command = Root().Parse(read.Split(' ')).CommandResult.Command;

        Assert.Equal(WellboreBulkRead.Roles, CommandRoles.Describe(command));
    }

    [Fact]
    public void APathIsNeeded()
    {
        Assert.Contains("--parquet needs a path to save to.", Errors("welllog data get --id x --parquet "));
        Assert.Equal("Required argument missing for option: '--parquet'.",
            Assert.Single(Errors("welllog data get --id x --parquet")));
    }
}
