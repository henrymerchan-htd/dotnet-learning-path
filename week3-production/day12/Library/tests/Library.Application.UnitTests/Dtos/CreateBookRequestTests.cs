using Library.Application.Dtos;
using Library.Domain.Entities;

namespace Library.Application.UnitTests.Dtos;

// Day 12 Step 1: the FIRST unit test.
// A test class is a normal class. xUnit creates a NEW instance for EVERY test,
// so tests never share state. (Jest: a describe() block.)
public class CreateBookRequestTests
{
    // [Fact] = "this is a test" (Jest: it('...') / test('...')).
    // Name: Method_Situation_ExpectedResult, so a failing test explains itself.
    [Fact]
    public void ToEntity_TrimsTextAndMakesTheBookAvailable()
    {
        // ARRANGE: prepare the input.
        var request = new CreateBookRequest("  Dune  ", " Frank Herbert ", 1965);

        // ACT: run the ONE thing being tested.
        Book book = request.ToEntity();

        // ASSERT: check the result (Jest: expect(x).toBe(y)).
        Assert.Equal("Dune", book.Title);
        Assert.Equal("Frank Herbert", book.Author);
        Assert.Equal(1965, book.Year);
        Assert.True(book.IsAvailable);
        Assert.Equal(0, book.Id);   // the database chooses the Id, not the request
    }
}
