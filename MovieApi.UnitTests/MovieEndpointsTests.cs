using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using MovieApi.DTOs;
using MovieApi.Endpoints;
using MovieApi.Models;
using MovieApi.Repositories;
using NSubstitute;
using Xunit;

namespace MovieApi.UnitTests;

// Enhetstester för MovieEndpoints.
// Databasen byts ut mot en "fejk" (mock) med NSubstitute,
// så testerna kör snabbt och behöver ingen MySQL.
public class MovieEndpointsTests
{
    private readonly IMovieRepository _repository =
        Substitute.For<IMovieRepository>();

    private static readonly Movie Interstellar =
        new(1, "Interstellar", "Christopher Nolan", 2014);

    // Hjälpmetod: läser ut statuskoden ur ett IResult.
    private static int StatusOf(IResult result) =>
        Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode!.Value;

    // Hjälpmetod: läser ut värdet (body) ur ett IResult.
    private static object? BodyOf(IResult result) =>
        Assert.IsAssignableFrom<IValueHttpResult>(result).Value;

    // ---------- GET /api/movies ----------

    [Fact]
    public async Task GetMovies_ReturnsOk_WithAllMovies()
    {
        // Arrange
        List<Movie> movies = [Interstellar, new(2, "The Matrix", "The Wachowskis", 1999)];
        _repository.GetMoviesAsync().Returns(movies);

        // Act
        IResult result = await MovieEndpoints.GetAllMovies(_repository);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, StatusOf(result));
        Assert.Equal(movies, BodyOf(result));
    }

    [Fact]
    public async Task GetMovies_ReturnsOk_WithEmptyList_WhenNoMovies()
    {
        _repository.GetMoviesAsync().Returns(new List<Movie>());

        IResult result = await MovieEndpoints.GetAllMovies(_repository);

        Assert.Equal(StatusCodes.Status200OK, StatusOf(result));
        Assert.Empty(Assert.IsType<List<Movie>>(BodyOf(result)));
    }

    // ---------- GET /api/movies/{id} ----------

    // (Testet för 200 OK finns i lärarens UnitTest1.cs)

    [Fact]
    public async Task GetMovieById_ReturnsNotFound_WhenMovieDoesNotExist()
    {
        _repository.GetMovieAsync(99).Returns((Movie?)null);

        IResult result = await MovieEndpoints.GetMovieByIdAsync(99, _repository);

        Assert.Equal(StatusCodes.Status404NotFound, StatusOf(result));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetMovieById_ReturnsBadRequest_WhenIdIsNotPositive(int id)
    {
        IResult result = await MovieEndpoints.GetMovieByIdAsync(id, _repository);

        Assert.Equal(StatusCodes.Status400BadRequest, StatusOf(result));
        // Databasen ska inte ens anropas om ID:t är ogiltigt.
        await _repository.DidNotReceive().GetMovieAsync(Arg.Any<int>());
    }

    // ---------- POST /api/movies ----------

    [Fact]
    public async Task CreateMovie_ReturnsCreated_WithLocation()
    {
        var data = new CreateMovieDto("Interstellar", "Christopher Nolan", 2014);
        _repository.CreateMovieAsync(data).Returns(Interstellar);

        IResult result = await MovieEndpoints.CreateMovieAsync(data, _repository);

        Assert.Equal(StatusCodes.Status201Created, StatusOf(result));
        Assert.Equal(Interstellar, BodyOf(result));

        var created = Assert.IsType<Created<Movie>>(result);
        Assert.Equal("/api/movies/1", created.Location);
    }

    [Theory]
    [InlineData("", "Christopher Nolan", 2014)]     // tom titel
    [InlineData("   ", "Christopher Nolan", 2014)]  // bara mellanslag
    [InlineData("Interstellar", "", 2014)]          // tom regissör
    [InlineData("Interstellar", "Christopher Nolan", 1887)] // för gammalt år
    public async Task CreateMovie_ReturnsBadRequest_WhenDataIsInvalid(
        string title, string director, int year)
    {
        var data = new CreateMovieDto(title, director, year);

        IResult result = await MovieEndpoints.CreateMovieAsync(data, _repository);

        Assert.Equal(StatusCodes.Status400BadRequest, StatusOf(result));
        await _repository.DidNotReceive().CreateMovieAsync(Arg.Any<CreateMovieDto>());
    }

    [Fact]
    public async Task CreateMovie_AcceptsYear1888()
    {
        // 1888 är gränsvärdet, det första tillåtna året.
        var data = new CreateMovieDto("Roundhay Garden Scene", "Louis Le Prince", 1888);
        _repository.CreateMovieAsync(data)
            .Returns(new Movie(5, data.Title, data.Director, data.ReleaseYear));

        IResult result = await MovieEndpoints.CreateMovieAsync(data, _repository);

        Assert.Equal(StatusCodes.Status201Created, StatusOf(result));
    }

    // ---------- DELETE /api/movies/{id} ----------

    [Fact]
    public async Task DeleteMovie_ReturnsNoContent_WhenDeleted()
    {
        _repository.DeleteMovieAsync(1).Returns(true);

        IResult result = await MovieEndpoints.DeleteMovieAsync("1", _repository);

        Assert.Equal(StatusCodes.Status204NoContent, StatusOf(result));
    }

    [Fact]
    public async Task DeleteMovie_ReturnsNotFound_WhenMovieDoesNotExist()
    {
        _repository.DeleteMovieAsync(99).Returns(false);

        IResult result = await MovieEndpoints.DeleteMovieAsync("99", _repository);

        Assert.Equal(StatusCodes.Status404NotFound, StatusOf(result));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("-5")]
    public async Task DeleteMovie_ReturnsBadRequest_WhenIdIsInvalid(string id)
    {
        IResult result = await MovieEndpoints.DeleteMovieAsync(id, _repository);

        Assert.Equal(StatusCodes.Status400BadRequest, StatusOf(result));
        await _repository.DidNotReceive().DeleteMovieAsync(Arg.Any<int>());
    }

    // ---------- PUT /api/movies/{id} ----------

    [Fact]
    public async Task UpdateMovie_ReturnsOk_WithUpdatedMovie()
    {
        var data = new UpdateMovieDto("Interstellar 2", "Christopher Nolan", 2030);
        var updated = new Movie(1, data.Title, data.Director, data.ReleaseYear);
        _repository.UpdateMovieAsync(1, data).Returns(updated);

        IResult result = await MovieEndpoints.UpdateMovieAsync(1, data, _repository);

        Assert.Equal(StatusCodes.Status200OK, StatusOf(result));
        Assert.Equal(updated, BodyOf(result));
    }

    [Fact]
    public async Task UpdateMovie_ReturnsNotFound_WhenMovieDoesNotExist()
    {
        var data = new UpdateMovieDto("Titel", "Regissör", 2000);
        _repository.UpdateMovieAsync(99, data).Returns((Movie?)null);

        IResult result = await MovieEndpoints.UpdateMovieAsync(99, data, _repository);

        Assert.Equal(StatusCodes.Status404NotFound, StatusOf(result));
    }

    [Theory]
    [InlineData(0, "Titel", "Regissör", 2000)]  // ogiltigt id
    [InlineData(1, "", "Regissör", 2000)]       // tom titel
    [InlineData(1, "Titel", " ", 2000)]         // tom regissör
    [InlineData(1, "Titel", "Regissör", 1800)]  // för gammalt år
    public async Task UpdateMovie_ReturnsBadRequest_WhenDataIsInvalid(
        int id, string title, string director, int year)
    {
        var data = new UpdateMovieDto(title, director, year);

        IResult result = await MovieEndpoints.UpdateMovieAsync(id, data, _repository);

        Assert.Equal(StatusCodes.Status400BadRequest, StatusOf(result));
        await _repository.DidNotReceive()
            .UpdateMovieAsync(Arg.Any<int>(), Arg.Any<UpdateMovieDto>());
    }

    // ---------- PATCH /api/movies/{id} ----------

    [Fact]
    public async Task PatchMovie_ReturnsOk_WhenOnlyTitleIsSent()
    {
        // Vid PATCH får fält vara null = "ändra inte det här fältet".
        var data = new PatchMovieDto("Ny titel", null, null);
        var patched = Interstellar with { Title = "Ny titel" };
        _repository.PatchMovieAsync(1, data).Returns(patched);

        IResult result = await MovieEndpoints.PatchMovieAsync(1, data, _repository);

        Assert.Equal(StatusCodes.Status200OK, StatusOf(result));
        Assert.Equal(patched, BodyOf(result));
    }

    [Fact]
    public async Task PatchMovie_ReturnsNotFound_WhenMovieDoesNotExist()
    {
        var data = new PatchMovieDto("Ny titel", null, null);
        _repository.PatchMovieAsync(99, data).Returns((Movie?)null);

        IResult result = await MovieEndpoints.PatchMovieAsync(99, data, _repository);

        Assert.Equal(StatusCodes.Status404NotFound, StatusOf(result));
    }

    [Theory]
    [InlineData(0, "Titel", null, null)]  // ogiltigt id
    [InlineData(1, "", null, null)]       // titel skickad men tom
    [InlineData(1, null, "  ", null)]     // regissör skickad men tom
    [InlineData(1, null, null, 1000)]     // för gammalt år
    public async Task PatchMovie_ReturnsBadRequest_WhenDataIsInvalid(
        int id, string? title, string? director, int? year)
    {
        var data = new PatchMovieDto(title, director, year);

        IResult result = await MovieEndpoints.PatchMovieAsync(id, data, _repository);

        Assert.Equal(StatusCodes.Status400BadRequest, StatusOf(result));
        await _repository.DidNotReceive()
            .PatchMovieAsync(Arg.Any<int>(), Arg.Any<PatchMovieDto>());
    }
}
