using System.Security.Cryptography;

namespace Equinor.OsduCli.Runtime;

/// <summary>
/// Writes a file that is either whole or not there: into a partial file beside the destination,
/// moved into place once what wrote it is satisfied.
/// </summary>
internal static class PartialFile
{
    /// <summary>
    /// Runs <paramref name="write"/> on a partial file and moves it to
    /// <paramref name="destination"/>. When it throws, nothing is left under either name.
    /// </summary>
    /// <remarks>
    /// The directory is created first: <c>--path logs/</c> names one that may not exist yet,
    /// and opening the file in it failed with an unexplained exception. The partial file's
    /// name is unique to the run, and in the same directory so the move into place is a
    /// rename: a fixed name made a second download to the same path fail to open it. It is
    /// short and owes nothing to the destination's, which built on, pushed a valid name near
    /// the 255-byte limit past it.
    /// </remarks>
    internal static async Task<T> SaveAsync<T>(string destination, bool force, Func<FileStream, Task<T>> write)
    {
        var directory = Path.GetDirectoryName(destination)!;
        Directory.CreateDirectory(directory);
        var partial = Path.Combine(directory, $".osducs-{Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(4))}.part");
        // Created, never reused: a file already there under the name is someone else's, and
        // is neither truncated nor, below, deleted.
        var file = new FileStream(partial, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
        var moved = false;
        try
        {
            T result;
            await using (file)
            {
                result = await write(file);
            }

            File.Move(partial, destination, overwrite: force);
            moved = true;
            return result;
        }
        finally
        {
            if (!moved)
                TryDelete(partial);
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // Left behind rather than hiding the failure that got here.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
