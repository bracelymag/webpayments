using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace webpayments.Payments
{
    [ApiController]
    [Route("payments/auths")]
    public class AuthsController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public AuthsController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet("bearer-token")]
        public ActionResult GetBearerToken([FromQuery] string apiKey)
        {
            if (string.IsNullOrEmpty(apiKey)) return BadRequest("ApiKey not found!");

            var claims = new[]
            {
                new Claim("ApiKey", apiKey),
                new Claim("ExpiresOn", DateTime.UtcNow.AddSeconds(900).ToLongDateString())
            };

            var issuer = _configuration["Jwt:Issuer"];
            var audience = _configuration["Jwt:Audience"];
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var tokenDescription = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Issuer = issuer,
                Audience = audience,
                Expires = DateTime.Now.AddHours(3),
                SigningCredentials = creds
            };

            var tokenHandler = new JsonWebTokenHandler();
            return Ok(tokenHandler.CreateToken(tokenDescription));
        }
    }
}