using BidFlow.BiddingService.Application.Dtos;
using BidFlow.BiddingService.Application.Services;
using BidFlow.BiddingService.Infrastructrue.Clients;
using BidFlow.BiddingService.Infrastructrue.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using FluentAssertions;
using Moq;

namespace BidFlow.BiddingService.Tests;

public class UnitTest1
{
    private readonly Mock<IAuctionClient> _clientMock;
    private readonly Mock<IPublishEndpoint> _publishEndpointMock;
    private readonly BiddingDbContext _context;
    private readonly BidService _bidService;
    public UnitTest1()
    {
        _clientMock = new Mock<IAuctionClient>();
        _publishEndpointMock = new Mock<IPublishEndpoint>();
        var options = new DbContextOptionsBuilder<BiddingDbContext>()
           .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        _context = new BiddingDbContext(options);
        _bidService = new BidService(_clientMock.Object,_context,_publishEndpointMock.Object);
       
    }
    [Fact]
    public async Task  Place_AuctionisEmpty()
    {
        var dto = new CreateBidDto
        {
            Amount = 1500,
            AuctionId = Guid.Empty
        };
        var BidderId = Guid.NewGuid();
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _bidService.PlaceBidAsync(dto, BidderId)
            );
        Assert.Equal("AuctionId is required.", exception.Message);
    }
    [Fact]
    public async Task PlaceBid_BidderisEmpty()
    {
        var dto = new CreateBidDto
        {
            AuctionId = Guid.NewGuid(),
            Amount = 1500
        };
        var bidderId = Guid.Empty;
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _bidService.PlaceBidAsync(dto, bidderId)
            );
        Assert.Equal("BidderId is required.", exception.Message);
    }
    [Theory]
    [InlineData(0)]
    [InlineData(-200)]
    public async Task PlaceBid_AmountisNotPositive(decimal amount)
    {
        
        var dto = new CreateBidDto
        {
            AuctionId = Guid.NewGuid(),
            Amount = amount
        };
        var bidderId = Guid.NewGuid();
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _bidService.PlaceBidAsync(dto, bidderId)
            );
        Assert.Equal("Bid amount must be positive.", exception.Message);
        _clientMock.Verify(x => x.GetAuctionAsync(It.IsAny<Guid>()), Times.Never());
    }
    [Fact]
    public async Task PlaceBidAuctionNotFound() {
        var dto = new CreateBidDto
        {
            AuctionId = Guid.NewGuid(),
            Amount = 1500
        };
        var bidderId = Guid.NewGuid();
        _clientMock.Setup(x => x.GetAuctionAsync(dto.AuctionId)).ReturnsAsync((AuctionResponseDto)null!);
        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _bidService.PlaceBidAsync(dto, bidderId)
            );
        Assert.Equal("Auction not found.", exception.Message);
        _clientMock.Verify(x => x.GetAuctionAsync(dto.AuctionId), Times.Once());
    }
    [Fact]
    public async Task PlaceAuctionisNotOpen()
    {
        var dto = new CreateBidDto
        {
            Amount = 1500,
            AuctionId = Guid.NewGuid()
        };
        var bidderId = Guid.NewGuid();
        var auction = new AuctionResponseDto
        {
            status = AuctionTypesEnum.Scheduled
        };
        _clientMock.Setup(x => x.GetAuctionAsync(dto.AuctionId)).ReturnsAsync(auction);
        //act kısmı
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _bidService.PlaceBidAsync(dto, bidderId)
            );
        Assert.Equal("Auction is not active.", exception.Message);
    }

    [Fact]
    public async Task PlaceBidBidderisSeller()
    {
        var bidderId = Guid.NewGuid();
        var dto = new CreateBidDto
        {
            Amount = 1500,
            AuctionId = Guid.NewGuid()
        };
        var auction = new AuctionResponseDto
        {
            status = AuctionTypesEnum.Open,
            SellerId = bidderId,
            EndTime = DateTime.UtcNow.AddHours(1)
        };
        _clientMock.Setup(x => x.GetAuctionAsync(dto.AuctionId)).ReturnsAsync(auction);
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _bidService.PlaceBidAsync(dto, bidderId)
            );
        Assert.Equal("You cannot bid on your own auction.",
        exception.Message);

    }
    [Fact]
    public async Task PlaceBidHasEnded()
    {
        var bidderId = Guid.NewGuid();
        var dto = new CreateBidDto
        {
            Amount = 1500,
            AuctionId = Guid.NewGuid()
        };
        var auction = new AuctionResponseDto
        {
            status = AuctionTypesEnum.Open,
            SellerId = Guid.NewGuid(),
            EndTime = DateTime.UtcNow.AddHours(-1)
        };
        _clientMock.Setup(x => x.GetAuctionAsync(dto.AuctionId)).ReturnsAsync(auction);
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _bidService.PlaceBidAsync(dto, bidderId)
            );
        Assert.Equal("Auction has already ended.", exception.Message);
    }
}
