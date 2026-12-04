using Microsoft.AspNetCore.Http;
using MovieApi.DTOs;
using MovieApi.Endpoints;
using MovieApi.Models;
using MovieApi.Repositories;
using NSubstitute;
using Xunit;

namespace MovieApi.UnitTests;

public class UnitTest1
{
    [Fact]
    public async Task GetMovieById_ReturnsOk_WhenMovieExists()
    {
        // Arrange
        var repository = Substitute.For<IMovieRepository>();
        var movie = new Movie(1, "Interstellar", "Christopher Nolan", 2014);

        repository.GetMovieAsync(1).Returns(Task.FromResult<Movie?>(movie));

        // Act
        IResult result = await MovieEndpoints.GetMovieByIdAsync(1, repository);

        // Assert
        var status = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status200OK, status.StatusCode);

        var body = Assert.IsAssignableFrom<IValueHttpResult>(result);
        Assert.Equal(movie, Assert.IsType<Movie>(body.Value));
    }
}
