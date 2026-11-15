using Azure.Monitor.OpenTelemetry.Exporter;
using DeveloperChallenge;
using DeveloperChallenge.Validators;
using DeveloperChallenge.ViewModels;
using FluentValidation;
using Google.Protobuf.Compiler;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Azure.Functions.Worker.OpenTelemetry;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry;
using Sqids;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();
var dBConnectionString = Environment.GetEnvironmentVariable("ConnectionStrings:DefaultConnection");
if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("APPLICATIONINSIGHTS_CONNECTION_STRING")))
{
    builder.Services.AddOpenTelemetry()
        .UseFunctionsWorkerDefaults()
        .UseAzureMonitorExporter();
}

builder.Services.AddSingleton(new SqidsEncoder<int>(new()
{
    Alphabet = "2pKB0eLxIhfd5GMH3qQREN9XaVPl7bUDtzZFoAjiwv6WgYumrcJ14yCnskT8SO",
    MinLength = 8,
}));
builder.Services.AddDbContext<DataAccess.HotelsDbContext>(options =>
                    options.UseSqlServer(dBConnectionString,
                    options => options.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));
builder.Services.AddScoped<IHotelService, HotelService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<IRoomBookingService, RoomBookingService>();
builder.Services.AddScoped<IValidator<BookingRequestViewModel>, BookingRequestViewModelValidator>();
builder.Build().Run();
