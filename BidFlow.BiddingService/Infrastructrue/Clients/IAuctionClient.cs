using BidFlow.BiddingService.Application.Dtos;

namespace BidFlow.BiddingService.Infrastructrue.Clients
{
    public interface IAuctionClient
    {
        Task<AuctionResponseDto> GetAuctionAsync(Guid auctionId, CancellationToken token = default);
    }
}
