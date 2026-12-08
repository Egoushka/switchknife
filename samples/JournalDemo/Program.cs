// A three-step job that survives being killed in the middle: run it with --crash, then again without.
using System.Text.Json.Serialization;
using Switchknife.Journal;

var crash = args.Contains("--crash");
await using var journal = await StepJournal.OpenAsync(args.FirstOrDefault(a => !a.StartsWith("--")) ?? "journal.db");

foreach (var key in new[] { "fetch", "resize", "upload" })
{
    if (await journal.FindAsync("photo-42", key) is { State: StepState.Completed } done)
    {
        Console.WriteLine($"skip {key,-6}  done in attempt {done.Attempt}, recorded result {done.Result}");
        continue;
    }

    var result = await journal.RunAsync("photo-42", key, async (step, ct) =>
    {
        Console.WriteLine($"run  {key,-6}  attempt {step.Attempt}{(step.Resumed ? ", resumed: the last attempt never finished" : "")}");
        if (crash && key == "resize")
        {
            Console.WriteLine("     killed mid-step");
            Environment.Exit(137);
        }
        await Task.Delay(50, ct);
        return $"{key}-ok";
    }, DemoJson.Default.String);

    Console.WriteLine($"     {key,-6}  -> {result}");
}

[JsonSerializable(typeof(string))]
partial class DemoJson : JsonSerializerContext;
