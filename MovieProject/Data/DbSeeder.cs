using System;
using System.Linq;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MovieProject.Models;

namespace MovieProject.Data
{
    public static class DbSeeder
    {
        public static void EnsureSeedData(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var provider = scope.ServiceProvider;
            var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");
            var context = provider.GetRequiredService<MovieProjectContext>();

            try
            {
          
                context.Database.Migrate();

              
                if (context.User.Any())
                {
                    logger.LogInformation("Database already seeded.");
                    return;
                }

                var hasher = new PasswordHasher<User>();

                var alice = new User
                {
                    Username = "Alice",
                    Email = "alice@example.com"
                };
                alice.PasswordHash = hasher.HashPassword(alice, "123");

                var elin = new User
                {
                    Username = "Elin",
                    Email = "bob@example.com"
                };
                elin.PasswordHash = hasher.HashPassword(elin, "123");

                var maja = new User
                {
                    Username = "Maja",
                    Email = "bob@example.com"
                };
                maja.PasswordHash = hasher.HashPassword(maja, "123");

                var gustav = new User
                {
                    Username = "Gustav",
                    Email = "bob@example.com"
                };
                gustav.PasswordHash = hasher.HashPassword(gustav, "123");

                context.User.AddRange(alice, elin, maja, gustav);
                context.SaveChanges();

                var movies = new[]
                {
                    new Movie
                    {
                        Title = "Chinatown",
                        Director = "Roman Polanski",
                        ReleaseYear = 1974,
                        Description = "A private detective hired to expose an adulterer in 1930s Los Angeles finds himself caught up in a web of deceit, corruption, and murder.",
                        UserId = gustav.Id,
                        coverImageUrl = "/images/movies/1.png"
                    },
                    new Movie
                    {
                        Title = "Blade Runner",
                        Director = "Ridley Scott",
                        ReleaseYear = 1982,
                        Description = "A blade runner must pursue and terminate four replicants who stole a ship in space and have returned to Earth to find their creator.",
                        UserId = alice.Id,
                        coverImageUrl = "/images/movies/2.png"
                    },
                    new Movie
                    {
                        Title = "2001: A Space Odyssey",
                        Director = "Stanley Kubrick",
                        ReleaseYear = 1968,
                        Description = "When a mysterious artifact is uncovered on the Moon, a spacecraft manned by two humans and one supercomputer is sent to Jupiter to find its origins.",
                        UserId = elin.Id,
                        coverImageUrl = "/images/movies/3.png"
                    },
                     new Movie
                    {
                        Title = "Indiana Jones and the Last Crusade",
                        Director = "Steven Spielberg",
                        ReleaseYear = 1989,
                        Description = "In 1938, after his father goes missing while pursuing the Holy Grail, Indiana Jones finds himself up against the Nazis again to stop them from obtaining its powers.",
                        UserId = maja.Id,
                        coverImageUrl = "/images/movies/4.png"
                    },
                     new Movie
                    {
                        Title = "Citizen Kane",
                        Director = "Orson Welles",
                        ReleaseYear = 1941,
                        Description = "Following the death of publishing tycoon Charles Foster Kane, reporters scramble to uncover the meaning of his final utterance: 'Rosebud.'",
                        UserId = gustav.Id,
                        coverImageUrl = "/images/movies/5.png"
                    }
                };

                context.Movie.AddRange(movies);
                context.SaveChanges();

                logger.LogInformation("Seeded demo users and movies.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occurred seeding the DB.");
                throw;
            }
        }
    }
}
