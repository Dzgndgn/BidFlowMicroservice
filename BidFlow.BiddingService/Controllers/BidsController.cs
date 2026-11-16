using BidFlow.BiddingService.Application.Dtos;
using BidFlow.BiddingService.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace BidFlow.BiddingService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BidsController : ControllerBase
    {
        private readonly IBidService _bidService;

        public BidsController(IBidService bidService)
        {
            _bidService = bidService;
        }
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> PlaceBid(CreateBidDto dto)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userId, out var resultId))
                return Unauthorized();
            try
            {
                var bid = await _bidService.PlaceBidAsync(dto, resultId);
                return StatusCode(StatusCodes.Status201Created, bid);
            }
            catch(ArgumentException ex)
            {
                return BadRequest(new {message =  ex.Message});
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }


        }
    }
}
