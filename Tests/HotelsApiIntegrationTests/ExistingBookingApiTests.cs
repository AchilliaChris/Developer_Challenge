using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;

namespace HotelsApiIntegrationTests
{
    [Collection("Sequential")] // This ensures we don't try to run other integration tests at the same time and cause conflicts with the database
    public class ExistingBookingApiTests : IClassFixture<WebApplicationFactory<HotelsAPIs.Controllers.ExistingBookingController>>
    {
        private readonly WebApplicationFactory<HotelsAPIs.Controllers.ExistingBookingController> _factory;

        public ExistingBookingApiTests(WebApplicationFactory<HotelsAPIs.Controllers.ExistingBookingController> factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task GetBooking_ReturnsNotFound_WhenBookingReferenceDoesNotExist()
        {
            var client = _factory.CreateClient();
            var bookingReference = "NONEXISTENT123";
            var response = await client.GetAsync($"/ExistingBooking/findbooking?BookingReference={bookingReference}");
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task GetBooking_ReturnsBadRequest_WhenBookingReferenceIsEmpty()
        {
            var client = _factory.CreateClient();
            var response = await client.GetAsync("/ExistingBooking/findbooking?BookingReference=");
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task GetBooking_ReturnsBadRequest_WhenBookingReferenceIsMissing()
        {
            var client = _factory.CreateClient();
            var response = await client.GetAsync("/ExistingBooking/findbooking");
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task GetBooking_ReturnsNotFound_WhenBookingNotFound()
        {
            var client = _factory.CreateClient();
            var bookingReference = "REF-001-NOT-FOUND";
            var response = await client.GetAsync($"/ExistingBooking/findbooking?BookingReference={bookingReference}");
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }
}
