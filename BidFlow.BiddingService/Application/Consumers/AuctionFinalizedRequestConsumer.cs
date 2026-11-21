using Bidflow.Contracts.Events;
using BidFlow.BiddingService.Infrastructrue.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace BidFlow.BiddingService.Application.Consumers
{
    public class AuctionFinalizedRequestConsumer : IConsumer<AuctionFinalizationRequest>
    {
        private readonly BiddingDbContext _context;

        public AuctionFinalizedRequestConsumer(BiddingDbContext context)
        {
            _context = context;
        }

        public async Task Consume(ConsumeContext<AuctionFinalizationRequest> context)
        {
            var auctionId = context.Message.AuctionId;
            var endTime = context.Message.EndtTime;

            var winningBid = await _context.Bids.AsNoTracking().Where(b => b.AuctionId == auctionId && b.CreatedTime < endTime)
                .OrderByDescending(b => b.Amount).ThenBy(x => x.CreatedTime).ThenBy(x => x.BidId).FirstOrDefaultAsync(context.CancellationToken);

            Guid? winnerId = winningBid?.BidderId;
            decimal? finalPrice = winningBid?.Amount;
            Console.WriteLine(
               $"Auction: {auctionId}, Winner: {winnerId}, Price: {finalPrice}");
            await context.Publish(new AuctionFinalizedEvent(auctionId, winnerId, finalPrice, DateTime.UtcNow), context.CancellationToken);

        }
    }
}
