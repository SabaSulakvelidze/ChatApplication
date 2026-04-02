using ChatApplication.models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;
using System.Security.Claims;

namespace ChatApplication.Hubs
{
    [Authorize]
    public class ChatHub(AppDbContext context) : Hub
    {
        private static readonly ConcurrentDictionary<int, HashSet<string>> Conns = new();

        public override Task OnConnectedAsync()
        {
            var uid = GetUserId();
            var cid = Context.ConnectionId;

            Conns.AddOrUpdate(uid,
                _ => new HashSet<string> { cid },
                (_, set) => { lock (set) set.Add(cid); return set; });

            return base.OnConnectedAsync();
        }

        public override Task OnDisconnectedAsync(Exception? ex)
        {
            var uid = GetUserId();
            var cid = Context.ConnectionId;

            if (Conns.TryGetValue(uid, out var set))
            {
                lock (set)
                {
                    set.Remove(cid);
                    if (set.Count == 0) Conns.TryRemove(uid, out _);
                }
            }

            return base.OnDisconnectedAsync(ex);
        }

        public async Task SendMessage(int receiverId, string content)
        {
            if (string.IsNullOrWhiteSpace(content) || content.Length > 2000)
                throw new HubException("Invalid message.");

            var senderId = GetUserId();

            var sender = await context.Users
                .Where(u => u.Id == senderId)
                .Select(u => u.UserName)
                .FirstAsync();

            var receiver = await context.Users
                .Where(u => u.Id == receiverId)
                .Select(u => u.UserName)
                .FirstAsync();

            var msg = new
            {
                SenderId = senderId,
                SenderName = sender,
                ReceiverId = receiverId,
                ReceiverName = receiver,
                Content = content,
                SentAtUtc = DateTime.UtcNow
            };

            context.ChatMessages.Add(new ChatMessage
            {
                SenderId = senderId,
                ReceiverId = receiverId,
                Content = content,
                SentAtUtc = msg.SentAtUtc
            });

            await context.SaveChangesAsync();

            await SendToUser(receiverId, "ReceiveMessage", msg);
            await SendToUser(senderId, "ReceiveMessage", msg);
        }

        private int GetUserId()
        {
            var s = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(s, out var id) ? id : throw new HubException("Unauthorized.");
        }

        private Task SendToUser(int userId, string method, object payload)
        {
            if (!Conns.TryGetValue(userId, out var set)) return Task.CompletedTask;

            List<string> ids;
            lock (set) ids = set.ToList();
            return Clients.Clients(ids).SendAsync(method, payload);
        }
    }
}
