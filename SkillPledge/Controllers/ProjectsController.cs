using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillPledge.Data;

namespace SkillPledge.Controllers;

public class ProjectsController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var projects = await db.Projects
            .AsNoTracking()
            .Include(project => project.SkillsNeeded)
            .Include(project => project.Pledges)
            .OrderByDescending(project => project.CreatedAt)
            .ToListAsync();

        return View(projects);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var project = await db.Projects
            .AsNoTracking()
            .Include(item => item.Owner)
            .Include(item => item.SkillsNeeded)
            .Include(item => item.Pledges)
                .ThenInclude(pledge => pledge.User)
            .Include(item => item.Pledges)
                .ThenInclude(pledge => pledge.Skill)
            .SingleOrDefaultAsync(item => item.Id == id);

        return project is null ? NotFound() : View(project);
    }
}
