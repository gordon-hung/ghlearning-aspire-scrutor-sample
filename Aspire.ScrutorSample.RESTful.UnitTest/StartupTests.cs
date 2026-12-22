using System.Net.Http.Json;

using Aspire.ScrutorSample.Core;
using Aspire.ScrutorSample.Core.Enums;
using Aspire.ScrutorSample.Core.Models;
using Aspire.ScrutorSample.RESTful.ViewModels;

using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

namespace Aspire.ScrutorSample.RESTful.UnitTest;

public class StartupTests
{
	private readonly IUserRepository _repository = Substitute.For<IUserRepository>();

	[Fact]
	public async Task Alive_ReturnsHealthy()
	{
		await using var factory = CreateFactory();
		using var client = factory.CreateClient();

		Assert.Equal("Healthy", await client.GetStringAsync("/alive"));
	}

	[Fact]
	public async Task Swagger_DescribesTheEndpoints()
	{
		await using var factory = CreateFactory();
		using var client = factory.CreateClient();

		Assert.Contains("\"/api/Users\"", await client.GetStringAsync("/swagger/v1/swagger.json"));
	}

	[Fact]
	public async Task Startup_SeedsTheDefaultUser()
	{
		await using var factory = CreateFactory();
		using var client = factory.CreateClient();

		await _repository.Received(1).AddAsync(
			Arg.Any<string>(),
			"gordon_hung",
			Arg.Is<string>(x => !string.IsNullOrEmpty(x)),
			Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task GetUserById_ReturnsTheStoredUser()
	{
		var createdAt = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
		_repository.GetAsync("user-id", Arg.Any<CancellationToken>())
			.Returns(new UserInfo("user-id", "someone", "hash", UserState.Enable, createdAt, createdAt.AddDays(1)));
		await using var factory = CreateFactory();
		using var client = factory.CreateClient();

		var user = await client.GetFromJsonAsync<UserInfoViewModel>("/api/users/user-id/id");

		Assert.Equal(new UserInfoViewModel("user-id", "someone", UserState.Enable, createdAt, createdAt.AddDays(1)), user);
	}

	private IsolatedAppFactory CreateFactory() => new(services => services.AddSingleton(_repository));
}
