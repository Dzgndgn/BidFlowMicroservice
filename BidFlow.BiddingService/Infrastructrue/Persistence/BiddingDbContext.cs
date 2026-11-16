using BidFlow.BiddingService.Domain.Entities;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace BidFlow.BiddingService.Infrastructrue.Persistence
{
    public class BiddingDbContext : DbContext
    {
        public BiddingDbContext(DbContextOptions<BiddingDbContext> options) : base(options)
        {
        }
        public DbSet<Bid> Bids { get; set; }
        public DbSet<AuctionBidState> AuctionBidStates { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<Bid>(entity =>
            {
                entity.HasKey(b => b.BidId);
                entity.Property(b => b.Amount).HasPrecision(18, 2).IsRequired();
                entity.HasIndex(b => new
                {
                    b.AuctionId,
                    b.CreatedTime
                });
            });
            modelBuilder.Entity<AuctionBidState>(entity =>
            {
                entity.HasKey(x => x.AuctionId);
                entity.Property(x => x.CurrentPrice).HasPrecision(18, 2);
            });
            modelBuilder.AddInboxStateEntity();
            modelBuilder.AddOutboxStateEntity();
            modelBuilder.AddOutboxMessageEntity();
        }
    }
}
