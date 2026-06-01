namespace Cupid.Contracts;

public interface IPersonClient
{
    Task ReceiveLoveLetter(LoveLetterDto letter);
    Task SystemMessage(string message);
}
