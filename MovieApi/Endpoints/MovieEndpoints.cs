using MovieApi.Models;
using MovieApi.DTOs;
using MovieApi.Repositories;

namespace MovieApi.Endpoints;

public static class MovieEndpoints
{
    public static void MapMovieEndpoints(this WebApplication app)
    {
        var movies = app.MapGroup("/api/movies");

        movies.MapGet("", GetAllMovies);
        movies.MapGet("/{id}", GetMovieByIdAsync);
        movies.MapPost("", CreateMovieAsync);
        movies.MapDelete("/{id}", DeleteMovieAsync);
        movies.MapPut("/{id}", UpdateMovieAsync);
        movies.MapPatch("/{id}", PatchMovieAsync);
    }

    // Varje endpoint är en egen metod (UTANFÖR MapMovieEndpoints)
    // så att den kan anropas direkt från enhetstester.

    public static async Task<IResult> GetAllMovies(
        IMovieRepository repository)
    {
        List<Movie> result = await repository.GetMoviesAsync();

        return Results.Ok(result);
    }

    public static async Task<IResult> GetMovieByIdAsync(
        int id,
        IMovieRepository repository)
    {
        if (id <= 0)
        {
            return Results.BadRequest(new
            {
                message = "ID must be greater than zero."
            });
        }

        Movie? movie = await repository.GetMovieAsync(id);

        if (movie is null)
        {
            return Results.NotFound(new
            {
                message = "Movie not found."
            });
        }

        return Results.Ok(movie);
    }

    public static async Task<IResult> CreateMovieAsync(
        CreateMovieDto data,
        IMovieRepository repository)
    {
        if (string.IsNullOrWhiteSpace(data.Title) ||
            string.IsNullOrWhiteSpace(data.Director) ||
            data.ReleaseYear < 1888)
        {
            return Results.BadRequest(new
            {
                message = "Invalid movie data."
            });
        }

        Movie movie = await repository.CreateMovieAsync(data);

        return Results.Created($"/api/movies/{movie.Id}", movie);
    }

    public static async Task<IResult> DeleteMovieAsync(
        string id,
        IMovieRepository repository)
    {
        if (!int.TryParse(id, out int movieId) || movieId <= 0)
        {
            return Results.BadRequest(new
            {
                message = "Invalid movie ID."
            });
        }

        bool deleted = await repository.DeleteMovieAsync(movieId);

        if (!deleted)
        {
            return Results.NotFound(new
            {
                message = "Movie not found."
            });
        }

        return Results.NoContent();
    }

    public static async Task<IResult> UpdateMovieAsync(
        int id,
        UpdateMovieDto data,
        IMovieRepository repository)
    {
        if (id <= 0 ||
            string.IsNullOrWhiteSpace(data.Title) ||
            string.IsNullOrWhiteSpace(data.Director) ||
            data.ReleaseYear < 1888)
        {
            return Results.BadRequest(new
            {
                message = "Invalid movie data."
            });
        }

        Movie? movie = await repository.UpdateMovieAsync(id, data);

        if (movie is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(movie);
    }

    public static async Task<IResult> PatchMovieAsync(
        int id,
        PatchMovieDto data,
        IMovieRepository repository)
    {
        if (id <= 0 ||
            (data.Title is not null &&
             string.IsNullOrWhiteSpace(data.Title)) ||
            (data.Director is not null &&
             string.IsNullOrWhiteSpace(data.Director)) ||
            (data.ReleaseYear is not null &&
             data.ReleaseYear < 1888))
        {
            return Results.BadRequest(new
            {
                message = "Invalid movie data."
            });
        }

        Movie? movie = await repository.PatchMovieAsync(id, data);

        if (movie is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(movie);
    }
}
