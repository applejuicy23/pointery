using Pointery.Core.Services;

var zip = args[0];
var outDir = args[1];
var imp = new ZipPackImporter(outDir);
var scheme = await imp.ImportZipAsync(zip);
Console.WriteLine($"NAME={scheme.Name}");
Console.WriteLine($"COUNT={scheme.Pointers.Count}");
foreach (var kv in scheme.Pointers.OrderBy(k => k.Key.ToString()))
    Console.WriteLine($"{kv.Key}={Path.GetFileName(kv.Value)}");
