using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SkillPledge.Data;
using SkillPledge.Models;
using SkillPledge.ViewModels;

namespace SkillPledge.Controllers;

public class ProjectsController(
    ApplicationDbContext db,
    UserManager<IdentityUser> userManager) : Controller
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

    [Authorize]
    public async Task<IActionResult> Create()
    {
        var model = new ProjectFormViewModel
        {
            AvailableSkills = await GetAvailableSkillsAsync()
        };

        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProjectFormViewModel model)
    {
        if (model.Deadline.HasValue && model.Deadline.Value.Date <= DateTime.Today)
        {
            ModelState.AddModelError(nameof(model.Deadline), "The deadline must be in the future");
        }

        var skillIds = model.SelectedSkillIds.Distinct().ToList();
        if (skillIds.Count == 0)
        {
            ModelState.AddModelError(nameof(model.SelectedSkillIds), "Choose at least one skill");
        }

        var skills = await db.Skills
            .Where(skill => skillIds.Contains(skill.Id))
            .ToListAsync();

        if (skills.Count != skillIds.Count)
        {
            ModelState.AddModelError(nameof(model.SelectedSkillIds), "Choose at least one skill");
        }

        if (!ModelState.IsValid)
        {
            model.AvailableSkills = await GetAvailableSkillsAsync();
            return View(model);
        }

        var ownerId = userManager.GetUserId(User);
        if (ownerId is null)
        {
            return Challenge();
        }

        var project = new Project
        {
            Title = model.Title,
            Description = model.Description,
            Deadline = model.Deadline!.Value.Date,
            Status = ProjectStatus.Open,
            OwnerId = ownerId,
            SkillsNeeded = skills
        };

        db.Projects.Add(project);
        await db.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id = project.Id });
    }

    [Authorize]
    public async Task<IActionResult> Edit(int id)
    {
        var project = await db.Projects
            .Include(item => item.SkillsNeeded)
            .SingleOrDefaultAsync(item => item.Id == id);

        if (project is null)
        {
            return NotFound();
        }

        if (!IsOwner(project))
        {
            return Forbid();
        }

        ViewData["ShowStatus"] = true;
        var model = new ProjectFormViewModel
        {
            Id = project.Id,
            Title = project.Title,
            Description = project.Description,
            Deadline = project.Deadline,
            Status = project.Status,
            SelectedSkillIds = project.SkillsNeeded.Select(skill => skill.Id).ToList(),
            AvailableSkills = await GetAvailableSkillsAsync()
        };

        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProjectFormViewModel model)
    {
        var project = await db.Projects
            .Include(item => item.SkillsNeeded)
            .SingleOrDefaultAsync(item => item.Id == id);

        if (project is null)
        {
            return NotFound();
        }

        if (!IsOwner(project))
        {
            return Forbid();
        }

        if (model.Deadline.HasValue
            && model.Deadline.Value.Date <= DateTime.Today
            && project.Deadline?.Date != model.Deadline.Value.Date)
        {
            ModelState.AddModelError(nameof(model.Deadline), "A changed deadline must be in the future");
        }

        if (!Enum.IsDefined(model.Status))
        {
            ModelState.AddModelError(nameof(model.Status), "Choose a valid status");
        }

        var skillIds = model.SelectedSkillIds.Distinct().ToList();
        if (skillIds.Count == 0)
        {
            ModelState.AddModelError(nameof(model.SelectedSkillIds), "Choose at least one skill");
        }

        var skills = await db.Skills
            .Where(skill => skillIds.Contains(skill.Id))
            .ToListAsync();

        if (skills.Count != skillIds.Count)
        {
            ModelState.AddModelError(nameof(model.SelectedSkillIds), "Choose at least one skill");
        }

        if (!ModelState.IsValid)
        {
            ViewData["ShowStatus"] = true;
            model.AvailableSkills = await GetAvailableSkillsAsync();
            return View(model);
        }

        project.Title = model.Title;
        project.Description = model.Description;
        project.Deadline = model.Deadline!.Value.Date;
        project.Status = model.Status;
        project.SkillsNeeded.Clear();
        project.SkillsNeeded.AddRange(skills);

        await db.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id = project.Id });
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

        if (project is null)
        {
            return NotFound();
        }

        ViewData["IsOwner"] = IsOwner(project);
        return View(project);
    }

    [Authorize]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var project = await db.Projects
            .AsNoTracking()
            .Include(item => item.Pledges)
            .SingleOrDefaultAsync(item => item.Id == id);

        if (project is null)
        {
            return NotFound();
        }

        if (!IsOwner(project))
        {
            return Forbid();
        }

        return View(project);
    }

    [Authorize]
    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        if (id is null)
        {
            return NotFound();
        }

        var project = await db.Projects
            .SingleOrDefaultAsync(item => item.Id == id);

        if (project is null)
        {
            return NotFound();
        }

        if (!IsOwner(project))
        {
            return Forbid();
        }

        db.Projects.Remove(project);
        await db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    private bool IsOwner(Project project) => project.OwnerId == userManager.GetUserId(User);

    private async Task<List<SelectListItem>> GetAvailableSkillsAsync()
    {
        return await db.Skills
            .AsNoTracking()
            .OrderBy(skill => skill.Name)
            .Select(skill => new SelectListItem
            {
                Value = skill.Id.ToString(),
                Text = skill.Name
            })
            .ToListAsync();
    }
}
