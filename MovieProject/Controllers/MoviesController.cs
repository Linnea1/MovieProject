using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MovieProject.Data;
using MovieProject.Models;

namespace MovieProject.Controllers
{
    [Authorize]
    public class MoviesController : Controller
    {
        private readonly MovieProjectContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<MoviesController> _logger;

        private const string PlaceholderPath = "/images/movies/Placeholder.png";

        public MoviesController(MovieProjectContext context, IWebHostEnvironment env, ILogger<MoviesController> logger)
        {
            _context = context;
            _env = env;
            _logger = logger;
        }

        // GET: Movies
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var movies = await _context.Movie
                .Include(m => m.User)
                .ToListAsync();

            return View(movies);
        }

        // GET: Movies/Search?searchString=...
        [AllowAnonymous]
        public IActionResult Search(string searchString)
        {
            var movies = _context.Movie
                .Include(m => m.User)
                .ToList();

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                var q = searchString.Trim();
                movies = movies.Where(m =>
                        (!string.IsNullOrEmpty(m.Title) && m.Title.Contains(q, StringComparison.OrdinalIgnoreCase))
                     || (!string.IsNullOrEmpty(m.Director) && m.Director.Contains(q, StringComparison.OrdinalIgnoreCase))
                     || m.ReleaseYear.ToString().Contains(q)
                ).ToList();
            }

            return PartialView("_Search", movies);
        }

        // GET: Movies/Details/5
        [AllowAnonymous]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var movie = await _context.Movie
                .Include(m => m.User)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (movie == null) return NotFound();

            return View(movie);
        }

        // GET: Movies/Create
        public IActionResult Create() => View();

        // POST: Movies/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Title,Director,ReleaseYear,Description")] Movie movie, IFormFile? imageFile)
        {
            ModelState.Remove(nameof(Movie.User));
            ModelState.Remove(nameof(Movie.coverImageUrl));
            ModelState.Remove($"movie.{nameof(Movie.User)}");
            ModelState.Remove($"movie.{nameof(Movie.coverImageUrl)}");

            if (!ModelState.IsValid) return View(movie);

            movie.UserId = GetCurrentUserId();

            if (imageFile != null && imageFile.Length > 0)
            {
                var validation = ValidateImageFile(imageFile);
                if (validation != null)
                {
                    ModelState.AddModelError("imageFile", validation);
                    return View(movie);
                }

                try
                {
                    movie.coverImageUrl = await SaveImageFileAsync(imageFile);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed saving image");
                    ModelState.AddModelError(string.Empty, "Failed to save image");
                    return View(movie);
                }
            }

            if (string.IsNullOrEmpty(movie.coverImageUrl))
            {
                movie.coverImageUrl = PlaceholderPath;
            }

            _context.Add(movie);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: Movies/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var movie = await _context.Movie.FindAsync(id);
            if (movie == null) return NotFound();
            if (movie.UserId != GetCurrentUserId()) return RedirectToAction("AccessDenied", "Home");

            return View(movie);
        }

        // POST: Movies/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Director,ReleaseYear,Description")] Movie movie, IFormFile? imageFile)
        {
            ModelState.Remove(nameof(Movie.User));
            ModelState.Remove(nameof(Movie.coverImageUrl));
            ModelState.Remove($"movie.{nameof(Movie.User)}");
            ModelState.Remove($"movie.{nameof(Movie.coverImageUrl)}");

            if (id != movie.Id) return NotFound();

            var existing = await _context.Movie.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
            if (existing == null) return NotFound();
            if (existing.UserId != GetCurrentUserId()) return RedirectToAction("AccessDenied", "Home");

            if (!ModelState.IsValid) return View(movie);

            if (imageFile != null && imageFile.Length > 0)
            {
                var validation = ValidateImageFile(imageFile);
                if (validation != null)
                {
                    ModelState.AddModelError("imageFile", validation);
                    return View(movie);
                }

                try
                {
                    var newUrl = await SaveImageFileAsync(imageFile);
                    DeleteLocalImageIfExists(existing.coverImageUrl);
                    movie.coverImageUrl = newUrl;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed saving new image");
                    ModelState.AddModelError(string.Empty, "Failed to save image");
                    return View(movie);
                }
            }
            else
            {
                movie.coverImageUrl = existing.coverImageUrl;
            }

            if (string.IsNullOrEmpty(movie.coverImageUrl))
            {
                movie.coverImageUrl = PlaceholderPath;
            }

            movie.UserId = existing.UserId;

            try
            {
                _context.Update(movie);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!MovieExists(movie.Id)) return NotFound();
                throw;
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Movies/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var movie = await _context.Movie.FirstOrDefaultAsync(m => m.Id == id);
            if (movie == null) return NotFound();
            if (movie.UserId != GetCurrentUserId()) return RedirectToAction("AccessDenied", "Home");

            return View(movie);
        }

        // POST: Movies/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var movie = await _context.Movie.FindAsync(id);
            if (movie == null) return NotFound();

            var currentUserId = GetCurrentUserId();
            _logger.LogInformation("DeleteConfirmed: MovieId={MovieId} OwnerId={OwnerId} CurrentUserId={CurrentUserId}", id, movie.UserId, currentUserId);

            if (movie.UserId != currentUserId) return RedirectToAction("AccessDenied", "Home");

            DeleteLocalImageIfExists(movie.coverImageUrl);

            _context.Movie.Remove(movie);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private int GetCurrentUserId()
        {
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(idClaim) && int.TryParse(idClaim, out var parsedId))
            {
                return parsedId;
            }

            var username = User.Identity?.Name;
            if (!string.IsNullOrEmpty(username))
            {
                var user = _context.User.FirstOrDefault(u => u.Username == username);
                if (user != null) return user.Id;
            }

            return 0;
        }

        private bool MovieExists(int id) => _context.Movie.Any(e => e.Id == id);

        private async Task<string> SaveImageFileAsync(IFormFile file)
        {
            var uploadsFolder = Path.Combine(_env.WebRootPath ?? "wwwroot", "images", "movies");
            if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

            var ext = Path.GetExtension(file.FileName);
            var fileName = $"{Guid.NewGuid():N}{ext}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            await using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);

            return $"/images/movies/{fileName}";
        }

        private void DeleteLocalImageIfExists(string? coverImageUrl)
        {
            if (string.IsNullOrEmpty(coverImageUrl)) return;
            if (!coverImageUrl.StartsWith("/images/movies/", StringComparison.OrdinalIgnoreCase)) return;

            var fileName = Path.GetFileName(coverImageUrl);
            if (string.Equals(fileName, "Placeholder.png", StringComparison.OrdinalIgnoreCase)) return;

            var filePath = Path.Combine(_env.WebRootPath ?? "wwwroot", "images", "movies", fileName);
            if (System.IO.File.Exists(filePath))
            {
                try { System.IO.File.Delete(filePath); }
                catch (Exception ex) { _logger.LogWarning(ex, "Failed deleting local image"); }
            }
        }

        private string? ValidateImageFile(IFormFile file)
        {
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".gif" };
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowed.Contains(ext)) return "Allowed image formats: .jpg, .jpeg, .png, .gif";
            const long maxBytes = 2 * 1024 * 1024;
            if (file.Length > maxBytes) return "Image size must be 2 MB or less";
            return null;
        }
    }
}
