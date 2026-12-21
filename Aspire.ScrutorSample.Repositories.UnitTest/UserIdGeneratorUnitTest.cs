using NSubstitute;

namespace Aspire.ScrutorSample.Repositories.UnitTest;

public class UserIdGeneratorUnitTest
{
	[Fact]
	public void NewId_ReturnsLowercaseBase36OfUtcTicks()
	{
		var now = new DateTimeOffset(2024, 1, 2, 3, 4, 5, TimeSpan.Zero);
		var timeProvider = Substitute.For<TimeProvider>();
		timeProvider.GetUtcNow().Returns(now);

		var actual = new UserIdGenerator(timeProvider).NewId();

		Assert.Equal(ToBase36(now.Ticks), actual);
		Assert.Equal(actual.ToLowerInvariant(), actual);
	}

	[Fact]
	public void NewId_WithSystemClock_ReturnsDistinctIds()
	{
		var sut = new UserIdGenerator(TimeProvider.System);

		var ids = Enumerable.Range(0, 5).Select(_ => sut.NewId()).ToArray();

		Assert.Equal(ids.Length, ids.Distinct().Count());
	}

	private static string ToBase36(long value)
	{
		const string chars = "0123456789abcdefghijklmnopqrstuvwxyz";
		var result = string.Empty;
		do
		{
			result = chars[(int)(value % 36)] + result;
			value /= 36;
		}
		while (value > 0);
		return result;
	}
}
