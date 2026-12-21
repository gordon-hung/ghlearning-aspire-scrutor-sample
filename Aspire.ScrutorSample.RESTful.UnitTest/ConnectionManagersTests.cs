using MongoDB.Driver;

using NSubstitute;

using StackExchange.Redis;

namespace Aspire.ScrutorSample.RESTful.UnitTest;

public class ConnectionManagersTests
{
	[Fact]
	public void MongoDBConnectionManager_ExposesClient()
	{
		var client = Substitute.For<IMongoClient>();

		Assert.Same(client, new MongoDBConnectionManager(client).MongoClient);
	}

	[Fact]
	public void RedisConnectionManager_ExposesDatabaseAndClosesMultiplexerOnce()
	{
		var database = Substitute.For<IDatabase>();
		var multiplexer = Substitute.For<IConnectionMultiplexer>();
		multiplexer.GetDatabase(Arg.Any<int>(), Arg.Any<object?>()).Returns(database);
		var sut = new RedisConnectionManager(multiplexer);

		Assert.Same(database, sut.Database);
		sut.Dispose();
		sut.Dispose();

		multiplexer.Received(1).Close(Arg.Any<bool>());
		multiplexer.Received(1).Dispose();
	}
}
