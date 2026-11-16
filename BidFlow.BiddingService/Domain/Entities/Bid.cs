namespace BidFlow.BiddingService.Domain.Entities
{
    public class Bid
    {
        public Guid BidId { get; set; } = Guid.NewGuid();
        public Guid AuctionId { get; set; }
        public Guid BidderId { get; set; }
        public decimal Amount { get; set; }
        public DateTime CreatedTime { get; set; } = DateTime.UtcNow;
    }
}
