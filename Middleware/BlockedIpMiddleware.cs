using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using CloudStorageNet.Data;

namespace CloudStorageNet.Middleware
{
    public class BlockedIpMiddleware
    {
        private readonly RequestDelegate _next;

        public BlockedIpMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext context, AppDbContext db)
        {
            var remoteIp = context.Connection.RemoteIpAddress?.ToString();
            if (!string.IsNullOrEmpty(remoteIp))
            {
                var isBlocked = db.BlockedIps.Any(b => b.IpAddress == remoteIp);
                if (isBlocked)
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    await context.Response.WriteAsync("Your IP is blocked.");
                    return;
                }
            }

            await _next(context);
        }
    }
}
