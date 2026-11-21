using Bidflow.Contracts.Events;
using BidFlow.BiddingService.Application.Dtos;
using BidFlow.BiddingService.Domain.Entities;
using BidFlow.BiddingService.Infrastructrue.Clients;
using BidFlow.BiddingService.Infrastructrue.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace BidFlow.BiddingService.Application.Services
{
    public class BidService : IBidService
    {
        private readonly IAuctionClient auctionClient;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly BiddingDbContext _context;

        public BidService(IAuctionClient auctionClient, BiddingDbContext context, IPublishEndpoint publishEndpoint)
        {
            this.auctionClient = auctionClient;
            _context = context;
            _publishEndpoint = publishEndpoint;
        }

        public async Task<Bid> PlaceBidAsync(CreateBidDto dto, Guid bidderId)
        {
            if (dto.AuctionId == Guid.Empty)
                throw new ArgumentException("AuctionId is required.");

            if (bidderId == Guid.Empty)
                throw new ArgumentException("BidderId is required.");

            if (dto.Amount <= 0)
                throw new ArgumentException("Bid amount must be positive.");

            // 1. AuctionService'ten bilgileri al
            var auction = await auctionClient.GetAuctionAsync(dto.AuctionId);

            if (auction == null)
                throw new KeyNotFoundException("Auction not found.");

            if (auction.status != AuctionTypesEnum.Open)
                throw new InvalidOperationException("Auction is not active.");

            if (auction.SellerId == bidderId)
                throw new InvalidOperationException(
                    "You cannot bid on your own auction.");

            if (auction.EndTime <= DateTime.UtcNow)
                throw new InvalidOperationException(
                    "Auction has already ended.");

            await using var transaction = await _context.Database.BeginTransactionAsync();

            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"""
                    INSERT INTO "AuctionBidStates"
                        ("AuctionId","CurrentPrice","isClosed")
                    VALUES
                        ({dto.AuctionId},{auction.startingPrice},false)
                    ON CONFLICT ("AuctionId") DO NOTHING
                    """
                );

            var state = await _context.AuctionBidStates.FromSqlInterpolated(
                $"""
                    SELECT * FROM "AuctionBidStates"
                    WHERE "AuctionId" ={dto.AuctionId}
                    FOR UPDATE
                """
                ).SingleAsync();
            if (state.isClosed)
                throw new InvalidOperationException("Auction is closed , new bids are not accepted");

            const decimal minimumIncrement = 100m;
            if (dto.Amount < state.CurrentPrice + minimumIncrement)
                throw new InvalidOperationException($"Minimum bid amount is " +
            $"{state.CurrentPrice + minimumIncrement}.");
            if (auction.EndTime <= DateTime.UtcNow)
                throw new InvalidOperationException("Auction has already ended");
            var bid = new Bid
            {
                Amount = dto.Amount,
                CreatedTime = DateTime.UtcNow,
                AuctionId = dto.AuctionId,
                BidderId = bidderId
            };
            await _context.Bids.AddAsync(bid);
            state.CurrentPrice = bid.Amount;
            state.HighestBidderId = bidderId;
            state.HighestBidId = bid.BidId;

            await _context.SaveChangesAsync();
            await _publishEndpoint.Publish(new BidPlaceEvent(
                bid.BidId,
                bid.AuctionId,
                bid.BidderId,
                bid.Amount,
                bid.CreatedTime
                ));
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            
            return bid;
        }
    }
}
