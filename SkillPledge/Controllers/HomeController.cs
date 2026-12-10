using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillPledge.Data;
using SkillPledge.Models;
using SkillPledge.ViewModels;
using System.Diagnostics;

namespace SkillPledge.Controllers
{
    public class HomeController(ApplicationDbContext db) : Controller
    {
        public async Task<IActionResult> Index()
        {
            var model = new HomeViewModel
            {
                OpenProjectCount = await db.Projects
                    .AsNoTracking()
                    .CountAsync(project => project.Status == ProjectStatus.Open),
                PledgeCount = await db.Pledges
                    .AsNoTracking()
                    .CountAsync(),
                PledgedHours = await db.Pledges
                    .AsNoTracking()
                    .Select(pledge => (int?)pledge.Hours)
                    .SumAsync() ?? 0,
                SkillsCoveredCount = await db.Pledges
                    .AsNoTracking()
                    .Where(pledge => pledge.Project.SkillsNeeded
                        .Any(skill => skill.Id == pledge.SkillId))
                    .Select(pledge => new { pledge.ProjectId, pledge.SkillId })
                    .Distinct()
                    .CountAsync(),
                NewestOpenProjects = await db.Projects
                    .AsNoTracking()
                    .Where(project => project.Status == ProjectStatus.Open)
                    .OrderByDescending(project => project.CreatedAt)
                    .Take(3)
                    .Select(project => new HomeProjectViewModel
                    {
                        Id = project.Id,
                        Title = project.Title,
                        Description = project.Description,
                        Status = project.Status,
                        PledgeCount = project.Pledges.Count
                    })
                    .ToListAsync()
            };

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
