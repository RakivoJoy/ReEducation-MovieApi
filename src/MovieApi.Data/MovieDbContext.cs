using Microsoft.EntityFrameworkCore;
using MovieApi.Models;

namespace MovieApi.Data;

/// <summary>Maps movies, details, reviews, actors, genres, and their links to SQL Server.</summary>
public class MovieDbContext(DbContextOptions<MovieDbContext> options) : DbContext(options)
{
    internal const string UniqueMovieTitleIndex = "IX_Movies_Title";

    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<Genre> Genres => Set<Genre>();
    public DbSet<MovieGenre> MovieGenres => Set<MovieGenre>();
    public DbSet<MovieDetails> MovieDetails => Set<MovieDetails>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Actor> Actors => Set<Actor>();
    public DbSet<MovieActor> MovieActors => Set<MovieActor>();

    /// <summary>Configures relationship cardinalities, budget precision, and database constraints.</summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MovieDetails>().Property(details => details.Budget).HasPrecision(19, 4);
        modelBuilder.Entity<Movie>().Property(movie => movie.ContentRating).HasMaxLength(5);
        modelBuilder.Entity<Movie>().Property(movie => movie.CatalogVersion).IsConcurrencyToken();
        modelBuilder.Entity<Movie>().Property(movie => movie.Title).HasMaxLength(Movie.MaximumTitleLength)
            .UseCollation("Latin1_General_100_CI_AS_SC");
        modelBuilder.Entity<Movie>().HasIndex(movie => movie.Title).HasDatabaseName(UniqueMovieTitleIndex).IsUnique();

        modelBuilder.Entity<Genre>(genre =>
        {
            // Use the same name comparison on every database for lookups and uniqueness.
            genre.Property(item => item.Name).HasMaxLength(Genre.MaximumNameLength)
                .UseCollation("Latin1_General_100_CI_AS_SC");
            genre.HasIndex(item => item.Name).IsUnique();
        });

        modelBuilder.Entity<Movie>().HasMany(movie => movie.Genres).WithMany()
            .UsingEntity<MovieGenre>(
                genre => genre.HasOne<Genre>().WithMany().HasForeignKey(link => link.GenreId)
                    .OnDelete(DeleteBehavior.Restrict),
                movie => movie.HasOne<Movie>().WithMany().HasForeignKey(link => link.MovieId),
                join => join.HasKey(link => new { link.MovieId, link.GenreId }));

        modelBuilder.Entity<Movie>()
            .HasOne(movie => movie.Details)
            .WithOne(details => details.Movie)
            .HasForeignKey<MovieDetails>(details => details.MovieId);

        modelBuilder.Entity<Review>(review =>
        {
            // Enforce the allowed range even when writes bypass API validation.
            review.ToTable(table => table.HasCheckConstraint("CK_Reviews_Rating", "[Rating] BETWEEN 1 AND 5"));
            review.HasOne(item => item.Movie)
                .WithMany(movie => movie.Reviews)
                .HasForeignKey(item => item.MovieId);
        });

        modelBuilder.Entity<Movie>()
            .HasMany(movie => movie.Actors)
            .WithMany(actor => actor.Movies)
            .UsingEntity<MovieActor>(
                actor => actor.HasOne(castMember => castMember.Actor).WithMany()
                    .HasForeignKey(castMember => castMember.ActorId),
                movie => movie.HasOne(castMember => castMember.Movie).WithMany(movie => movie.Cast)
                    .HasForeignKey(castMember => castMember.MovieId),
                join =>
                {
                    join.ToTable("MovieActor");
                    join.HasKey(castMember => new { castMember.MovieId, castMember.ActorId });
                    join.Property(castMember => castMember.Role).HasMaxLength(200);
                });
    }
}
