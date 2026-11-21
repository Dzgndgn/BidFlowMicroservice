using System;
using System.Collections.Generic;
using System.Text;

namespace Bidflow.Contracts.Events
{
    public record AuctionBoughtNowEvent
    (
         Guid AuctionId,
        Guid BuyerId,
        decimal Price,
        DateTime CompletedAt
        );
}
