using Microsoft.AspNetCore.SignalR;

namespace BidFlow.AuctionService.Application.Services.Hubs
{
    public class AuctionHub : Hub
    {
        public async Task JoinAuction(Guid auctionId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"auction-{auctionId}");
        }
        public async Task LeaveAuction(Guid auctionId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"auction-{auctionId}");
        }
    }
}
