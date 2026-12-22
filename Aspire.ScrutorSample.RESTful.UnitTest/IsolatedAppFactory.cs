using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using Aspire.ScrutorSample.RESTful.Controllers;

namespace Aspire.ScrutorSample.RESTful.UnitTest;

/// <summary>
/// Hosts the real startup pipeline in memory. Connection strings point at unresolvable hosts, the OTLP exporter is
/// off, and the caller replaces every client that would leave the process.
/// </summary>
public sealed class IsolatedAppFactory(Action<IServiceCollection> configureServices) : WebApplicationFactory<InfoController>
{
	protected override void ConfigureWebHost(IWebHostBuilder builder)
		=> builder
			.UseEnvironment("Development")
			.UseSetting("OTEL_EXPORTER_OTLP_ENDPOINT", string.Empty)
			.UseSetting("ConnectionStrings:mongodb", "mongodb://mongodb.invalid:27017/tests")
			.UseSetting("ConnectionStrings:redis", "redis.invalid:6379,abortConnect=false")
			.ConfigureTestServices(configureServices);
}
