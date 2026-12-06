using MovieApi.DTOs;
using Xunit;

namespace MovieApi.UnitTests;

/// <summary>Verifies page normalization and metadata calculations without HTTP or SQL Server.</summary>
public class PaginationTests
{
    [Fact]
    public void DefaultPageStartsAtTheFirstItem()
    {
        var page = new PageRequest();

        Assert.Equal(1, page.Page);
        Assert.Equal(10, page.PageSize);
        Assert.Equal(0L, page.Offset);
    }

    [Fact]
    public void OffsetUsesTheCappedSize()
    {
        var page = new PageRequest(2, 110);

        Assert.Equal(100, page.PageSize);
        Assert.Equal(100L, page.Offset);
    }

    [Fact]
    public void LastRepresentablePageDoesNotOverflow()
    {
        var page = new PageRequest(int.MaxValue, 100);

        Assert.Equal(214_748_364_600L, page.Offset);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(100, 1)]
    [InlineData(101, 2)]
    [InlineData(int.MaxValue, 21_474_837)]
    public void TotalPagesIncludesAPartialLastPage(int count, int expected)
    {
        var result = new PagedResult<int>([], count, new PageRequest(pageSize: 100));

        Assert.Equal(expected, result.TotalPages);
    }
}
