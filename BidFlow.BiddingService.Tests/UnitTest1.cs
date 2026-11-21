using BidFlow.BiddingService.Application.Dtos;
using BidFlow.BiddingService.Application.Services;
using BidFlow.BiddingService.Infrastructrue.Clients;
using BidFlow.BiddingService.Infrastructrue.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;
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
    }
}
