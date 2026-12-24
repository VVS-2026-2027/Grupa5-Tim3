using gosarajevovol3.Data;
using gosarajevovol3.Models;
using gosarajevovol3.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace gosarajevovol3.Controllers;

public class ReviewController : Controller
{
    private readonly ApplicationDbContext _context;

    public ReviewController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Leave(int hospitalityId)
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToAction("Login", "Account");

        var user = await _context.RegisteredUsers
            .FirstOrDefaultAsync(u => u.Email == User.Identity.Name);
        if (user == null)
            return RedirectToAction("Login", "Account");

        var hospitality = await _context.Hospitality
            .FirstOrDefaultAsync(h => h.Id == hospitalityId);
        if (hospitality == null) return NotFound();

        var existing = await _context.Reviews
            .FirstOrDefaultAsync(r => r.HospitalityId == hospitalityId
                                   && r.RegisteredUserId == user.Id);

        var vm = new ReviewFormViewModel
        {
            ReviewId = existing?.Id,
            HospitalityId = hospitalityId,
            HospitalityName = hospitality.HospitalityName,
            Rating = existing?.Rating ?? 0,
            Comment = existing?.Comment ?? ""
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Leave(ReviewFormViewModel model)
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToAction("Login", "Account");

        var user = await _context.RegisteredUsers
            .FirstOrDefaultAsync(u => u.Email == User.Identity.Name);
        if (user == null)
            return RedirectToAction("Login", "Account");

        if (model.Rating < 1 || model.Rating > 5)
            ModelState.AddModelError(nameof(model.Rating), "Please select a rating (1-5 stars).");
        if (string.IsNullOrWhiteSpace(model.Comment))
            ModelState.AddModelError(nameof(model.Comment), "Please write a comment.");

        if (!ModelState.IsValid)
        {
            var h = await _context.Hospitality
                .FirstOrDefaultAsync(x => x.Id == model.HospitalityId);
            model.HospitalityName = h?.HospitalityName ?? "";
            return View(model);
        }

        if (model.ReviewId.HasValue)
        {
            var review = await _context.Reviews
                .FirstOrDefaultAsync(r => r.Id == model.ReviewId.Value
                                       && r.RegisteredUserId == user.Id);
            if (review == null) return NotFound();

            review.Rating = model.Rating;
            review.Comment = model.Comment;
            _context.Reviews.Update(review);
        }
        else
        {
            _context.Reviews.Add(new Review
            {
                Rating = model.Rating,
                Comment = model.Comment,
                CreatedAt = DateTime.UtcNow,
                RegisteredUserId = user.Id,
                HospitalityId = model.HospitalityId
            });
        }

        await _context.SaveChangesAsync();

        var ratings = await _context.Reviews
            .Where(r => r.HospitalityId == model.HospitalityId)
            .Select(r => r.Rating)
            .ToListAsync();

        int sum = 0;
        foreach (int rating in ratings)
        {
            sum += rating;
        }
        double average = (double)sum / ratings.Count;

        var routeValues = new RouteValueDictionary
        {
            ["id"] = model.HospitalityId,
            ["average"] = Math.Round(average, 1)
        };
        if (average >= 4.5)
        {
            routeValues["topRated"] = true;
        }

        return RedirectToAction("HospitalityDetails", "ThingsToDo", routeValues);
    }

    [NonAction]
    public async Task<IActionResult> Leave2(ReviewFormViewModel model)
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToAction("Login", "Account");

        // Tuning 1: ucitava se samo Id korisnika, bez pracenja cijelog entiteta
        var userId = await _context.RegisteredUsers
            .Where(u => u.Email == User.Identity.Name)
            .Select(u => (int?)u.Id)
            .FirstOrDefaultAsync();
        if (userId == null)
            return RedirectToAction("Login", "Account");

        if (model.Rating < 1 || model.Rating > 5)
            ModelState.AddModelError(nameof(model.Rating), "Please select a rating (1-5 stars).");
        if (string.IsNullOrWhiteSpace(model.Comment))
            ModelState.AddModelError(nameof(model.Comment), "Please write a comment.");

        if (!ModelState.IsValid)
        {
            var h = await _context.Hospitality
                .FirstOrDefaultAsync(x => x.Id == model.HospitalityId);
            model.HospitalityName = h?.HospitalityName ?? "";
            return View(model);
        }

        if (model.ReviewId.HasValue)
        {
            var review = await _context.Reviews
                .FirstOrDefaultAsync(r => r.Id == model.ReviewId.Value
                                       && r.RegisteredUserId == userId);
            if (review == null) return NotFound();

            review.Rating = model.Rating;
            review.Comment = model.Comment;
        }
        else
        {
            _context.Reviews.Add(new Review
            {
                Rating = model.Rating,
                Comment = model.Comment,
                CreatedAt = DateTime.UtcNow,
                RegisteredUserId = userId.Value,
                HospitalityId = model.HospitalityId
            });
        }

        await _context.SaveChangesAsync();

        var ratings = await _context.Reviews
            .Where(r => r.HospitalityId == model.HospitalityId)
            .Select(r => r.Rating)
            .ToListAsync();

        int sum = 0;
        foreach (int rating in ratings)
        {
            sum += rating;
        }
        double average = (double)sum / ratings.Count;

        var routeValues = new RouteValueDictionary
        {
            ["id"] = model.HospitalityId,
            ["average"] = Math.Round(average, 1)
        };
        if (average >= 4.5)
        {
            routeValues["topRated"] = true;
        }

        return RedirectToAction("HospitalityDetails", "ThingsToDo", routeValues);
    }

    [NonAction]
    public async Task<IActionResult> Leave3(ReviewFormViewModel model)
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToAction("Login", "Account");

        // Tuning 1: ucitava se samo Id korisnika, bez pracenja cijelog entiteta
        var userId = await _context.RegisteredUsers
            .Where(u => u.Email == User.Identity.Name)
            .Select(u => (int?)u.Id)
            .FirstOrDefaultAsync();
        if (userId == null)
            return RedirectToAction("Login", "Account");

        if (model.Rating < 1 || model.Rating > 5)
            ModelState.AddModelError(nameof(model.Rating), "Please select a rating (1-5 stars).");
        if (string.IsNullOrWhiteSpace(model.Comment))
            ModelState.AddModelError(nameof(model.Comment), "Please write a comment.");

        if (!ModelState.IsValid)
        {
            var h = await _context.Hospitality
                .FirstOrDefaultAsync(x => x.Id == model.HospitalityId);
            model.HospitalityName = h?.HospitalityName ?? "";
            return View(model);
        }

        if (model.ReviewId.HasValue)
        {
            var review = await _context.Reviews
                .FirstOrDefaultAsync(r => r.Id == model.ReviewId.Value
                                       && r.RegisteredUserId == userId);
            if (review == null) return NotFound();

            review.Rating = model.Rating;
            review.Comment = model.Comment;
        }
        else
        {
            _context.Reviews.Add(new Review
            {
                Rating = model.Rating,
                Comment = model.Comment,
                CreatedAt = DateTime.UtcNow,
                RegisteredUserId = userId.Value,
                HospitalityId = model.HospitalityId
            });
        }

        await _context.SaveChangesAsync();

        // Tuning 2: suma i broj ocjena racunaju se u upitu, bez liste i petlje
        var stats = await _context.Reviews
            .Where(r => r.HospitalityId == model.HospitalityId)
            .GroupBy(r => r.HospitalityId)
            .Select(g => new { Sum = g.Sum(r => r.Rating), Count = g.Count() })
            .FirstOrDefaultAsync();

        double average = stats == null ? double.NaN : (double)stats.Sum / stats.Count;

        var routeValues = new RouteValueDictionary
        {
            ["id"] = model.HospitalityId,
            ["average"] = Math.Round(average, 1)
        };
        if (average >= 4.5)
        {
            routeValues["topRated"] = true;
        }

        return RedirectToAction("HospitalityDetails", "ThingsToDo", routeValues);
    }

    [NonAction]
    public async Task<IActionResult> Leave4(ReviewFormViewModel model)
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToAction("Login", "Account");

        // Tuning 1: ucitava se samo Id korisnika, bez pracenja cijelog entiteta
        var userId = await _context.RegisteredUsers
            .Where(u => u.Email == User.Identity.Name)
            .Select(u => (int?)u.Id)
            .FirstOrDefaultAsync();
        if (userId == null)
            return RedirectToAction("Login", "Account");

        // Tuning 3: provjera opsega 1-5 jednim poredjenjem
        if ((uint)(model.Rating - 1) > 4)
            ModelState.AddModelError(nameof(model.Rating), "Please select a rating (1-5 stars).");
        if (string.IsNullOrWhiteSpace(model.Comment))
            ModelState.AddModelError(nameof(model.Comment), "Please write a comment.");

        if (!ModelState.IsValid)
        {
            var h = await _context.Hospitality
                .FirstOrDefaultAsync(x => x.Id == model.HospitalityId);
            model.HospitalityName = h?.HospitalityName ?? "";
            return View(model);
        }

        if (model.ReviewId.HasValue)
        {
            var review = await _context.Reviews
                .FirstOrDefaultAsync(r => r.Id == model.ReviewId.Value
                                       && r.RegisteredUserId == userId);
            if (review == null) return NotFound();

            review.Rating = model.Rating;
            review.Comment = model.Comment;
        }
        else
        {
            _context.Reviews.Add(new Review
            {
                Rating = model.Rating,
                Comment = model.Comment,
                CreatedAt = DateTime.UtcNow,
                RegisteredUserId = userId.Value,
                HospitalityId = model.HospitalityId
            });
        }

        await _context.SaveChangesAsync();

        // Tuning 2: suma i broj ocjena racunaju se u upitu, bez liste i petlje
        var stats = await _context.Reviews
            .Where(r => r.HospitalityId == model.HospitalityId)
            .GroupBy(r => r.HospitalityId)
            .Select(g => new { Sum = g.Sum(r => r.Rating), Count = g.Count() })
            .FirstOrDefaultAsync();

        double average = stats == null ? double.NaN : (double)stats.Sum / stats.Count;

        var routeValues = new RouteValueDictionary
        {
            ["id"] = model.HospitalityId,
            ["average"] = Math.Round(average, 1)
        };
        if (average >= 4.5)
        {
            routeValues["topRated"] = true;
        }

        return RedirectToAction("HospitalityDetails", "ThingsToDo", routeValues);
    }

    // POST: brisanje vlastite recenzije
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int hospitalityId = 0)
    {
        if (User.Identity?.IsAuthenticated != true)
            return RedirectToAction("Login", "Account");

        var user = await _context.RegisteredUsers
            .FirstOrDefaultAsync(u => u.Email == User.Identity.Name);
        if (user == null)
            return RedirectToAction("Login", "Account");

        var review = await _context.Reviews
            .FirstOrDefaultAsync(r => r.Id == id && r.RegisteredUserId == user.Id);
        if (review == null) return NotFound();

        _context.Reviews.Remove(review);
        await _context.SaveChangesAsync();

        // ako je brisano sa details stranice -> vrati tamo, inace na profil
        if (hospitalityId > 0)
            return RedirectToAction("HospitalityDetails", "ThingsToDo", new { id = hospitalityId });

        return RedirectToAction("Profile", "UserProfile");
    }
}