using Cupid.Contracts;

namespace Cupid.Server.Services;

public sealed class PersonRegistry
{
    private readonly object _gate = new();
    private readonly Dictionary<string, PersonState> _peopleByUsername = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _usernameByConnectionId = new(StringComparer.OrdinalIgnoreCase);

    public ResultDTO Register(string connectionId, RegistrationDTO registration)
    {
        var validationError = ValidateRegistration(registration);
        if (validationError is not null)
        {
            return new ResultDTO(false, validationError);
        }

        var username = registration.Username.Trim();
        var city = registration.City.Trim();
        var phone = registration.PhoneNumber.Trim();

        lock (_gate)
        {
            if (_peopleByUsername.TryGetValue(username, out var existing) &&
                !string.Equals(existing.ConnectionId, connectionId))
            {
                return new ResultDTO(false, "Vec postoji nalog sa istim imenom.");
            }

            if (existing is null)
            {
                existing = new PersonState(username, city, registration.Age, phone, connectionId);
                _peopleByUsername[username] = existing;
            }
            else
            {
                existing.City = city;
                existing.Age = registration.Age;
                existing.PhoneNumber = phone;
                existing.ConnectionId = connectionId;
                existing.IsWaitingForAcknowledgement = false;
            }

            _usernameByConnectionId[connectionId] = username;
            return new ResultDTO(true, "Uspesno ste ulogovani.");
        }
    }

    public string AcknowledgeLetter(string connectionId)
    {
        lock (_gate)
        {
            if (!TryGetCurrentPerson(connectionId, out var person))
            {
                return "Niste registrovani.";
            }

            if (!person.IsWaitingForAcknowledgement)
            {
                return "Nemate pismo na cekanju.";
            }

            person.IsWaitingForAcknowledgement = false;
            return "Pismo potvrdjeno.";
        }
    }

    public string BlockUser(string connectionId, string usernameToBlock)
    {
        if (string.IsNullOrWhiteSpace(usernameToBlock))
        {
            return "Ime nije primjeno, probajte opet.";
        }

        var normalizedUsername = usernameToBlock.Trim();

        lock (_gate)
        {
            if (!TryGetCurrentPerson(connectionId, out var person))
            {
                return "Niste registrovani.";
            }

            person.BlockedUsernames.Add(normalizedUsername);
            return $"Korisnik '{normalizedUsername}' blokiran.";
        }
    }

    public string UnBlockUser(string connectionId, string usernameToUnblock)
    {
        if (string.IsNullOrWhiteSpace(usernameToUnblock))
        {
            return "Ime nije primjeno, probajte opet.";
        }

        var normalizedUsername = usernameToUnblock.Trim();

        lock (_gate)
        {
            if (!TryGetCurrentPerson(connectionId, out var person))
            {
                return "Niste registrovani.";
            }
            
            if(person.BlockedUsernames.Remove(normalizedUsername))
            {
                return $"Korisnik '{normalizedUsername}' odblokiran.";
            }

            return "Korisnik nije blokiran.";
        }
    }

    public void Disconnect(string connectionId)
    {
        lock (_gate)
        {
            if (!_usernameByConnectionId.Remove(connectionId, out var username))
            {
                return;
            }

            _peopleByUsername.Remove(username);
        }
    }

    public IList<UserDTO> GetRegisteredPeople()
    {
        lock (_gate)
        {
            return _peopleByUsername.Values
                .Where(person => !string.IsNullOrWhiteSpace(person.ConnectionId))
                .Select(person => new UserDTO(
                    person.Username,
                    person.City,
                    person.Age,
                    person.PhoneNumber,
                    person.IsWaitingForAcknowledgement,
                    person.BlockedUsernames.ToArray()))
                .ToList();
        }
    }

    public string BeginLetterDelivery(string receiverUsername, LoveLetterDto letter)
    {
        lock (_gate)
        {
            if (!_peopleByUsername.TryGetValue(receiverUsername.Trim(), out var receiver))
            {
                return "";
            }

            receiver.IsWaitingForAcknowledgement = true;
            return receiver.ConnectionId ?? "";
        }
    }

    public void CancelPendingLetter(string receiverUsername)
    {
        lock (_gate)
        {
            if (_peopleByUsername.TryGetValue(receiverUsername, out var person))
            {
                person.IsWaitingForAcknowledgement = false;
            }
        }
    }

    private bool TryGetCurrentPerson(string connectionId, out PersonState person)
    {
        person = null!;

        if (!_usernameByConnectionId.TryGetValue(connectionId, out var username))
        {
            return false;
        }

        return _peopleByUsername.TryGetValue(username, out person!);
    }

    private static string? ValidateRegistration(RegistrationDTO registration)
    {
        if (string.IsNullOrWhiteSpace(registration.Username))
        {
            return "Korisnicko ime ne moze biti prazno.";
        }

        if (string.IsNullOrWhiteSpace(registration.City))
        {
            return "Ime grada ne moze biti prazno.";
        }

        if (registration.Age <= 0)
        {
            return "Godine ne mogu biti prazne.";
        }

        if (string.IsNullOrWhiteSpace(registration.PhoneNumber))
        {
            return "Broj telefona ne moze biti prazan.";
        }

        var phone = registration.PhoneNumber.Trim();

        if (!phone.All(char.IsDigit))
        {
            return "Broj telefona mora sadrzati samo cifre.";
        }

        return null;
    }

    private sealed class PersonState
    {
        public PersonState(string username, string city, int age, string phoneNumber, string connectionId)
        {
            Username = username;
            City = city;
            Age = age;
            PhoneNumber = phoneNumber;
            ConnectionId = connectionId;
        }

        public string Username { get; }
        public string City { get; set; }
        public int Age { get; set; }
        public string PhoneNumber { get; set; }
        public string? ConnectionId { get; set; }
        public bool IsWaitingForAcknowledgement { get; set; }
        public HashSet<string> BlockedUsernames { get; } = new(StringComparer.OrdinalIgnoreCase);
    }
}
