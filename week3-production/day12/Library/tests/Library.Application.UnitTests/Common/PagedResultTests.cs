using Library.Application.Common;

namespace Library.Application.UnitTests.Common;

// Day 12 Step 2: [Theory] = ONE test method, run MANY times with different data.
// (Jest: it.each([...])('...', (a, b) => ...).)
public class PagedResultTests
{
    // Each [InlineData] is ONE run. Its values go into the parameters, in order.
    // xUnit shows each run as its own test, so you see exactly which row failed.
    [Theory]
    [InlineData(0, 10, 0)]    // no rows → 0 pages
    [InlineData(1, 10, 1)]    // 1 row → 1 page
    [InlineData(10, 10, 1)]   // exactly full → still 1 page
    [InlineData(11, 10, 2)]   // 1 extra row → a new page (rounds UP)
    [InlineData(25, 10, 3)]
    [InlineData(5, 1, 5)]
    public void TotalPages_RoundsUp(int totalCount, int pageSize, int expectedPages)
    {
        // Arrange
        var result = new PagedResult<string>([], Page: 1, PageSize: pageSize, TotalCount: totalCount);

        // Act
        int pages = result.TotalPages;

        // Assert
        Assert.Equal(expectedPages, pages);
    }
}
