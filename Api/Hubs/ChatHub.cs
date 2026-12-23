using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Api.Security;
using Application.Contracts.Services.Chats;
using Application.DTOs.Chats.ChatMessage;

namespace Api.Hubs
{
    /// <summary>
    /// Hub de chat en vivo. AllowAnonymous para que clientes sin login
    /// (FAB / chatbot) puedan unirse a su sesión con su llave firmada.
    /// Los asesores autenticados usan JoinAsAdvisor y el número de sesión.
    /// </summary>
    [AllowAnonymous]
    public class ChatHub : Hub
    {
        private const string AdvisorsGroup = "Advisors";
        private const int CustomerSender = 2;
        private readonly IChatMessageService _chatMessageService;
        private readonly ChatSessionKeys _sessionKeys;

        public ChatHub(IChatMessageService chatMessageService, ChatSessionKeys sessionKeys)
        {
            _chatMessageService = chatMessageService;
            _sessionKeys = sessionKeys;
        }

        public async Task JoinAsAdvisor()
        {
            if (!Context.User.IsStaff())
                throw new HubException("Solo el personal puede atender conversaciones.");

            await Groups.AddToGroupAsync(Context.ConnectionId, AdvisorsGroup);
        }

        public async Task JoinSession(string sessionId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, GetSessionGroup(ReadSession(sessionId)));
        }

        public async Task LeaveSession(string sessionId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, GetSessionGroup(ReadSession(sessionId)));
        }

        public async Task SendMessageToSession(string sessionId, string content, int senderTypeId)
        {
            var chatSessionId = ReadSession(sessionId);
            // Quien no es del personal siempre escribe como cliente
            var sender = Context.User.IsStaff() ? senderTypeId : CustomerSender;

            try
            {
                var message = await _chatMessageService.CreateAsync(new CreateChatMessageRequest
                {
                    ChatSessionId = chatSessionId,
                    SenderTypeId = sender,
                    Content = content,
                });

                await Clients.Group(GetSessionGroup(chatSessionId)).SendAsync("ReceiveMessage", message);
            }
            catch (System.Exception ex)
            {
                throw new HubException(ex.Message);
            }
        }

        private int ReadSession(string sessionId)
        {
            if (_sessionKeys.TryRead(sessionId, out var id)
                || (Context.User.IsStaff() && int.TryParse(sessionId, out id)))
                return id;

            throw new HubException("Sesión inválida.");
        }

        private static string GetSessionGroup(int sessionId) => $"session-{sessionId}";
    }
}
