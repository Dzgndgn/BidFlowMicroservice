using BidFlow.BiddingService.Application.Dtos;
using Newtonsoft.Json;
using System.Net;
using System.Text.Json.Serialization;

namespace BidFlow.BiddingService.Infrastructrue.Clients
{
    public class AuctionClient : IAuctionClient
    {
        private readonly HttpClient _HttpClient;

        public AuctionClient(HttpClient httpClient)
        {
            _HttpClient = httpClient;
        }

        public async Task<AuctionResponseDto> GetAuctionAsync(Guid auctionId, CancellationToken token = default)
        {
            using var response = await _HttpClient.GetAsync($"api/auctions/{auctionId}", token);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;
            response.EnsureSuccessStatusCode();
            var responseMessage = await response.Content.ReadAsStringAsync();
            var jsonDeserialize = JsonConvert.DeserializeObject<AuctionResponseDto>(responseMessage);
            return jsonDeserialize;
        }
    }
}
