namespace BidFlow.BiddingService.Application.Dtos
{
    public class AuctionResponseDto
    {
        public Guid AuctionId { get; set; }
        public Guid SellerId { get; set; }
        public decimal startingPrice { get; set; }
        public decimal CurrentPrice { get; set; }
        public DateTime StartingTime { get; set; }
        public DateTime EndTime { get; set; }
        public AuctionTypesEnum status { get; set; }

    }
    public enum AuctionTypesEnum
    {
        Draft = 1,
        Open = 2,
        Completed = 3,
        Cancelled = 4,
        Scheduled = 5

    }
}
