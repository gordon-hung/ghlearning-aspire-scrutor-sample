using Aspire.ScrutorSample.Core;
using Aspire.ScrutorSample.Core.Enums;
using Aspire.ScrutorSample.Core.Models;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using StackExchange.Redis;

namespace Aspire.ScrutorSample.Repositories.UnitTest;

public class UserRedisCacheGetIdRepositoryUnitTest
{
	private const string Key = "sampleuser:get:id:gordon";

	private readonly IUserRepository _inner = Substitute.For<IUserRepository>();
	private readonly IDatabase _database = Substitute.For<IDatabase>();
	private readonly UserRedisCacheGetIdRepository _sut;

	public UserRedisCacheGetIdRepositoryUnitTest()
		=> _sut = new UserRedisCacheGetIdRepository(_inner, _database, TimeSpan.FromMinutes(3), NullLogger<UserRedisCacheGetIdRepository>.Instance);

	[Fact]
	public async Task GetIdAsync_WhenCached_ReturnsCachedId()
	{
		_database.KeyExistsAsync(Key, Arg.Any<CommandFlags>()).Returns(true);
		_database.StringGetAsync(Key, Arg.Any<CommandFlags>()).Returns((RedisValue)"id1");

		Assert.Equal("id1", await _sut.GetIdAsync("gordon"));
		await _inner.DidNotReceive().GetIdAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task GetIdAsync_WhenNotCached_LoadsFromInnerAndCachesIt()
	{
		_database.KeyExistsAsync(Key, Arg.Any<CommandFlags>()).Returns(false);
		_inner.GetIdAsync("gordon", Arg.Any<CancellationToken>()).Returns("id1");

		Assert.Equal("id1", await _sut.GetIdAsync("gordon"));

		var set = Assert.Single(_database.ReceivedCalls(), c => c.GetMethodInfo().Name == nameof(IDatabase.StringSetAsync));
		Assert.Equal((RedisKey)Key, set.GetArguments()[0]);
		Assert.Equal((RedisValue)"id1", set.GetArguments()[1]);
	}

	[Fact]
	public async Task GetIdAsync_WhenUserMissing_DoesNotCache()
	{
		_database.KeyExistsAsync(Key, Arg.Any<CommandFlags>()).Returns(false);
		_inner.GetIdAsync("gordon", Arg.Any<CancellationToken>()).Returns((string?)null);

		Assert.Null(await _sut.GetIdAsync("gordon"));
		Assert.DoesNotContain(_database.ReceivedCalls(), c => c.GetMethodInfo().Name == nameof(IDatabase.StringSetAsync));
	}

	public static TheoryData<Exception> RedisFailures => new()
	{
		new RedisCommandException("command"),
		new RedisTimeoutException("timeout", CommandStatus.Unknown),
		new RedisException("down"),
	};

	[Theory]
	[MemberData(nameof(RedisFailures))]
	public async Task GetIdAsync_WhenRedisFails_FallsBackToInner(Exception failure)
	{
		_database.KeyExistsAsync(Key, Arg.Any<CommandFlags>()).ThrowsAsync(failure);
		_inner.GetIdAsync("gordon", Arg.Any<CancellationToken>()).Returns("id1");

		Assert.Equal("id1", await _sut.GetIdAsync("gordon"));
	}

	[Fact]
	public async Task GetIdAsync_WhenInnerThrows_Rethrows()
	{
		_database.KeyExistsAsync(Key, Arg.Any<CommandFlags>()).Returns(false);
		_inner.GetIdAsync("gordon", Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));

		await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.GetIdAsync("gordon").AsTask());
	}

	[Fact]
	public async Task PassThroughMembers_DelegateToInner()
	{
		var user = new UserInfo("id1", "gordon", "hashed", UserState.Enable, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch);
		_inner.GetAsync("id1", Arg.Any<CancellationToken>()).Returns(user);

		await _sut.AddAsync("id1", "gordon", "hashed");
		Assert.Equal(user, await _sut.GetAsync("id1"));
		await _sut.UpdatePasswordAsync("id1", "new");
		await _sut.InitializationAsync();

		await _inner.Received(1).AddAsync("id1", "gordon", "hashed", Arg.Any<CancellationToken>());
		await _inner.Received(1).UpdatePasswordAsync("id1", "new", Arg.Any<CancellationToken>());
		await _inner.Received(1).InitializationAsync(Arg.Any<CancellationToken>());
	}
}
