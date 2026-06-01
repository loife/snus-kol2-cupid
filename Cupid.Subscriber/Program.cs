using Cupid.Contracts;
using Microsoft.AspNetCore.SignalR.Client;
using System.Reflection.Emit;



static string TextInput(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        var value = Console.ReadLine();

        if (!string.IsNullOrWhiteSpace(value))
        {
            return value.Trim();
        }

        Console.WriteLine($"Unos ne sme biti prazan.");
    }
}

var username = TextInput("Korisničko ime:");
var city = TextInput("Grad:");
int age;
while (true)
{
    Console.Write("Godine: ");
    var value = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(value))
    {
        Console.WriteLine($"Unos ne sme biti prazan.");
        continue;
    }

    if (!int.TryParse(value, out var number))
    {
        Console.WriteLine($"Unos mora biti broj.");
        continue;
    }

    if (number <= 0)
    {
        Console.WriteLine($"Unos mora biti pozitivan broj.");
        continue;
    }

    age = number;
    break;
}

string phoneNumber;
while (true)
{
    Console.Write("Broj telefona: ");
    phoneNumber = Console.ReadLine()?.Trim();

    if (string.IsNullOrWhiteSpace(phoneNumber))
    {
        Console.WriteLine($"Unos ne sme biti prazan.");
        continue;
    }

    if (!phoneNumber.All(char.IsDigit))
    {
        Console.WriteLine($"Unos mora sadržati samo cifre.");
        continue;
    }
    break;
}

var registration = new RegistrationDTO(username, city, age, phoneNumber);

var connection = new HubConnectionBuilder()
    .WithUrl("http://localhost:5000/cupidHub")
    .Build();

var consoleLock = new object();
var waitingForAcknowledgement = false;

connection.On<string>("SystemMessage", message =>
{
    lock (consoleLock)
    {
        Console.WriteLine(message);
    }
});

connection.On<LoveLetterDto>("ReceiveLoveLetter", letter =>
{
    lock (consoleLock)
    {
        waitingForAcknowledgement = true;

        Console.WriteLine();
        Console.WriteLine("Stiglo je pismo.");
        Console.WriteLine($"Od: {letter.FromUsername}");
        Console.WriteLine($"Grad: {letter.FromCity}");
        Console.WriteLine($"Godine: {letter.FromAge}");

        if (!string.IsNullOrWhiteSpace(letter.FromPhoneNumber))
        {
            Console.WriteLine($"Telefon: {letter.FromPhoneNumber}");
        }

        Console.WriteLine($"Poruka: {letter.Message}");
        Console.WriteLine("Pritisni Enter da potvrdis prijem pisma.");
    }
});

await connection.StartAsync();

var registerResult = await connection.InvokeAsync<ResultDTO>("InitSinglePerson", registration);
if (!registerResult.Success)
{
    Console.WriteLine("Registracija nije uspela: " + registerResult.Message);
    return;
}

Console.WriteLine(registerResult.Message);
Console.WriteLine("Komande: /block username, /unblock username, /exit");

while (true)
{
    var line = Console.ReadLine();
    if (line is null)
    {
        continue;
    }

    var command = line.Trim();

    if (command.Length == 0)
    {
        if (waitingForAcknowledgement)
        {
            await connection.InvokeAsync("AcknowledgeLetter");
            waitingForAcknowledgement = false;
        }

        continue;
    }

    if (command.Equals("/exit", StringComparison.OrdinalIgnoreCase))
    {
        break;
    }

    if (command.StartsWith("/block ", StringComparison.OrdinalIgnoreCase))
    {
        var usernameToBlock = command.Split(' ', 2)[1].Trim();
        await connection.InvokeAsync("BlockUser", usernameToBlock);
        continue;
    }

    if (command.StartsWith("/unblock ", StringComparison.OrdinalIgnoreCase))
    {
        var usernameToBlock = command.Split(' ', 2)[1].Trim();
        await connection.InvokeAsync<string>("UnBlockUser", usernameToBlock);
        
        continue;
    }

    Console.WriteLine("Nepoznata komanda.");
}

await connection.StopAsync();

