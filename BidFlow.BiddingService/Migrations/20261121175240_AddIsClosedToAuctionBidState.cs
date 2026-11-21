using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BidFlow.BiddingService.Migrations
{
    /// <inheritdoc />
    public partial class AddIsClosedToAuctionBidState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "isClosed",
                table: "AuctionBidStates",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "isClosed",
                table: "AuctionBidStates");
        }
    }
}
