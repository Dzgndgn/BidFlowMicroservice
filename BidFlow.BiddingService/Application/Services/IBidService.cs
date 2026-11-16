using BidFlow.BiddingService.Application.Dtos;
using BidFlow.BiddingService.Domain.Entities;

namespace BidFlow.BiddingService.Application.Services
{
    public interface IBidService
    {
        Task<Bid> PlaceBidAsync(CreateBidDto dto, Guid bidderId);
    }
}
