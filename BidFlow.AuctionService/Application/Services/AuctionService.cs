using Bidflow.Contracts.Events;
using BidFlow.AuctionService.Application.Dtos;
using BidFlow.AuctionService.Application.Services.Hubs;
using BidFlow.AuctionService.Domain;
using BidFlow.AuctionService.Domain.Entities;
using BidFlow.AuctionService.Infrastructure.Persistence;
using MassTransit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;

namespace BidFlow.AuctionService.Application.Services
{
    public class AuctionService : IAuctionService
    {
        private readonly AuctionDbContext _context;
        private readonly IDistributedCache _cache;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly IHubContext<AuctionHub> hubContext;

        public AuctionService(AuctionDbContext context, IDistributedCache cache, IPublishEndpoint publishEndpoint, IHubContext<AuctionHub> hubContext)
        {
            _context = context;
            _cache = cache;
            _publishEndpoint = publishEndpoint;
            this.hubContext = hubContext;
        }

        public async Task<bool> buyNowAsync(Guid auctionId, Guid buyerId)
        {
            if (buyerId == Guid.Empty)
                throw new UnauthorizedAccessException("Buyer identity is required");
            var now = DateTime.UtcNow;
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var affectedRows = await _context.Auctions.Where(a => a.AuctionId == auctionId &&
                a.status == AuctionTypesEnums.Open &&
                a.SellerId != buyerId &&
                a.BuyNowPrice.HasValue &&
                a.BuyNowPrice.Value > 0
            ).ExecuteUpdateAsync(x => x.SetProperty(y => y.status, AuctionTypesEnums.Completed).SetProperty(y => y.WinnerId, (Guid?)buyerId)
            .SetProperty(Y => Y.FinalPrice, Y => Y.BuyNowPrice)
            .SetProperty(y => y.CompletedAt, (DateTime?)now)
            .SetProperty(y => y.CompleteReason, AuctionCompleteReason.BuyNow));
            if (affectedRows == 0)
            {
                await transaction.RollbackAsync();
                return false;
            }
            var auction = await _context.Auctions.AsNoTracking().Where(x => x.AuctionId == auctionId)
                .Select(a => new { a.BuyNowPrice }).SingleAsync();
            await _publishEndpoint.Publish(new AuctionBoughtNowEvent(auctionId, buyerId, auction.BuyNowPrice.Value, now));
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            await _cache.RemoveAsync($"auction:{auctionId}");
            await hubContext.Clients.Group($"auction-{auctionId}")
                .SendAsync("AuctionCompleted", new
                {
                    AuctionId = auctionId,
                    WinnerId = buyerId,
                    FinalPrice = auction.BuyNowPrice,
                    CompletedAt = now,
                    CompleteReason = "BuyNow"
                });
            return true;
        }

        public async Task<Auction> CreateAuctionAsync(CreateAuctionDto dto, Guid SellerId)
        {
            if(string.IsNullOrWhiteSpace(dto.Title))
                throw new ArgumentException("Title is required.");
            if (string.IsNullOrWhiteSpace(dto.Description))
                throw new ArgumentException("Description is required.");
            if(dto.StartingPrice <= 0)
                throw new ArgumentException("Starting price must be greater than zero.");
            if(dto.StartTime < DateTime.UtcNow)
                throw new ArgumentException("Start time cannot be in the past.");
            if(dto.EndTime <= dto.StartTime)
                throw new ArgumentException("End time must be after start time.");
            var auction = new Auction
            {
                Title = dto.Title,
                Description = dto.Description,
                StartingPrice = dto.StartingPrice,
                CurrentPrice = dto.StartingPrice,
                StartingTime = dto.StartTime,
                EndTime = dto.EndTime,
                status = Domain.AuctionTypesEnums.Draft,
                SellerId = SellerId
            };
            await _context.Auctions.AddAsync(auction);
            await _context.SaveChangesAsync();
            return auction;
        }

        public async Task DeleteAuctionAsync(Guid auctionId, Guid sellerId)
        {
            var auction =await _context.Auctions.FirstOrDefaultAsync(a => a.AuctionId == auctionId && a.SellerId == sellerId);
            if (auction == null)
                throw new Exception("Cannot delete this auction");
            _context.Auctions.Remove(auction);
            await _context.SaveChangesAsync();
            var cachekey = $"auction:{auction.AuctionId}";
            await _cache.RemoveAsync(cachekey);
        }

        
        public async Task<List<Auction>> GetAllAuctionsAsync()
        {
            var Auctions = await _context.Auctions.AsNoTracking().Where(a=>
            a.status == AuctionTypesEnums.Open ||
            a.status == AuctionTypesEnums.Scheduled ||
            a.status == AuctionTypesEnums.Completed
            ).ToListAsync();
            if(Auctions == null)
                throw new Exception("No auctions found.");
            return Auctions;
        }
        
        public async Task<Auction> GetAuctionAsync(Guid Id,Guid? sellerId)
        {
            var cachekey = $"auction:{Id}";
            var cachedAuction = await _cache.GetStringAsync(cachekey);
            Auction? auction;
            if(cachedAuction != null)
            {
                Console.WriteLine("Cache HIT");
                auction = JsonSerializer.Deserialize<Auction>(cachedAuction);
            }
            else
            {
                Console.WriteLine("CACHE MISS");
                auction = await _context.Auctions.AsNoTracking().FirstOrDefaultAsync(x => x.AuctionId == Id);
                if (auction == null)
                    return null;
                await _cache.SetStringAsync(cachekey, JsonSerializer.Serialize(auction),
                    new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1) });

            }
            if (auction == null)
                return null;
            if(auction.status == AuctionTypesEnums.Draft ||
                auction.status == AuctionTypesEnums.Cancelled
                )
            {
                if (auction.SellerId != sellerId)
                    return null;
            }
            return auction;
        }

        public async Task<List<Auction>> GetMyAuctionsAsync(Guid sellerId)
        {
            var auctions = await _context.Auctions.AsNoTracking().Where(a => a.SellerId == sellerId).ToListAsync();
            return auctions;
        }

        public async Task<Auction?> PublishAuctionAsync(Guid auctionId, Guid sellerId)
        {
            var auction =await _context.Auctions.FirstOrDefaultAsync(a => a.AuctionId == auctionId && a.SellerId == sellerId);
            if(auction == null)
                throw new Exception("Cannot publish this auction");
            if(auction.status != AuctionTypesEnums.Draft)
                throw new InvalidOperationException("Only draft auctions can be published.");
            var now = DateTime.UtcNow;
           
            if (auction.EndTime <= now)
                throw new InvalidOperationException(
                    "Auction has already expired.");
            auction.status = auction.StartingTime > now
                    ? AuctionTypesEnums.Scheduled
                    : AuctionTypesEnums.Open;
            await _context.SaveChangesAsync();
            var cachekey = $"auction:{auction.AuctionId}";
            await _cache.RemoveAsync(cachekey);
            return auction;
        }

        public async Task<Auction> UpdateAuctionAsync(Guid auctionId, UpdateAuctionDto dto, Guid sellerId)
        {
            var auction = await _context.Auctions.FirstOrDefaultAsync(a => a.AuctionId == auctionId && a.SellerId == sellerId);
            if(auction == null)
                throw new Exception("Cannot update this auction");
            if (auction.SellerId != sellerId)
                throw new UnauthorizedAccessException(
                    "You cannot update another user's auction.");

            if (auction.status != AuctionTypesEnums.Draft)
                throw new InvalidOperationException(
                    "Only draft auctions can be updated.");

            if (string.IsNullOrWhiteSpace(dto.Title))
                throw new ArgumentException("Title is required.");

            if (dto.StartingPrice <= 0)
                throw new ArgumentException("Starting price must be positive.");

            if (dto.StartTime <= DateTime.UtcNow)
                throw new ArgumentException("Start time must be in the future.");

            if (dto.EndTime <= dto.StartTime)
                throw new ArgumentException("End time must be after start time.");

            auction.Title = dto.Title;
            auction.Description = dto.Description;
            auction.StartingPrice = dto.StartingPrice;
            auction.CurrentPrice = dto.StartingPrice;
            auction.StartingTime = dto.StartTime;
            auction.EndTime = dto.EndTime;

            await _context.SaveChangesAsync();
            var cachekey = $"auction:{auction.AuctionId}";
            await _cache.RemoveAsync(cachekey);
            return auction;
        }

    }
}
