using System;
using System.Collections.Generic;
using System.Text;

namespace Bidflow.Contracts.Events
{
    public record AuctionFinalizationRequest
    (
        Guid AuctionId,
        DateTime EndtTime
    );
}
