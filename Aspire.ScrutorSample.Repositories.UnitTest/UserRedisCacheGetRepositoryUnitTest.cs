using System.Text.Json;
using System.Text.Json.Serialization;

using Aspire.ScrutorSample.Core;
using Aspire.ScrutorSample.Core.Enums;
using Aspire.ScrutorSample.Core.Models;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using StackExchange.Redis;

namespace Aspire.ScrutorSample.Repositories.UnitTest;

public class UserRedisCacheGetRepositoryUnitTest
{
	private const string Key = "sampleuser:get:id1";
	private static readonly DateTimeOffset Now = new(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);
	private static readonly UserInfo User = new("id1", "gordon", "hashed", UserState.Enable, Now, Now);
	private static readonly JsonSerializerOptions SerializerOptions = new()
	{
		PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
		Converters = { new JsonStringEnumConverter() }
	};

	private readonly IUserRepository _inner = Substitute.For<IUserRepository>();
	private readonly IDatabase _database = Substitute.For<IDatabase>();
	private readonly UserRedisCacheGetRepository _sut;

	public UserRedisCacheGetRepositoryUnitTest()
		=> _sut = new UserRedisCacheGetRepository(_inner, _database, TimeSpan.FromMinutes(1), NullLogger<UserRedisCacheGetRepository>.Instance);

	[Fact]
	public async Task GetAsync_WhenCached_ReturnsCachedUserWithoutCallingInner()
	{
		_database.KeyExistsAsync(Key, Arg.Any<CommandFlags>()).Returns(true);
		_database.StringGetAsync(Key, Arg.Any<CommandFlags>()).Returns((RedisValue)JsonSerializer.Serialize(User, SerializerOptions));

		var actual = await _sut.GetAsync("id1");

		Assert.Equal(User, actual);
		await _inner.DidNotReceive().GetAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task GetAsync_WhenNotCached_LoadsFromInnerAndCachesIt()
	{
		_database.KeyExistsAsync(Key, Arg.Any<CommandFlags>()).Returns(false);
		_inner.GetAsync("id1", Arg.Any<CancellationToken>()).Returns(User);

		var actual = await _sut.GetAsync("id1");

		Assert.Equal(User, actual);
		var set = Assert.Single(_database.ReceivedCalls(), c => c.GetMethodInfo().Name == nameof(IDatabase.StringSetAsync));
		Assert.Equal((RedisKey)Key, set.GetArguments()[0]);
		Assert.Equal(User, JsonSerializer.Deserialize<UserInfo>(((RedisValue)set.GetArguments()[1]!).ToString(), SerializerOptions));
	}

	[Fact]
	public async Task GetAsync_WhenUserMissing_DoesNotCache()
	{
		_database.KeyExistsAsync(Key, Arg.Any<CommandFlags>()).Returns(false);
		_inner.GetAsync("id1", Arg.Any<CancellationToken>()).Returns((UserInfo?)null);

		Assert.Null(await _sut.GetAsync("id1"));
		Assert.DoesNotContain(_database.ReceivedCalls(), c => c.GetMethodInfo().Name == nameof(IDatabase.StringSetAsync));
	}

	[Fact]
	public async Task GetAsync_WhenRedisFails_FallsBackToInner()
	{
		_database.KeyExistsAsync(Key, Arg.Any<CommandFlags>()).ThrowsAsync(new RedisException("down"));
		_inner.GetAsync("id1", Arg.Any<CancellationToken>()).Returns(User);

		Assert.Equal(User, await _sut.GetAsync("id1"));
	}

	[Fact]
	public async Task GetAsync_WhenInnerThrows_Rethrows()
	{
		_database.KeyExistsAsync(Key, Arg.Any<CommandFlags>()).Returns(false);
		_inner.GetAsync("id1", Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));

		await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.GetAsync("id1").AsTask());
	}

	[Fact]
	public async Task UpdatePasswordAsync_UpdatesInnerAndEvictsCache()
	{
		await _sut.UpdatePasswordAsync("id1", "new-hash");

		await _inner.Received(1).UpdatePasswordAsync("id1", "new-hash", Arg.Any<CancellationToken>());
		await _database.Received(1).KeyDeleteAsync(Key, CommandFlags.FireAndForget);
	}

	[Fact]
	public async Task UpdatePasswordAsync_WhenInnerThrows_Rethrows()
	{
		_inner.UpdatePasswordAsync("id1", "new-hash", Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("boom"));

		await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.UpdatePasswordAsync("id1", "new-hash").AsTask());
		await _database.DidNotReceive().KeyDeleteAsync(Arg.Any<RedisKey>(), Arg.Any<CommandFlags>());
	}

	[Fact]
	public async Task PassThroughMembers_DelegateToInner()
	{
		_inner.GetIdAsync("gordon", Arg.Any<CancellationToken>()).Returns("id1");

		await _sut.AddAsync("id1", "gordon", "hashed");
		Assert.Equal("id1", await _sut.GetIdAsync("gordon"));
		await _sut.InitializationAsync();

		await _inner.Received(1).AddAsync("id1", "gordon", "hashed", Arg.Any<CancellationToken>());
		await _inner.Received(1).InitializationAsync(Arg.Any<CancellationToken>());
	}
}
