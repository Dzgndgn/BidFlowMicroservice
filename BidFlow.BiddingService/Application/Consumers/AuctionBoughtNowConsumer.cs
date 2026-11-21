using Bidflow.Contracts.Events;
using BidFlow.BiddingService.Infrastructrue.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace BidFlow.BiddingService.Application.Consumers
{
    public class AuctionBoughtNowConsumer : IConsumer<AuctionBoughtNowEvent>
    {
        private readonly BiddingDbContext _context;

        public AuctionBoughtNowConsumer(BiddingDbContext context)
        {
            _context = context;
        }

        public async Task Consume(ConsumeContext<AuctionBoughtNowEvent> context)
        {
            var auctionId = context.Message.AuctionId;
            var affectedRows = await _context.AuctionBidStates.Where(x => x.AuctionId == auctionId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.isClosed, true), context.CancellationToken);
            if (affectedRows == 0)
                throw new InvalidOperationException($"Auction bid state not found :{auctionId}");
            Console.WriteLine($"Auction {auctionId} is cloese for bidding");

        }
    }
}
