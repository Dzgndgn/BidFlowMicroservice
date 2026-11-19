using Bidflow.Contracts.Events;
using BidFlow.AuctionService.Application.Services.Hubs;
using BidFlow.AuctionService.Infrastructure.Persistence;
using MassTransit;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace BidFlow.AuctionService.Application.Services.Consumers
{
    public class BidPlacedConsumer : IConsumer<BidPlaceEvent>
    {
        private readonly ILogger<BidPlacedConsumer> _logger;
        private readonly AuctionDbContext _context;
        private readonly IDistributedCache _cache;
        private readonly IHubContext<AuctionHub> _hubContext;

        public BidPlacedConsumer(AuctionDbContext context, ILogger<BidPlacedConsumer> logger, IDistributedCache cache, IHubContext<AuctionHub> hubContext)
        {
            _context = context;
            _logger = logger;
            _cache = cache;
            _hubContext = hubContext;
        }

        public async Task Consume(ConsumeContext<BidPlaceEvent> context)
        {
            var message = context.Message;
            _logger.LogInformation("BidplaceEvent received. BidId : {BidId}", message.BidId);
            var auction = await _context.Auctions.FirstOrDefaultAsync(a => a.AuctionId == message.AuctionId, context.CancellationToken);
            if (auction == null)
            {
                throw new InvalidOperationException(
                    $"Auction {message.AuctionId} not found.");
            }
            if (message.Amount <= auction.CurrentPrice)
                return;
            auction.CurrentPrice = message.Amount;
            await _context.SaveChangesAsync();
            var cachekey = $"auction:{message.AuctionId}";
            await _cache.RemoveAsync(cachekey,context.CancellationToken);
            await _hubContext.Clients.Group($"auction-{message.AuctionId}")
            .SendAsync("BidUpdated", new
            {
                AuctionId = message.AuctionId,
                CurrentPrice = message.Amount
            },context.CancellationToken);

            _logger.LogInformation("Auction {AuctionId} price updated to {Amount}",
            message.AuctionId,
            message.Amount);
        }
    }
}
