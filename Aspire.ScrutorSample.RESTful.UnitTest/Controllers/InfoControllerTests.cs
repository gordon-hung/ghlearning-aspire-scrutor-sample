using System.Text.Json;

using Aspire.ScrutorSample.RESTful.Controllers;

using Microsoft.AspNetCore.Hosting;

using NSubstitute;

namespace Aspire.ScrutorSample.RESTful.UnitTest.Controllers;

public class InfoControllerTests
{
	[Fact]
	public async Task GetAsync_ReturnsHostInformation()
	{
		var environment = Substitute.For<IWebHostEnvironment>();
		environment.EnvironmentName.Returns("UnitTest");

		var result = await new InfoController().GetAsync(environment);

		using var json = JsonDocument.Parse(JsonSerializer.Serialize(result));
		var root = json.RootElement;
		Assert.Equal("UnitTest", root.GetProperty("Environment").GetString());
		Assert.Equal(Environment.MachineName, root.GetProperty("MachineName").GetString());
		Assert.Equal(System.Net.Dns.GetHostName(), root.GetProperty("HostName").GetString());
		Assert.Equal(Environment.ProcessorCount, root.GetProperty("ProcessCount").GetInt32());
		Assert.False(string.IsNullOrEmpty(root.GetProperty("OsVersion").GetString()));
	}
}
