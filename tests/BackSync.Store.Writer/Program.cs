using System.Globalization;
using BackSync.Core;
using BackSync.Store;

// Records baseline entries, one after the other and without end, and prints the number of each when it counts as done.
// Arguments: the folder of the store, the link, and the number of the first entry.
var link = Guid.Parse(args[1]);
using var store = SqliteStore.Open(args[0], TimeProvider.System).Store
    ?? throw new InvalidOperationException("The store could not be opened.");
for (var i = int.Parse(args[2], CultureInfo.InvariantCulture); ; i++)
{
    store.SaveBaseline(link, [new BaselineEntry($"folder/file {i}", false, i, DateTime.UnixEpoch, i, DateTime.UnixEpoch)]);
    Console.Out.WriteLine(i);
    Console.Out.Flush();
}
