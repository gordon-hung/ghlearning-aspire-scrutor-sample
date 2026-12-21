using Aspire.ScrutorSample.Core.ApplicationServices;

using MediatR;

using Microsoft.Extensions.DependencyInjection;

namespace Aspire.ScrutorSample.Core.UnitTest.DependencyInjection;

public class ServiceCollectionExtensionsUnitTest
{
	[Fact]
	public void AddScrutorSampleCore_RegistersMediatorAndHandlers()
	{
		var services = new ServiceCollection().AddScrutorSampleCore();

		Assert.Contains(services, d => d.ServiceType == typeof(IMediator));
		Assert.Contains(services, d => d.ServiceType == typeof(IRequestHandler<UserAddRequest, string>));
		Assert.Contains(services, d => d.ServiceType == typeof(IRequestHandler<UserGetRequest, UserInfoResponse?>));
		Assert.Contains(services, d => d.ServiceType == typeof(IRequestHandler<UserGetByUsernameRequest, UserInfoResponse?>));
		Assert.Contains(services, d => d.ServiceType == typeof(IRequestHandler<UserLoginRequest, bool>));
		Assert.Contains(services, d => d.ServiceType == typeof(IRequestHandler<UserUpdatePasswordRequest>));
	}
}
