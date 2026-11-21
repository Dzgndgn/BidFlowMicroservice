using Bidflow.Contracts.Events;
using BidFlow.AuctionService.Infrastructure.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace BidFlow.AuctionService.Application.Services
{
    public class AuctionLifeCycleWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _serviceScopeFactory;

        public AuctionLifeCycleWorker(IServiceScopeFactory serviceScopeFactory)
        {
            _serviceScopeFactory = serviceScopeFactory;
        }
        protected override async Task ExecuteAsync(CancellationToken cancellationToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
            do
            {
                try
                {
                    await UpdateAuctionStatusesAsync(cancellationToken);
                }
                catch (OperationCanceledException)
                    when (cancellationToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Auction lifecycle error:{ex.Message}");
                }
            }
            while (await timer.WaitForNextTickAsync(cancellationToken));
        }
        private async Task UpdateAuctionStatusesAsync(CancellationToken cancellationToken)
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AuctionDbContext>();
            var cache = scope.ServiceProvider.GetRequiredService<IDistributedCache>();
            var publishEndpoint = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();
            var now = DateTime.UtcNow;
            var auctionsToActivate = await context.Auctions
                .Where(a =>
                    a.status == Domain.AuctionTypesEnums.Scheduled &&
                    a.StartingTime <= now &&
                    a.EndTime > now)
                .Select(a => a.AuctionId)
                .ToListAsync(cancellationToken);
            var activatedCount =await context.Auctions.Where(a =>
            a.status == Domain.AuctionTypesEnums.Scheduled &&
            a.StartingTime <= now &&
            a.EndTime > now).ExecuteUpdateAsync(setters => setters.SetProperty(a => a.status, Domain.AuctionTypesEnums.Open), cancellationToken);

            Console.WriteLine($"Activated auctions: {activatedCount}");
            var auctionstoCompete = await context.Auctions.Where(a =>
            (a.status == Domain.AuctionTypesEnums.Open || a.status == Domain.AuctionTypesEnums.Scheduled) &&
            a.EndTime <= now
            ).Select(a => a.AuctionId).ToListAsync();
            var finalizingCount = await FinalizeExpiredAuctionsAsync(context, publishEndpoint, cancellationToken);
            
            Console.WriteLine($"Completed auctions: {finalizingCount}");
            var changedAuctions = auctionsToActivate.Concat(auctionstoCompete).Distinct();
            foreach (var AuctionId in changedAuctions)
            {
                var cachekey = $"auction:{AuctionId}";
                await cache.RemoveAsync(cachekey, cancellationToken);
                Console.WriteLine($"Cache invalided auctions :{AuctionId}");
            }
        }

        private async Task<List<Guid>> FinalizeExpiredAuctionsAsync(AuctionDbContext context,IPublishEndpoint endpoint,CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            await using var transaction = await context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable, cancellationToken
                );
            var expiredAuctions = await context.Auctions.Where(a => (
            a.status == Domain.AuctionTypesEnums.Open || a.status == Domain.AuctionTypesEnums.Scheduled
            ) && a.EndTime <= now).ToListAsync(cancellationToken);
            foreach (var item in expiredAuctions)
            {
                item.status = Domain.AuctionTypesEnums.Finalizing;
                await endpoint.Publish(new AuctionFinalizationRequest
                (
                    item.AuctionId,
                    item.EndTime
                ),cancellationToken);
            }
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return expiredAuctions.Select(a => a.AuctionId).ToList();
        }
    }
}
