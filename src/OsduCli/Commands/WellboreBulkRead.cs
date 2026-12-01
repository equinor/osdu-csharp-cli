using System.CommandLine;
using System.CommandLine.Invocation;
using System.Text;
using System.Text.Json.Nodes;
using Equinor.OsduCli.Runtime;
using Equinor.OsduCsharpClient.Facade;

namespace Equinor.OsduCli.Commands;

/// <summary>
/// <c>--parquet</c> on <c>&lt;noun&gt; data get</c> and <c>&lt;noun&gt; version data</c>: saving a
/// WellLog's, trajectory's, PPFG dataset's or pressure test's bulk data as a Parquet file.
/// </summary>
/// <remarks>
/// <para>The endpoints answer in JSON or Parquet, whichever is asked for. The client's generated
/// methods ask only for JSON, since Kiota models one content type per direction, so this goes
/// through the client's hand-written <see cref="WellboreDdmsBulkClient"/>. The rows and columns
/// are chosen by the generated command's own options, and without <c>--parquet</c> the command
/// is as generated.</para>
///
/// <para>Parquet is smaller, and has nulls: where a curve has no value the service's JSON says
/// <c>"NaN"</c>, a string. What is saved is what <c>data add</c> reads back.</para>
/// </remarks>
public static class WellboreBulkRead
{
    /// <summary>The roles the spec documents for the reads, as the generated commands give them.</summary>
    internal const string Roles = "users.datalake.viewers, users.datalake.editors or users.datalake.admins";

    private static readonly OutputSpec ResultSpec = OutputSpec.Table(
        null, ("Id", "id"), ("Path", "path"), ("Size", "size"));

    /// <summary>Adds <c>--parquet</c> and <c>--force</c> to both reads of each bulk-carrying type.</summary>
    public static void Extend(CommandTree tree)
    {
        foreach (var entity in WellboreBulkWrite.Entities)
        {
            Extend(tree.Node($"{entity.Noun} data").Subcommands.Single(command => command.Name == "get"), entity);
            Extend(tree.Node($"{entity.Noun} version").Subcommands.Single(command => command.Name == "data"), entity);
        }
    }

    private static void Extend(Command read, WellboreBulkWrite.Entity entity)
    {
        var parquet = new Option<string?>("--parquet")
        {
            Description = "Save the data as a Parquet file instead of printing it as JSON. A file name, or a directory "
                          + "to save it in under the record's id; a directory that does not exist yet is created.",
        };
        var force = new Option<bool>("--force")
        {
            Description = "With --parquet, replace a file that already exists at the path.",
        };
        read.Options.Add(parquet);
        read.Options.Add(force);

        var id = Option<string>(read, "--id");
        var offset = Option<int?>(read, "--offset");
        var limit = Option<int?>(read, "--limit");
        var curves = Option<string>(read, "--curves");
        var filter = Option<string>(read, "--filter");
        var describe = Option<bool>(read, "--describe");
        var orient = Option<string>(read, "--orient");
        var version = read.Options.OfType<Option<long>>().SingleOrDefault(option => option.Name == "--version");

        read.Validators.Add(result =>
        {
            if (result.GetResult(parquet) is not { } path)
            {
                if (OptionValues.Usable(result, force))
                    result.AddError("--force applies only with --parquet.");
                return;
            }
            if (path.Tokens is [{ Value: var text }] && string.IsNullOrWhiteSpace(text))
                result.AddError("--parquet needs a path to save to.");
            if (OptionValues.Usable(result, describe))
                result.AddError("--describe cannot be combined with --parquet: it returns counts, not data.");
            if (result.GetResult(orient) is not null)
                result.AddError("--orient cannot be combined with --parquet: it is the shape of the JSON.");
        });

        // The generated action stays the command's own; --parquet goes elsewhere.
        var own = (AsynchronousCommandLineAction)read.Action!;
        read.SetAction((parseResult, cancellationToken) => parseResult.GetValue(parquet) is { } path
            ? CliRunner.RunAsync(parseResult, async (context, token) =>
                {
                    var recordId = parseResult.GetValue(id)!;
                    var options = new WellboreBulkReadOptions
                    {
                        Version = version is null ? null : parseResult.GetValue(version),
                        Offset = parseResult.GetValue(offset),
                        Limit = parseResult.GetValue(limit),
                        Curves = parseResult.GetValue(curves) is { } columns ? [columns] : null,
                        Filter = parseResult.GetValue(filter) is { } rows ? [rows] : null,
                    };
                    var destination = FileDownloadCommand.Destination(path, FileName(recordId, options.Version), recordId);
                    if (File.Exists(destination) && !parseResult.GetValue(force))
                        throw new OsduException($"{destination} already exists. Pass --force to replace it, or another path to save elsewhere.");

                    var bytes = await SaveAsync(new WellboreDdmsBulkClient(context.Client.GetRequestAdapter("wellbore_ddms")),
                        entity, recordId, options, destination, parseResult.GetValue(force),
                        Console.IsErrorRedirected ? null : Console.Error, token);

                    return context.Output.Write(new JsonArray(new JsonObject
                    {
                        ["id"] = recordId,
                        ["path"] = destination,
                        ["size"] = bytes,
                    }).ToJsonString(), ResultSpec);
                }, cancellationToken, Roles, hideBodiesBecause: WellboreBulkWrite.FileBodies)
            : own.InvokeAsync(parseResult, cancellationToken));
    }

    /// <summary>
    /// What the file is called in a directory: the last part of the record's id, and the version
    /// when one was asked for, so two of them do not land on one name.
    /// </summary>
    internal static string FileName(string recordId, long? version)
    {
        var parts = recordId.Split(':', 3);
        var name = parts.Length == 3 && parts[2].Trim(':') is { Length: > 0 } last ? last : recordId;
        return (version is null ? name : $"{name}-{version}") + ".parquet";
    }

    /// <summary>
    /// Saves the bulk data at <paramref name="destination"/> as it arrives, and returns how many
    /// bytes it is. Nothing is saved unless a whole Parquet file came.
    /// </summary>
    internal static async Task<long> SaveAsync(WellboreDdmsBulkClient bulk, WellboreBulkWrite.Entity entity,
        string recordId, WellboreBulkReadOptions options, string destination, bool force, TextWriter? progress,
        CancellationToken cancellationToken)
    {
        // Asked for before anything is created, so a refusal leaves no directory behind.
        await using var data = await bulk.ReadParquetAsync(recordId, options, entity.Bulk, cancellationToken);
        return await PartialFile.SaveAsync(destination, force, async file =>
        {
            var bytes = await SignedUrlTransfer.CopyAsync(data, file, total: null, hash: null, progress, cancellationToken);
            await CheckAsync(file, cancellationToken);
            return bytes;
        });
    }

    /// <summary>
    /// Refuses a file that does not begin and end as Parquet does, with <c>PAR1</c>: an answer in
    /// some other format, such as a gateway's page, or one that stopped part way.
    /// </summary>
    private static async Task CheckAsync(FileStream file, CancellationToken cancellationToken)
    {
        var head = new byte[4096];
        file.Position = 0;
        var read = await file.ReadAtLeastAsync(head, head.Length, throwOnEndOfStream: false, cancellationToken);
        if (!head.AsSpan(0, read).StartsWith("PAR1"u8))
        {
            var said = Said(head.AsSpan(0, read));
            throw new OsduException("The service answered with something other than Parquet, so nothing was saved"
                                    + (said is null ? "." : $": {said}"));
        }

        // Both marks, and the footer's length between them.
        var tail = new byte[4];
        if (file.Length >= 12)
        {
            file.Position = file.Length - tail.Length;
            await file.ReadExactlyAsync(tail, cancellationToken);
        }
        if (!tail.AsSpan().SequenceEqual("PAR1"u8))
            throw new OsduException("The Parquet file the service sent is cut short, so nothing was saved. Run the command again.");
    }

    /// <summary>One line of what came instead, when it is text.</summary>
    private static string? Said(ReadOnlySpan<byte> body)
    {
        var text = Encoding.UTF8.GetString(body);
        if (text.Any(c => c == '�' || (char.IsControl(c) && !char.IsWhiteSpace(c))))
            return null;
        var said = TextBodyParseNode.Summarise(text, html: text.TrimStart().StartsWith('<'));
        return said.Length > 0 ? said : null;
    }

    private static Option<T> Option<T>(Command command, string name) =>
        (Option<T>)command.Options.Single(option => option.Name == name);
}
