using DeveloperChallenge;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Sqids;

namespace HotelsApiFunctions
{
    internal class Program
    {
        static void Main(string[] args)
        {

            var host = new HostBuilder()
                .ConfigureFunctionsWebApplication()            
                .ConfigureServices(services  =>
                { 
                    var dBConnectionString = Environment.GetEnvironmentVariable("ConnectionStrings:DefaultConnection");
                    services.AddOpenTelemetry().UseFunctionsWorkerDefaults();
                    services.AddSingleton(new SqidsEncoder<int>(new()
                    {
                        Alphabet = "2pKB0eLxIhfd5GMH3qQREN9XaVPl7bUDtzZFoAjiwv6WgYumrcJ14yCnskT8SO",
                        MinLength = 8,
                    }));
                    services.AddDbContext<DataAccess.HotelsDbContext>(options =>
                    options.UseSqlServer(dBConnectionString,
                    options => options.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));
                    services.AddScoped<IHotelService, HotelService>();
                    services.AddScoped<IBookingService, BookingService>();
                    services.AddScoped<IRoomBookingService, RoomBookingService>();
                })
                .Build();

            host.Run();
        }
    }
}