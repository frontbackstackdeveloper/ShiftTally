using System.Text.Json;
using System.Text.Json.Serialization;
using ShiftTally;

if (args.Length is < 1 or > 2)
{
    Console.Error.WriteLine("Usage: ShiftTally <schedule.json> [new-report.csv]");
    return 2;
}

try
{
    var options = new JsonSerializerOptions(JsonSerializerDefaults.General)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true
    };
    var plan = JsonSerializer.Deserialize<Schedule>(File.ReadAllText(args[0]), options)
        ?? throw new InvalidDataException("Expected a schedule.");
    var report = Planner.Calculate(plan);
    if (args.Length == 1)
    {
        foreach (var row in Planner.Csv(report)) Console.WriteLine(row);
    }
    else
    {
        using var file = new FileStream(args[1], FileMode.CreateNew, FileAccess.Write);
        using var writer = new StreamWriter(file);
        foreach (var row in Planner.Csv(report)) writer.WriteLine(row);
    }
    return 0;
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or
                             JsonException or InvalidDataException or ArgumentException)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}
