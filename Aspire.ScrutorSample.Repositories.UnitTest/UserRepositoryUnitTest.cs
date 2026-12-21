using Aspire.ScrutorSample.Core.Enums;
using Aspire.ScrutorSample.Repositories.Models;

using Microsoft.Extensions.Logging.Abstractions;

using MongoDB.Driver;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Aspire.ScrutorSample.Repositories.UnitTest;

public class UserRepositoryUnitTest
{
	private static readonly DateTimeOffset Now = new(2024, 5, 6, 7, 8, 9, TimeSpan.Zero);

	private readonly IMongoCollection<User> _collection = Substitute.For<IMongoCollection<User>>();
	private readonly UserRepository _sut;

	public UserRepositoryUnitTest()
	{
		var client = Substitute.For<IMongoClient>();
		var database = Substitute.For<IMongoDatabase>();
		client.GetDatabase("sample", Arg.Any<MongoDatabaseSettings>()).Returns(database);
		database.GetCollection<User>("user", Arg.Any<MongoCollectionSettings>()).Returns(_collection);
		_collection.CollectionNamespace.Returns(new CollectionNamespace("sample", "user"));

		var timeProvider = Substitute.For<TimeProvider>();
		timeProvider.GetUtcNow().Returns(Now);

		_sut = new UserRepository(NullLogger<UserRepository>.Instance, timeProvider, client);
	}

	[Fact]
	public async Task AddAsync_InsertsEnabledUserWithCurrentTime()
	{
		await _sut.AddAsync("id1", "gordon", "hashed");

		await _collection.Received(1).InsertOneAsync(
			Arg.Is<User>(u => u.Id == "id1"
				&& u.Username == "gordon"
				&& u.Password == "hashed"
				&& u.State == (int)UserState.Enable
				&& u.CreatedAt == Now
				&& u.UpdateAt == Now),
			Arg.Any<InsertOneOptions>(),
			Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task GetByIdAsync_WhenFound_MapsUserInfo()
	{
		SetupFind(new User { Id = "id1", Username = "gordon", Password = "hashed", State = 1, CreatedAt = Now, UpdateAt = Now });

		var actual = await _sut.GetAsync("id1");

		Assert.NotNull(actual);
		Assert.Equal("id1", actual.Id);
		Assert.Equal("gordon", actual.Username);
		Assert.Equal("hashed", actual.Password);
		Assert.Equal(UserState.Enable, actual.State);
		Assert.Equal(Now, actual.CreatedAt);
		Assert.Equal(Now, actual.UpdateAt);
	}

	[Fact]
	public async Task GetByIdAsync_WhenMissing_ReturnsNull()
	{
		SetupFind();

		Assert.Null(await _sut.GetAsync("missing"));
	}

	[Fact]
	public async Task GetIdAsync_WhenFound_ReturnsId()
	{
		SetupFind(new User { Id = "id2", Username = "Alice", Password = "h", State = 0, CreatedAt = Now, UpdateAt = Now });

		Assert.Equal("id2", await _sut.GetIdAsync("alice"));
	}

	[Fact]
	public async Task GetIdAsync_WhenMissing_ReturnsNull()
	{
		SetupFind();

		Assert.Null(await _sut.GetIdAsync("nobody"));
	}

	[Fact]
	public async Task UpdatePasswordAsync_UpdatesOneDocument()
	{
		await _sut.UpdatePasswordAsync("id1", "new-hash");

		await _collection.Received(1).UpdateOneAsync(
			Arg.Any<FilterDefinition<User>>(),
			Arg.Any<UpdateDefinition<User>>(),
			Arg.Any<UpdateOptions>(),
			Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task InitializationAsync_CreatesUniqueUsernameIndex()
	{
		var indexes = Substitute.For<IMongoIndexManager<User>>();
		_collection.Indexes.Returns(indexes);

		await _sut.InitializationAsync();

		await indexes.Received(1).CreateOneAsync(
			Arg.Is<CreateIndexModel<User>>(m => m.Options.Unique == true && m.Options.Name == "ux_user"),
			Arg.Any<CreateOneIndexOptions>(),
			Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task InitializationAsync_WhenIndexCreationFails_DoesNotThrow()
	{
		var indexes = Substitute.For<IMongoIndexManager<User>>();
		indexes.CreateOneAsync(Arg.Any<CreateIndexModel<User>>(), Arg.Any<CreateOneIndexOptions>(), Arg.Any<CancellationToken>())
			.ThrowsAsync(new InvalidOperationException("boom"));
		_collection.Indexes.Returns(indexes);

		var exception = await Record.ExceptionAsync(() => _sut.InitializationAsync().AsTask());

		Assert.Null(exception);
	}

	private void SetupFind(params User[] users)
	{
		var cursor = Substitute.For<IAsyncCursor<User>>();
		cursor.MoveNext(Arg.Any<CancellationToken>()).Returns(users.Length > 0, false);
		cursor.MoveNextAsync(Arg.Any<CancellationToken>()).Returns(users.Length > 0, false);
		cursor.Current.Returns(users);

		_collection.FindAsync(
				Arg.Any<FilterDefinition<User>>(),
				Arg.Any<FindOptions<User, User>>(),
				Arg.Any<CancellationToken>())
			.Returns(cursor);
	}
}
