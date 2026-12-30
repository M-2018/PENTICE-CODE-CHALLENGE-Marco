using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Pentice.Backend.Controllers;
using Pentice.Backend.Domain;
using Xunit;

namespace Pentice.Backend.Tests.Integration;

public class BookingFlowTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public BookingFlowTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    private async Task AuthenticateAsync()
    {
        var res = await _client.PostAsJsonAsync("/auth/token",
            new AuthController.TokenRequest("demo-client", "demo"));
        res.EnsureSuccessStatusCode();
        var json = await res.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", json!["token"]);
    }

    [Fact]
    public async Task PostBooking_ShouldNotReturnCode()
    {
        await AuthenticateAsync();
        var res = await _client.PostAsJsonAsync("/bookings",
            new BookingRequest("R-flow-1", "ana@example.com"));

        res.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await res.Content.ReadAsStringAsync();
        body.Should().NotContain("zzzzz");
        body.Should().Contain("pending_delivery");
    }

    [Fact]
    public async Task GetUnknownCode_ShouldReturn404()
    {
        await AuthenticateAsync();
        var res = await _client.GetAsync("/zzzzz");
        res.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task PostBooking_WithoutToken_ShouldReturn401()
    {
        var res = await _client.PostAsJsonAsync("/bookings",
            new BookingRequest("R-noauth", "x@y.com"));
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}