namespace BidFlow.BiddingService.Domain.Entities
{
    public class AuctionBidState
    {
        public Guid AuctionId { get; set; }
        public decimal CurrentPrice { get; set; }
        public Guid? HighestBidderId { get; set; }
        public Guid? HighestBidId { get; set; }
        public bool isClosed { get; set; } = false;
    }
}
