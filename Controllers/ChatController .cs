using ChatApplication.models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ChatApplication.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ChatController(AppDbContext context) : ControllerBase
    {

        [HttpGet("history/{otherUserId:int}")]
        public async Task<ActionResult<List<ChatMessage>>> History(
            int otherUserId,
            [FromQuery] int take = 50,
            [FromQuery] int skip = 0)
        {
            var me = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var items = await context.ChatMessages
                .Where(m =>
                    (m.SenderId == me && m.ReceiverId == otherUserId) ||
                    (m.SenderId == otherUserId && m.ReceiverId == me))
                .OrderByDescending(m => m.SentAtUtc)
                .Skip(skip)
                .Take(Math.Clamp(take, 1, 200))
                .ToListAsync();

            items.Reverse();
            return Ok(items);
        }

        [HttpPost("read/{otherUserId:int}")]
        public async Task<IActionResult> MarkRead(int otherUserId)
        {
            var me = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var now = DateTime.UtcNow;

            var unread = await context.ChatMessages
                .Where(m => m.SenderId == otherUserId && m.ReceiverId == me && m.ReadAtUtc == null)
                .ToListAsync();

            foreach (var m in unread) m.ReadAtUtc = now;
            await context.SaveChangesAsync();

            return Ok(new { updated = unread.Count });
        }
    }
}
