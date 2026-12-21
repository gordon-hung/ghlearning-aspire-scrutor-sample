using Aspire.ScrutorSample.Repositories.Extensions;
using Aspire.ScrutorSample.Repositories.Models;

namespace Aspire.ScrutorSample.Repositories.UnitTest;

public class TableExtensionsUnitTest
{
	[Fact]
	public void GetTableName_WithTableAttribute_ReturnsAttributeName()
		=> Assert.Equal("user", typeof(User).GetTableName());

	[Fact]
	public void GetTableName_WithoutTableAttribute_ReturnsTypeName()
		=> Assert.Equal(nameof(TableExtensionsUnitTest), typeof(TableExtensionsUnitTest).GetTableName());
}
