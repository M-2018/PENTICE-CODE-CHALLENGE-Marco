using Microsoft.AspNetCore.Mvc;
using Pentice.Backend.Infrastructure;

namespace Pentice.Backend.Controllers;

[ApiController]
[Route("auth")]
public class AuthController : ControllerBase
{
    private readonly JwtTokenService _tokens;

    public AuthController(JwtTokenService tokens) => _tokens = tokens;

    public record TokenRequest(string ClientId, string ClientSecret);

    [HttpPost("token")]
    public IActionResult Token([FromBody] TokenRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.ClientId) || req.ClientSecret != "demo")
            return Unauthorized(new { error = "invalid_client" });

        var token = _tokens.IssueToken(req.ClientId);
        return Ok(new { token });
    }
}