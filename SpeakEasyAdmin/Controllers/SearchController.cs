using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SpeakEasyAdmin.Data;
using SpeakEasyAdmin.Infrastructure;
using SpeakEasyAdmin.Models;
using SpeakEasyAdmin.Services;

namespace SpeakEasyAdmin.Controllers;

/// <summary>Top-bar search across therapists, parents and children.</summary>
public class SearchController : AdminControllerBase
{
    public SearchController(AppDbContext db, AuditService audit) : base(db, audit) { }

    public async Task<IActionResult> Index(string? q)
    {
        var vm = new SearchViewModel { Q = q?.Trim() ?? "" };
        if (vm.Q.Length >= 2)
        {
            var term = $"%{vm.Q}%";
            vm.Therapists = await Db.Therapists.AsNoTracking()
                .Where(t => EF.Functions.ILike(t.FullName, term) || EF.Functions.ILike(t.Email, term) || EF.Functions.ILike(t.DoctorCode, term)
                            || (t.Phone != null && EF.Functions.ILike(t.Phone, term)))
                .OrderBy(t => t.FullName).Take(10).ToListAsync();
            vm.Parents = await Db.Parents.AsNoTracking()
                .Where(p => EF.Functions.ILike(p.FullName, term) || EF.Functions.ILike(p.Email, term) || (p.Phone != null && EF.Functions.ILike(p.Phone, term)))
                .OrderBy(p => p.FullName).Take(10).ToListAsync();
            vm.Children = await Db.Children.AsNoTracking().Include(c => c.Parent)
                .Where(c => EF.Functions.ILike(c.Name, term))
                .OrderBy(c => c.Name).Take(10).ToListAsync();
        }
        return View(vm);
    }
}

public class SearchViewModel
{
    public string Q { get; set; } = "";
    public List<Therapist> Therapists { get; set; } = new();
    public List<Parent> Parents { get; set; } = new();
    public List<Child> Children { get; set; } = new();
    public int Total => Therapists.Count + Parents.Count + Children.Count;
}
