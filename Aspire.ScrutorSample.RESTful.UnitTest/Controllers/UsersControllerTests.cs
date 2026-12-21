using Aspire.ScrutorSample.Core;
using Aspire.ScrutorSample.Core.ApplicationServices;
using Aspire.ScrutorSample.Core.Enums;
using Aspire.ScrutorSample.RESTful.Controllers;
using Aspire.ScrutorSample.RESTful.ViewModels;

using MediatR;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using NSubstitute;

namespace Aspire.ScrutorSample.RESTful.UnitTest.Controllers;

public class UsersControllerTests
{
	private static readonly DateTimeOffset Now = new(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private readonly IMediator _mediator = Substitute.For<IMediator>();

	private static UsersController CreateSut() => new()
	{
		ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
	};

	[Fact]
	public async Task NewId_ReturnsGeneratedId()
	{
		var generator = Substitute.For<IUserIdGenerator>();
		generator.NewId().Returns("abc123");

		Assert.Equal("abc123", await CreateSut().NewId(generator));
	}

	[Fact]
	public async Task UserAddAsync_SendsUserAddRequest()
	{
		_mediator.Send(Arg.Any<UserAddRequest>(), Arg.Any<CancellationToken>()).Returns("new-id");

		var actual = await CreateSut().UserAddAsync(_mediator, new UserAddViewModel { UserName = "gordon", Password = "P@ssw0rd" });

		Assert.Equal("new-id", actual);
		await _mediator.Received(1).Send(new UserAddRequest("gordon", "P@ssw0rd"), Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task UserGetByIdAsync_WhenFound_ReturnsViewModel()
	{
		_mediator.Send(new UserGetRequest("id1"), Arg.Any<CancellationToken>())
			.Returns(new UserInfoResponse("id1", "gordon", UserState.Enable, Now, Now));

		var actual = await CreateSut().UserGetByIdAsync(_mediator, "id1");

		Assert.Equal(new UserInfoViewModel("id1", "gordon", UserState.Enable, Now, Now), actual);
	}

	[Fact]
	public async Task UserGetByIdAsync_WhenMissing_ReturnsNull()
	{
		_mediator.Send(Arg.Any<UserGetRequest>(), Arg.Any<CancellationToken>()).Returns((UserInfoResponse?)null);

		Assert.Null(await CreateSut().UserGetByIdAsync(_mediator, "missing"));
	}

	[Fact]
	public async Task UserGetByUsernameAsync_WhenFound_ReturnsViewModel()
	{
		_mediator.Send(new UserGetByUsernameRequest("gordon"), Arg.Any<CancellationToken>())
			.Returns(new UserInfoResponse("id1", "gordon", UserState.Disable, Now, Now));

		var actual = await CreateSut().UserGetByUsernameAsync(_mediator, "gordon");

		Assert.Equal(new UserInfoViewModel("id1", "gordon", UserState.Disable, Now, Now), actual);
	}

	[Fact]
	public async Task UserGetByUsernameAsync_WhenMissing_ReturnsNull()
	{
		_mediator.Send(Arg.Any<UserGetByUsernameRequest>(), Arg.Any<CancellationToken>()).Returns((UserInfoResponse?)null);

		Assert.Null(await CreateSut().UserGetByUsernameAsync(_mediator, "nobody"));
	}

	[Fact]
	public async Task UserUpdatePasswordAsync_SendsUpdatePasswordRequest()
	{
		await CreateSut().UserUpdatePasswordAsync(_mediator, "id1", new UserUpdatePasswordViewModel { Password = "N3wP@ssword" });

		await _mediator.Received(1).Send(new UserUpdatePasswordRequest("id1", "N3wP@ssword"), Arg.Any<CancellationToken>());
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task UserLoginAsync_ReturnsVerificationResult(bool verified)
	{
		_mediator.Send(new UserLoginRequest("gordon", "P@ssw0rd"), Arg.Any<CancellationToken>()).Returns(verified);

		Assert.Equal(verified, await CreateSut().UserLoginAsync(_mediator, new UserLoginViewModel { UserName = "gordon", Password = "P@ssw0rd" }));
	}
}
