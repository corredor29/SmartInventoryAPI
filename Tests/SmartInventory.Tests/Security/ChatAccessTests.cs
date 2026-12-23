using Api.Controllers;
using Api.Hubs;
using Api.Security;
using Application.Contracts.Repositories;
using Application.Contracts.Services;
using Application.Contracts.Services.Chats;
using Application.DTOs.Chats.ChatEscalation;
using Application.DTOs.Chats.ChatMessage;
using Application.DTOs.Chats.ChatSession;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace SmartInventory.Tests.Security;

public class ChatAccessTests
{
    private readonly ChatSessionKeys _keys = TestAccess.Keys();
    private readonly Mock<IChatSessionService> _sessions = new();
    private readonly Mock<IChatMessageService> _messages = new();
    private readonly Mock<IChatbotClient> _bot = new();
    private readonly Mock<IChatEscalationService> _escalations = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Loose) { DefaultValue = DefaultValue.Mock };
    private readonly Mock<IHubContext<ChatHub>> _hub = new() { DefaultValue = DefaultValue.Mock };

    private ChatController Controller() => new(
        _sessions.Object, _messages.Object, _bot.Object, _escalations.Object, _unitOfWork.Object,
        _hub.Object, NullLogger<ChatController>.Instance, _keys, new ServiceAccess(TestAccess.Config()));

    private void BotAnswers()
    {
        _bot.Setup(b => b.SendMessageAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(new Application.DTOs.Chats.Chat.ChatBotResponseDto { Response = "Hola", State = "OK" });
        _sessions.Setup(s => s.CreateAsync(It.IsAny<CreateChatSessionRequest>()))
            .ReturnsAsync((CreateChatSessionRequest r) => new ChatSessionDto { ChatSessionId = 99, CustomerId = r.CustomerId });
        _sessions.Setup(s => s.GetByIdAsync(5)).ReturnsAsync(new ChatSessionDto { ChatSessionId = 5 });
    }

    [Fact]
    public async Task A_guessed_number_does_not_open_a_conversation()
    {
        Assert.IsType<NotFoundObjectResult>(await Controller().As(TestAccess.Anonymous()).GetSessionMessages("5"));
        _messages.Verify(m => m.GetBySessionIdAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task The_owner_key_opens_the_conversation()
    {
        _messages.Setup(m => m.GetBySessionIdAsync(5)).ReturnsAsync([new ChatMessageDto { Content = "Hola" }]);
        Assert.IsType<OkObjectResult>(await Controller().As(TestAccess.Anonymous()).GetSessionMessages(_keys.Issue(5)));
    }

    [Fact]
    public async Task Writing_with_a_guessed_number_starts_a_new_conversation()
    {
        BotAnswers();
        var result = await Controller().As(TestAccess.Anonymous())
            .SendMessage(new ChatMessageRequest { SessionId = "5", Message = "Hola" });

        var sessionId = (string)Value(result, "sessionId")!;
        Assert.True(_keys.TryRead(sessionId, out var id));
        Assert.Equal(99, id);
    }

    [Fact]
    public async Task Writing_with_the_key_continues_the_conversation()
    {
        BotAnswers();
        var result = await Controller().As(TestAccess.Anonymous())
            .SendMessage(new ChatMessageRequest { SessionId = _keys.Issue(5), Message = "Hola" });

        Assert.Equal(_keys.Issue(5), Value(result, "sessionId"));
    }

    [Fact]
    public async Task A_visitor_cannot_claim_to_be_a_customer()
    {
        BotAnswers();
        await Controller().As(TestAccess.Anonymous())
            .SendMessage(new ChatMessageRequest { Message = "Hola", CustomerId = 3 });

        _sessions.Verify(s => s.CreateAsync(It.Is<CreateChatSessionRequest>(r => r.CustomerId == null)), Times.Once);
    }

    [Fact]
    public async Task Escalating_needs_the_key_or_the_chatbot()
    {
        _escalations.Setup(e => e.CreateAsync(It.IsAny<CreateChatEscalationRequest>()))
            .ReturnsAsync((new ChatEscalationDto(), false));
        CreateChatEscalationRequest Request(string id) => new() { SessionId = id };

        Assert.IsType<NotFoundObjectResult>(await Controller().As(TestAccess.Anonymous()).Escalate(Request("5")));
        Assert.IsType<OkObjectResult>(await Controller().As(TestAccess.Anonymous()).Escalate(Request(_keys.Issue(5))));
        Assert.IsType<OkObjectResult>(
            await Controller().As(TestAccess.Anonymous(), TestAccess.ServiceKey).Escalate(Request("5")));
        _escalations.Verify(e => e.CreateAsync(It.Is<CreateChatEscalationRequest>(r => r.SessionId == "5")), Times.Exactly(2));
    }

    private static object? Value(IActionResult result, string name)
    {
        var body = Assert.IsType<OkObjectResult>(result).Value!;
        return body.GetType().GetProperty(name)!.GetValue(body);
    }
}
