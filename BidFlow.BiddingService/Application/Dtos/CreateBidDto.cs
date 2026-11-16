using System.ComponentModel.DataAnnotations;

namespace BidFlow.BiddingService.Application.Dtos
{
    public class CreateBidDto
    {
        [Required]
        public Guid AuctionId { get; set; }
        [Range(0.01,double.MaxValue)]
        public decimal Amount { get; set; }
    }
}
