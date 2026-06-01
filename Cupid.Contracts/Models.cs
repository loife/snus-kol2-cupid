namespace Cupid.Contracts;

public sealed record RegistrationDTO(
    string Username,
    string City,
    int Age,
    string PhoneNumber);

public sealed record UserDTO(
    string Username,
    string City,
    int Age,
    string PhoneNumber,
    bool IsWaitingForAcknowledgement,
    IReadOnlyCollection<string> BlockedUsernames);

public sealed record LoveLetterDto(
    string FromUsername,
    string FromCity,
    int FromAge,
    string? FromPhoneNumber,
    string Message);

public sealed record LoveLetterDeliveryRequest(
    string ReceiverUsername,
    LoveLetterDto Letter);

public sealed record ResultDTO(
    bool Success,
    string Message);