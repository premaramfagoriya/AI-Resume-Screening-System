using Dapper;
using BCrypt.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Ai_Resume.Server.Models;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly DbHelper _db;
    private readonly IConfiguration _config;

    public AuthController(DbHelper db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    // =========================================
    // REGISTER
    // =========================================
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        try
        {
            using var connection = _db.CreateConnection();

            // Check if email already exists
            var existingUser = await connection.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT Id FROM Users WHERE Email=@Email",
                new { request.Email });

            if (existingUser != null)
                return BadRequest("Email already registered");

            // Hash password
            string passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

            await connection.ExecuteAsync(
                @"INSERT INTO Users (Name, Email, PasswordHash, Role, CreatedAt)
                  VALUES (@Name, @Email, @PasswordHash, @Role, GETDATE())",
                new
                {
                    request.Name,
                    request.Email,
                    PasswordHash = passwordHash,
                    Role = request.Role ?? "HR"  // Default role
                });

            return Ok(new
            {
                message = "User registered successfully"
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                message = "Registration failed",
                error = ex.Message
            });
        }
    }

    // =========================================
    // LOGIN
    // =========================================
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        try
        {
            using var connection = _db.CreateConnection();

            var user = await connection.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT * FROM Users WHERE Email=@Email",
                new { request.Email });

            if (user == null)
                return Unauthorized("Invalid email or password");

            bool isValid = BCrypt.Net.BCrypt.Verify(
                request.Password,
                user.PasswordHash.ToString()
            );

            if (!isValid)
                return Unauthorized("Invalid email or password");

            var claims = new[]
            {
                new Claim("name", user.Name.ToString()),    // simple "name"
                new Claim("email", user.Email.ToString()),  // simple "email"
                new Claim("role", user.Role.ToString())     // simple "role"
            };

            var secretKey = _config["JwtSettings:SecretKey"];

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(secretKey)
            );

            var creds = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256
            );

            var token = new JwtSecurityToken(
                claims: claims,
                expires: DateTime.Now.AddHours(
                    Convert.ToDouble(_config["JwtSettings:ExpiryHours"] ?? "4")
                ),
                signingCredentials: creds
            );

            return Ok(new
            {
                token = new JwtSecurityTokenHandler().WriteToken(token),
                name = user.Name,
                role = user.Role
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                message = "Login failed",
                error = ex.Message
            });
        }
    }
}