using System;
using System.Collections.Generic;
using System.Text;

namespace Bidflow.Contracts.Events
{
    public record BidPlaceEvent
    (
        Guid BidId,
        Guid AuctionId,
        Guid BidderId,
        decimal Amount,
        DateTime CreatedAt
    );
}
