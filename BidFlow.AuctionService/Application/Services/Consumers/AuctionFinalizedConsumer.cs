using Bidflow.Contracts.Events;
using BidFlow.AuctionService.Application.Services.Hubs;
using BidFlow.AuctionService.Infrastructure.Persistence;
using MassTransit;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace BidFlow.AuctionService.Application.Services.Consumers
{
    public class AuctionFinalizedConsumer : IConsumer<AuctionFinalizedEvent>
    {
        private readonly AuctionDbContext _context;
        private readonly IDistributedCache _cache;
        private readonly IHubContext<AuctionHub> _contextHub;

        public AuctionFinalizedConsumer(IDistributedCache cache, AuctionDbContext context, IHubContext<AuctionHub> contextHub)
        {
            _cache = cache;
            _context = context;
            _contextHub = contextHub;
        }

        public async Task Consume(ConsumeContext<AuctionFinalizedEvent> context)
        {
            var message = context.Message;
            var auction = await _context.Auctions.FirstOrDefaultAsync(a => a.AuctionId == message.AuctionId, context.CancellationToken);
            if (auction == null)
                throw new InvalidOperationException($"Auction not found{message.AuctionId}");
            if (auction.status == Domain.AuctionTypesEnums.Completed)
                return;
            if (auction.status != Domain.AuctionTypesEnums.Finalizing)
                throw new InvalidOperationException("Auction is not finalize state");
            auction.WinnerId = message.WinnerId;
            auction.FinalPrice = message.FinalPrice;
            auction.CompletedAt = message.CompletedAt;
            auction.CompleteReason = Domain.AuctionCompleteReason.TimeExpired;
            auction.status = Domain.AuctionTypesEnums.Completed;
            await _context.SaveChangesAsync(context.CancellationToken);
            await _cache.RemoveAsync($"auction:{auction.AuctionId}", context.CancellationToken);
            Console.WriteLine(
                $"Auction completed: {message.AuctionId}, " +
                $"Winner: {message.WinnerId}, " +
                $"Price: {message.FinalPrice}");
            await _contextHub.Clients.Group($"auction-{message.AuctionId}")
                .SendAsync("Auction completed", new
                {
                    AuctionId = message.AuctionId,
                    WinnerId = message.WinnerId,
                    FinalPrice = message.FinalPrice,
                    CompleteReason = "TimeExpired",
                    CompletedAt = message.CompletedAt
                }, context.CancellationToken);

        }
    }
}
