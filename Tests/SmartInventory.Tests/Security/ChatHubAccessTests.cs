using System.Security.Claims;
using Api.Hubs;
using Api.Security;
using Application.Contracts.Services.Chats;
using Application.DTOs.Chats.ChatMessage;
using Microsoft.AspNetCore.SignalR;
using Moq;

namespace SmartInventory.Tests.Security;

public class ChatHubAccessTests
{
    private readonly ChatSessionKeys _keys = TestAccess.Keys();
    private readonly Mock<IChatMessageService> _messages = new();
    private readonly Mock<IGroupManager> _groups = new();
    private readonly Mock<IHubCallerClients> _clients = new() { DefaultValue = DefaultValue.Mock };

    private ChatHub Hub(ClaimsPrincipal user)
    {
        var context = new Mock<HubCallerContext>();
        context.Setup(c => c.User).Returns(user);
        context.Setup(c => c.ConnectionId).Returns("c1");
        return new ChatHub(_messages.Object, _keys)
        {
            Context = context.Object, Groups = _groups.Object, Clients = _clients.Object,
        };
    }

    [Fact]
    public async Task Only_staff_join_the_advisors()
    {
        await Assert.ThrowsAsync<HubException>(() => Hub(TestAccess.Anonymous()).JoinAsAdvisor());
        await Assert.ThrowsAsync<HubException>(() => Hub(TestAccess.User(7, "Cliente")).JoinAsAdvisor());
        await Hub(TestAccess.User(1, "Asesor")).JoinAsAdvisor();
        _groups.Verify(g => g.AddToGroupAsync("c1", "Advisors", default), Times.Once);
    }

    [Fact]
    public async Task A_visitor_joins_only_with_the_key()
    {
        await Assert.ThrowsAsync<HubException>(() => Hub(TestAccess.Anonymous()).JoinSession("5"));
        await Hub(TestAccess.Anonymous()).JoinSession(_keys.Issue(5));
        await Hub(TestAccess.User(1, "Asesor")).JoinSession("5");
        _groups.Verify(g => g.AddToGroupAsync("c1", "session-5", default), Times.Exactly(2));
    }

    [Theory]
    [InlineData("Cliente", 2)]
    [InlineData("Asesor", 3)]
    public async Task A_customer_cannot_write_as_an_advisor(string role, int expected)
    {
        await Hub(TestAccess.User(7, role)).SendMessageToSession(_keys.Issue(5), "Hola", 3);
        _messages.Verify(m => m.CreateAsync(
            It.Is<CreateChatMessageRequest>(r => r.ChatSessionId == 5 && r.SenderTypeId == expected)), Times.Once);
    }
}
