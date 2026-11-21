using System;
using System.Collections.Generic;
using System.Text;

namespace Bidflow.Contracts.Events
{
    public record AuctionFinalizedEvent
    (
        Guid AuctionId,
        Guid? WinnerId,
        decimal? FinalPrice,
        DateTime CompletedAt
    );
}
