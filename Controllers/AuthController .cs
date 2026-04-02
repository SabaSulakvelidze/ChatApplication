using ChatApplication.models;
using ChatApplication.Service;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChatApplication.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController(AppDbContext context, TokenService tokens) : ControllerBase
    {
        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterRequest req)
        {
            if (await context.Users.AnyAsync(u => u.UserName == req.UserName))
                return Conflict("Username already exists.");

            var user = new AppUser
            {
                UserName = req.UserName,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password)
            };

            context.Users.Add(user);
            await context.SaveChangesAsync();
            return Ok();
        }

        [HttpPost("login")]
        public async Task<ActionResult<AuthResponse>> Login(LoginRequest req)
        {
            var user = await context.Users.SingleOrDefaultAsync(u => u.UserName == req.UserName);
            if (user is null) return Unauthorized("Invalid credentials.");

            if (!BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
                return Unauthorized("Invalid credentials.");

            var token = tokens.CreateAccessToken(user);
            return Ok(new AuthResponse
            {
                AccessToken = token
            });
        }
    }
}
