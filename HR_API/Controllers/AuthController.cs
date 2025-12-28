using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using HR_API.DTOs;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace HR_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration _config;
        public AuthController(IConfiguration config)
        {
            _config = config;
        }

        // Hardcoded User Database
        private static readonly List<(string User, string Pass, string Role, string Type)> _users = new()
    {
           ("hr@gmail.com", "Hr@12345", "HR", "All"),
          ("pm@gmail.com", "Pm@12345", "ProjectManager", "Project Manager"),
            ("tl@gmail.com", "Tl@12345", "TeamLeader", "Team Leader")
};

        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginRequestDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.Password))
                return BadRequest(new { message = "Username and password required." });

            // Find User
            var user = _users.FirstOrDefault(u =>
                string.Equals(u.User, dto.Username, StringComparison.OrdinalIgnoreCase) &&
                u.Pass == dto.Password);

            if (user == default)
                return Unauthorized(new { message = "Invalid credentials." });

            // Generate Token
            var jwtSettings = _config.GetSection("JwtSettings");
            var secret = jwtSettings["Secret"];
            var issuer = jwtSettings["Issuer"];
            var audience = jwtSettings["Audience"];
            var expiryMinutes = int.Parse(jwtSettings["ExpiryMinutes"] ?? "60");

            var claims = new[]
            {
                new Claim(ClaimTypes.Name, user.User),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim("InterviewerType", user.Type) // Custom claim to identify PM vs TL
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var expiry = DateTime.UtcNow.AddMinutes(expiryMinutes);

            //Assembling the Token Object (Header,Paylode,Sign)
            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: expiry,
                signingCredentials: creds
            );

            var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

            return Ok(new LoginResponseDto { Token = tokenString, ExpiresAt = expiry });
        }
    }
}
