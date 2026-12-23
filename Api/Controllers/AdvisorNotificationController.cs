using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using Api.Hubs;
using Api.Security;

namespace Api.Controllers
{
    [ApiController]
    [Route("api/chat")]
    public class AdvisorNotificationController : ControllerBase
    {
        private readonly IHubContext<ChatHub> _hubContext;

        private readonly ServiceAccess _serviceAccess;

        public AdvisorNotificationController(IHubContext<ChatHub> hubContext, ServiceAccess serviceAccess)
        {
            _serviceAccess = serviceAccess;
            _hubContext = hubContext;
        }

        [HttpPost("notify-advisor")]
        [AllowAnonymous] // Solo el chatbot, con su clave de servicio
        [EnableRateLimiting("chatbot")]
        public async Task<IActionResult> NotifyAdvisor([FromBody] JsonElement body)
        {
            if (!_serviceAccess.IsChatbot(Request))
                return Unauthorized(new { message = "Clave de servicio inválida." });

            static string? ReadString(JsonElement el, params string[] names)
            {
                foreach (var name in names)
                {
                    if (el.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String)
                        return p.GetString();
                }
                foreach (var prop in el.EnumerateObject())
                {
                    foreach (var name in names)
                    {
                        if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase)
                            && prop.Value.ValueKind == JsonValueKind.String)
                            return prop.Value.GetString();
                    }
                }
                return null;
            }

            static int? ReadInt(JsonElement el, params string[] names)
            {
                foreach (var name in names)
                {
                    if (el.TryGetProperty(name, out var p) && p.TryGetInt32(out var v))
                        return v;
                }
                foreach (var prop in el.EnumerateObject())
                {
                    foreach (var name in names)
                    {
                        if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase)
                            && prop.Value.TryGetInt32(out var v))
                            return v;
                    }
                }
                return null;
            }

            var payload = new
            {
                sessionId = ReadString(body, "sessionId", "session_id") ?? string.Empty,
                notificationType = ReadString(body, "notificationType", "notification_type") ?? string.Empty,
                details = ReadString(body, "details") ?? string.Empty,
                saleId = ReadInt(body, "saleId", "sale_id"),
            };

            await _hubContext.Clients.Group("Advisors").SendAsync("AdvisorNotification", payload);
            return Ok(new { success = true });
        }
    }
}
