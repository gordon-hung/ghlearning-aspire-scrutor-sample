namespace Aspire.ScrutorSample.Repositories.UnitTest;

public class PasswordHasherUnitTest
{
	[Fact]
	public void HashPassword_ThenVerify_ReturnsTrueForOriginalPassword()
	{
		var sut = new PasswordHasher();

		var hashed = sut.HashPassword("P@ssw0rd!");

		Assert.NotEqual("P@ssw0rd!", hashed);
		Assert.StartsWith("$2", hashed, StringComparison.Ordinal);
		Assert.True(sut.VerifyPassword("P@ssw0rd!", hashed));
		Assert.False(sut.VerifyPassword("wrong-password", hashed));
	}

	[Fact]
	public void HashPassword_UsesRandomSalt()
	{
		var sut = new PasswordHasher();

		Assert.NotEqual(sut.HashPassword("same"), sut.HashPassword("same"));
	}
}
