using Switchknife.Journal;

await using var journal = await StepJournal.OpenAsync("example.db");
await journal.RunAsync("demo", "greet", (step, _) =>
{
    Console.WriteLine(step.Resumed ? "resumed: the last run never finished" : "hello from switchknife");
    return Task.CompletedTask;
});
