using Cupid.Contracts;
using Cupid.Server.Services;
using Microsoft.AspNetCore.SignalR;

namespace Cupid.Server.Hubs;

public sealed class CupidHub : Hub<IPersonClient>
{
    private readonly PersonRegistry _registry;

    public CupidHub(PersonRegistry registry)
    {
        _registry = registry;
    }

    public Task<ResultDTO> InitSinglePerson(RegistrationDTO registration)
    {
        var result = _registry.Register(Context.ConnectionId, registration);
        return Task.FromResult(result);
    }

    public async Task AcknowledgeLetter()
    {
        var result = _registry.AcknowledgeLetter(Context.ConnectionId);
        await Clients.Caller.SystemMessage(result);
    }

    public async Task BlockUser(string username)
    {
        var result = _registry.BlockUser(Context.ConnectionId, username);
        await Clients.Caller.SystemMessage(result);
    }

    public async Task UnBlockUser(string username)
    {
        var result = _registry.UnBlockUser(Context.ConnectionId, username);
        await Clients.Caller.SystemMessage(result);
    }


    public Task<IList<UserDTO>> GetRegisteredPeople()
    {
        return Task.FromResult(_registry.GetRegisteredPeople());
    }

    public async Task<Boolean> DeliverLoveLetter(LoveLetterDeliveryRequest request)
    {
        var receiverConnectionId = _registry.BeginLetterDelivery(request.ReceiverUsername, request.Letter);
        if (string.IsNullOrWhiteSpace(receiverConnectionId))
        {
            return false;
        }

        try
        {
            await Clients.Client(receiverConnectionId).ReceiveLoveLetter(request.Letter);
            return true;
        }
        catch (Exception ex) { 
            return false;
        }
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        _registry.Disconnect(Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }
}
