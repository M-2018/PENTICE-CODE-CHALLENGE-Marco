using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.VisualStudio.TestPlatform.TestHost;
using Pentice.Backend.Domain;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace Pentice.Backend.Tests.Integration;

public class BookingFlowTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public BookingFlowTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PostBooking_ShouldNotReturnCode()
    {
        var res = await _client.PostAsJsonAsync("/bookings",
            new BookingRequest("R-flow-1", "ana@example.com"));

        res.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await res.Content.ReadAsStringAsync();
        body.Should().NotContain("zzzzz"); // no code leak
        body.Should().Contain("pending_delivery");
    }

    [Fact]
    public async Task GetUnknownCode_ShouldReturn404()
    {
        var res = await _client.GetAsync("/zzzzz");
        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}