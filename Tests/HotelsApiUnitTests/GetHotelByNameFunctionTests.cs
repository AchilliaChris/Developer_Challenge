using Azure.Core.Serialization;
using DataAccess;
using DeveloperChallenge;
using HotelsApiFunctions;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Collections.Specialized;
using System.Net;
using System.Security.Claims;
using System.Text;

namespace HotelsApiUnitTests
{
    public class GetHotelByNameFunctionTests
    {
        private static HotelsApi CreateFunction(Mock<IHotelService>? hotelService = null)
        {
            hotelService ??= new Mock<IHotelService>();
            return new HotelsApi(hotelService.Object, NullLoggerFactory.Instance);
        }

        private static TestHttpRequestData CreateRequest(string? name = null)
        {
            var context = new Mock<FunctionContext>();
            context.SetupGet(c => c.InstanceServices)
                .Returns(CreateServiceProvider());
            return new TestHttpRequestData(context.Object, name);
        }

        private static Microsoft.Extensions.DependencyInjection.ServiceProvider CreateServiceProvider()
        {
            return new ServiceCollection()
                .AddOptions<WorkerOptions>()
                .Configure(options => options.Serializer = new JsonObjectSerializer())
                .Services
                .BuildServiceProvider();
        }

        private sealed class TestHttpRequestData : HttpRequestData
        {
            private readonly HttpResponseData _response;

            public TestHttpRequestData(FunctionContext functionContext, string? name)
                : base(functionContext)
            {
                Query = new NameValueCollection();
                if (!string.IsNullOrEmpty(name))
                {
                    Query["name"] = name;
                }

                Url = new Uri($"https://localhost/api/hotels{(string.IsNullOrEmpty(name) ? string.Empty : $"?name={Uri.EscapeDataString(name)}")}" );
                _response = new TestHttpResponseData(functionContext);
            }

            public override Stream Body { get; } = new MemoryStream();
            public override HttpHeadersCollection Headers { get; } = new();
            public override IReadOnlyCollection<IHttpCookie> Cookies { get; } = Array.Empty<IHttpCookie>();
            public override Uri Url { get; }
            public override IEnumerable<ClaimsIdentity> Identities { get; } = Array.Empty<ClaimsIdentity>();
            public override string Method => "GET";
            public override NameValueCollection Query { get; }
            public override HttpResponseData CreateResponse() => _response;
        }

        private sealed class TestHttpResponseData : HttpResponseData
        {
            public TestHttpResponseData(FunctionContext functionContext)
                : base(functionContext)
            {
                Body = new MemoryStream();
                Cookies = new TestHttpCookies();
                Headers = new HttpHeadersCollection();
            }

            public override HttpStatusCode StatusCode { get; set; }
            public override HttpHeadersCollection Headers { get; set; }
            public override Stream Body { get; set; }
            public override HttpCookies Cookies { get; }
        }

        private sealed class TestHttpCookies : HttpCookies
        {
            public override void Append(string name, string value)
            {
            }

            public override void Append(IHttpCookie cookie)
            {
            }

            public override IHttpCookie CreateNew() => new TestHttpCookie();
        }

        private sealed class TestHttpCookie : IHttpCookie
        {
            public string Domain { get; set; } = string.Empty;
            public DateTimeOffset? Expires { get; set; }
            public bool? HttpOnly { get; set; }
            public double? MaxAge { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Path { get; set; } = string.Empty;
            public SameSite SameSite { get; set; }
            public bool? Secure { get; set; }
            public string Value { get; set; } = string.Empty;
        }

        [Fact]
        public async Task GetHotelByName_WhenNameIsMissing_ReturnsBadRequest()
        {
            var function = CreateFunction();
            var request = CreateRequest();

            var result = await function.GetHotelByName(request);

            Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
            result.Body.Position = 0;
            var body = await new StreamReader(result.Body, Encoding.UTF8).ReadToEndAsync();
            Assert.Contains("Please provide a hotel name in the query string.", body);
        }

        [Fact]
        public async Task GetHotelByName_WhenHotelServiceReturnsHotels_ReturnsMappedHotels()
        {
            var hotelService = new Mock<IHotelService>();
            hotelService
                .Setup(s => s.GetHotelByName("Grand"))
                .ReturnsAsync(new List<Hotel>
                {
                    new Hotel { Name = "Grand Hotel", Address = "1 Main St", Phone = "111", Rooms = new List<Room>() },
                    new Hotel { Name = "Grand Plaza", Address = "2 Main St", Phone = "222", Rooms = new List<Room>() }
                });

            var function = CreateFunction(hotelService);
            var request = CreateRequest("Grand");

            Assert.Equal("Grand", request.Query["name"]);

            var result = await function.GetHotelByName(request);

            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            result.Body.Position = 0;
            var body = await new StreamReader(result.Body, Encoding.UTF8).ReadToEndAsync();
            Assert.Contains("Grand Hotel", body);
            Assert.Contains("Grand Plaza", body);
            Assert.Contains("1 Main St", body);
        }

        [Fact]
        public async Task GetHotelByName_WhenServiceThrowsArgumentException_ReturnsBadRequest()
        {
            var hotelService = new Mock<IHotelService>();
            hotelService
                .Setup(s => s.GetHotelByName("BadHotel"))
                .ThrowsAsync(new ArgumentException("hotel lookup failed"));

            var function = CreateFunction(hotelService);
            var request = CreateRequest("BadHotel");

            var result = await function.GetHotelByName(request);

            Assert.Equal(HttpStatusCode.BadRequest, result.StatusCode);
            result.Body.Position = 0;
            var body = await new StreamReader(result.Body, Encoding.UTF8).ReadToEndAsync();
            Assert.Contains("hotel lookup failed", body);
        }

        [Fact]
        public async Task GetHotelByName_WhenServiceReturnsNoMatches_ReturnsEmptyArray()
        {
            var hotelService = new Mock<IHotelService>();
            hotelService
                .Setup(s => s.GetHotelByName("Missing Hotel"))
                .ReturnsAsync(new List<Hotel>());
            var function = CreateFunction(hotelService);

            var result = await function.GetHotelByName(CreateRequest("Missing Hotel"));

            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            result.Body.Position = 0;
            Assert.Equal("[]", await new StreamReader(result.Body, Encoding.UTF8).ReadToEndAsync());
            hotelService.Verify(s => s.GetHotelByName("Missing Hotel"), Times.Once);
        }

        [Fact]
        public async Task GetHotelByName_WhenServiceThrowsUnexpectedException_PropagatesException()
        {
            var hotelService = new Mock<IHotelService>();
            hotelService
                .Setup(s => s.GetHotelByName("Grand"))
                .ThrowsAsync(new InvalidOperationException("lookup failed"));
            var function = CreateFunction(hotelService);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => function.GetHotelByName(CreateRequest("Grand")));

            hotelService.Verify(s => s.GetHotelByName("Grand"), Times.Once);
        }
    }
}
