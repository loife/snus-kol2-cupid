using System.Security.Cryptography;
using Cupid.Contracts;
using Microsoft.AspNetCore.SignalR.Client;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var connection = new HubConnectionBuilder()
    .WithUrl("http://localhost:5000/cupidHub")
    .Build();

var stopped = new CancellationTokenSource();

await connection.StartAsync(stopped.Token);
Console.WriteLine("Connected.");

using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));

await PublishOnceAsync(connection, stopped.Token);

try
{
    while (await timer.WaitForNextTickAsync(stopped.Token))
    {
        await PublishOnceAsync(connection, stopped.Token);
    }
}
catch (OperationCanceledException)
{
    Console.WriteLine("Closing...");
}
finally
{
    await connection.StopAsync();
}

static async Task PublishOnceAsync(HubConnection connection, CancellationToken cancellationToken)
{
    try
    {
        var people = await connection.InvokeAsync<List<UserDTO>>("GetRegisteredPeople", cancellationToken);
        var result = await WriteAndDeliverLettersAsync(connection, people, cancellationToken);
        Console.WriteLine($"[{DateTime.Now}] {result.Message}");
    }
    catch (OperationCanceledException)
    {
        throw;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[{DateTimeOffset.Now:HH:mm:ss}] Publish failed: {ex.Message}");
    }
}

static async Task<PublishResult> WriteAndDeliverLettersAsync(
    HubConnection connection,
    IList<UserDTO> people,
    CancellationToken cancellationToken)
{
    if(people.Count < 2)
    {
        return new PublishResult(false, "Not enough people registered to publish letters.");
    }

    int count = 0;

    foreach (var receiver in people.Where(person => !person.IsWaitingForAcknowledgement))
    {
        cancellationToken.ThrowIfCancellationRequested();

        var match = FindBestMatch(receiver, people);
        if (match is null)
        {
            continue;
        }

        var letter = LetterWriter.CreateRandomLetter(match);


        var request = new LoveLetterDeliveryRequest(receiver.Username, letter);
        await connection.InvokeAsync("DeliverLoveLetter", request, cancellationToken);
        count++;
    }

    var waiting = people.Count(person => person.IsWaitingForAcknowledgement);
    return new PublishResult(true, $"Published letters to {count} people. {waiting} people haven't acknowledged old letters.");
}

static MatchCandidate? FindBestMatch(UserDTO receiver, IList<UserDTO> people)
{
    return people
        .Where(sender => !string.Equals(sender.Username, receiver.Username))
        .Where(sender => !receiver.BlockedUsernames.Contains(sender.Username))
        .Select(sender => new MatchCandidate(sender, CalculateScore(receiver, sender)))
        .OrderByDescending(candidate => candidate.Score)
        .FirstOrDefault();
}

static int CalculateScore(UserDTO receiver, UserDTO sender)
{
    var score = 0;

    if (string.Equals(receiver.City, sender.City, StringComparison.OrdinalIgnoreCase))
    {
        score += 30;
    }

    if (Math.Abs(receiver.Age - sender.Age) <= 2)
    {
        score += 20;
    }

    score += RandomNumGen.generate(0, 100);
    return score;
}

internal static class LetterWriter
{
    private static readonly string[] Messages =
    [
        "Radujem se našem susretu!",
        "Želim da se upoznamo.",
        "Nisam zainteresovan/a za upoznavanje."
    ];

    public static LoveLetterDto CreateRandomLetter(MatchCandidate match)
    {
        var message = Messages[RandomNumGen.generate(0, Messages.Length - 1)];

        var shouldHidePhone = string.Equals(
            message,
            "Nisam zainteresovan/a za upoznavanje.",
            StringComparison.Ordinal);

        var letter = new LoveLetterDto(
            FromUsername: match.Sender.Username,
            FromCity: match.Sender.City,
            FromAge: match.Sender.Age,
            FromPhoneNumber: shouldHidePhone ? null : match.Sender.PhoneNumber,
            Message: message);

        return letter;
    }
}

internal static class RandomNumGen
{    public static int generate(int minInclusive, int maxInclusive)
    {
        if (minInclusive > maxInclusive)
        {
            throw new Exception("Invalid range.");
        }

        var range = (uint)(maxInclusive - minInclusive + 1);
        var bytes = new byte[4];

        using var rng = new RNGCryptoServiceProvider();
        rng.GetBytes(bytes);

        var value = BitConverter.ToUInt32(bytes, 0);
        return (int)(minInclusive + (value % range));
    }
}

internal sealed record MatchCandidate(UserDTO Sender, int Score);
internal sealed record PublishResult(bool Success, string Message);
