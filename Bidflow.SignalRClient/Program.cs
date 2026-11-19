using Microsoft.AspNetCore.SignalR.Client;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Bidflow.SignalRClient
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var huburl ="https://localhost:7001/hubs/auction";
            Console.WriteLine("AuctionId :");
            var input = Console.ReadLine();
            if(!Guid.TryParse(input,out var auctionId))
            {
                Console.WriteLine("Geçersiz auction Id");
                return;
            }
            var connection = new HubConnectionBuilder().WithUrl(huburl).WithAutomaticReconnect().Build();
            connection.On<BidUpdatedMessage>("BidUpdated", message =>
            {
                Console.WriteLine();
                Console.WriteLine("Ynei teklif");
                Console.WriteLine($"Auction :{message.AuctionId}");
                Console.WriteLine($"Current price:{message.CurrentPrice}");
            });
            await connection.StartAsync();
            Console.WriteLine("signal r bağlantısı kuruldu");
            await connection.InvokeAsync("JoinAuction", auctionId);
            Console.WriteLine($"auction-{auctionId} grubuna katıldın.");
            Console.WriteLine("Bildirimler bekleniyor...");
            Console.WriteLine("Çıkmak için Enter'a bas.");
            await connection.DisposeAsync();
        }
        public class BidUpdatedMessage
        {
            public Guid AuctionId { get; set; }
            public decimal CurrentPrice { get; set; }
        }
    }
}
