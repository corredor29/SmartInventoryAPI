using Api.Security;

namespace SmartInventory.Tests.Security;

public class ChatSessionKeysTests
{
    private readonly ChatSessionKeys _keys = TestAccess.Keys();

    [Fact]
    public void A_key_opens_only_its_own_session()
    {
        Assert.True(_keys.TryRead(_keys.Issue(42), out var id));
        Assert.Equal(42, id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("42")]
    [InlineData("42.")]
    [InlineData("42.firma-inventada")]
    public void A_guessed_key_is_rejected(string? key) => Assert.False(_keys.TryRead(key, out _));

    [Fact]
    public void Changing_the_number_breaks_the_key()
    {
        var signature = _keys.Issue(42).Split('.')[1];
        Assert.False(_keys.TryRead($"43.{signature}", out _));
    }
}
