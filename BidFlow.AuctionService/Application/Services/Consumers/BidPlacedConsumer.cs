using Bidflow.Contracts.Events;
using BidFlow.AuctionService.Infrastructure.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace BidFlow.AuctionService.Application.Services.Consumers
{
    public class BidPlacedConsumer : IConsumer<BidPlaceEvent>
    {
        private readonly ILogger<BidPlacedConsumer> _logger;
        private readonly AuctionDbContext _context;

        public BidPlacedConsumer(AuctionDbContext context, ILogger<BidPlacedConsumer> logger)
        {
            _context = context;
            _logger = logger;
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
            _logger.LogInformation("Auction {AuctionId} price updated to {Amount}",
            message.AuctionId,
            message.Amount);
        }
    }
}
