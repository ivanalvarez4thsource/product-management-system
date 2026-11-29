using ProductManagement.Domain.Entities;

namespace ProductManagement.Domain.UnitTests.Entities;

public class UserTests
{
    [Fact]
    public void Valid_user_can_be_created()
    {
        var user = new User("Ada Lovelace", "ada@example.com", "hashed-password");

        Assert.Equal("Ada Lovelace", user.Name);
        Assert.Equal("ada@example.com", user.Email);
        Assert.Equal("hashed-password", user.PasswordHash);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Name_must_not_be_empty(string name)
    {
        Assert.Throws<ArgumentException>(() => new User(name, "ada@example.com", "hashed-password"));
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("ada@")]
    public void Email_must_be_valid(string email)
    {
        Assert.Throws<ArgumentException>(() => new User("Ada Lovelace", email, "hashed-password"));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Password_hash_must_not_be_empty(string passwordHash)
    {
        Assert.Throws<ArgumentException>(() => new User("Ada Lovelace", "ada@example.com", passwordHash));
    }

    [Fact]
    public void New_user_has_a_unique_non_empty_identifier()
    {
        var firstUser = new User("Ada Lovelace", "ada@example.com", "hashed-password");
        var secondUser = new User("Grace Hopper", "grace@example.com", "another-hash");

        Assert.NotEqual(Guid.Empty, firstUser.Id);
        Assert.NotEqual(Guid.Empty, secondUser.Id);
        Assert.NotEqual(firstUser.Id, secondUser.Id);
    }
}
