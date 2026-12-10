using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SkillPledge.Models;

namespace SkillPledge.Data;

public static class DbSeeder
{
    private static readonly string[] SkillNames =
    [
        "Marketing",
        "Business plan",
        "Graphic design",
        "UX design",
        "Web development",
        "Mobile development",
        "Data analysis",
        "Financial planning",
        "Legal advice",
        "Social media",
        "Photography & video",
        "Copywriting"
    ];

    public static async Task InitializeAsync(
        ApplicationDbContext db,
        UserManager<IdentityUser> userManager)
    {
        await db.Database.MigrateAsync();

        var hasExistingData = await db.Skills.AnyAsync()
            || await db.Projects.AnyAsync()
            || await db.Pledges.AnyAsync()
            || await userManager.Users.AnyAsync();

        if (hasExistingData)
        {
            await CreateDemoUserAsync(userManager, "lea.martin@skillpledge.local");
            await CreateDemoUserAsync(userManager, "alex.rossi@skillpledge.local");
            return;
        }

        await using var transaction = await db.Database.BeginTransactionAsync();

        var skills = SkillNames.Select(name => new Skill { Name = name }).ToList();
        db.Skills.AddRange(skills);

        var projectOwner = await CreateDemoUserAsync(userManager, "lea.martin@skillpledge.local");
        var contributor = await CreateDemoUserAsync(userManager, "alex.rossi@skillpledge.local");

        var skillByName = skills.ToDictionary(skill => skill.Name);
        var now = DateTime.UtcNow;
        var projects = new List<Project>
        {
            new()
            {
                Title = "A greener campus garden",
                Description = "An environmental science student team is transforming an unused campus courtyard into a shared garden where students can grow food, learn about urban biodiversity, and host community workshops.",
                Deadline = now.Date.AddDays(75),
                Status = ProjectStatus.Open,
                CreatedAt = now.AddDays(-1),
                Owner = projectOwner,
                SkillsNeeded = [skillByName["Marketing"], skillByName["Business plan"], skillByName["Social media"]]
            },
            new()
            {
                Title = "Language exchange for everyone",
                Description = "Linguistics and intercultural communication students are building a welcoming weekly language exchange with conversation groups and accessible learning materials.",
                Deadline = now.Date.AddDays(45),
                Status = ProjectStatus.InProgress,
                CreatedAt = now.AddDays(-2),
                Owner = contributor,
                SkillsNeeded = [skillByName["Graphic design"], skillByName["Copywriting"], skillByName["Photography & video"]]
            },
            new()
            {
                Title = "Accessible campus map",
                Description = "Computer science students are creating a mobile-friendly map of accessible routes, entrances, lifts, and quiet spaces so every student can navigate campus with confidence.",
                Deadline = now.Date.AddDays(100),
                Status = ProjectStatus.Open,
                CreatedAt = now.AddDays(-3),
                Owner = projectOwner,
                SkillsNeeded = [skillByName["UX design"], skillByName["Web development"], skillByName["Mobile development"], skillByName["Data analysis"]]
            },
            new()
            {
                Title = "Student food co-op starter kit",
                Description = "Business and economics students are preparing a practical starter kit for a student-run food co-op, including a sustainable budget, supplier research, and clear guidance on operating responsibly.",
                Deadline = now.Date.AddDays(60),
                Status = ProjectStatus.Completed,
                CreatedAt = now.AddDays(-4),
                Owner = contributor,
                SkillsNeeded = [skillByName["Financial planning"], skillByName["Legal advice"], skillByName["Business plan"]]
            }
        };

        db.Projects.AddRange(projects);
        await db.SaveChangesAsync();

        db.Pledges.AddRange(
            new Pledge
            {
                ProjectId = projects[0].Id,
                UserId = contributor.Id,
                SkillId = skillByName["Social media"].Id,
                Hours = 8,
                Message = "I can help plan the launch and share regular updates with student groups.",
                CreatedAt = now.AddHours(-12)
            },
            new Pledge
            {
                ProjectId = projects[2].Id,
                UserId = projectOwner.Id,
                SkillId = skillByName["Copywriting"].Id,
                Hours = 6,
                Message = "Happy to write concise descriptions for the map locations and accessibility details.",
                CreatedAt = now.AddHours(-8)
            });

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static async Task<IdentityUser> CreateDemoUserAsync(
        UserManager<IdentityUser> userManager,
        string email)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new IdentityUser
            {
                UserName = email,
                Email = email
            };

            var createResult = await userManager.CreateAsync(user, "Demo!2026");
            if (!createResult.Succeeded)
            {
                ThrowIdentityErrors(email, createResult);
            }

            return user;
        }

        if (!await userManager.HasPasswordAsync(user))
        {
            var addPasswordResult = await userManager.AddPasswordAsync(user, "Demo!2026");
            if (!addPasswordResult.Succeeded)
            {
                ThrowIdentityErrors(email, addPasswordResult);
            }
        }

        return user;
    }

    private static void ThrowIdentityErrors(string email, IdentityResult result)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(error => $"{error.Code}: {error.Description}"));
            throw new InvalidOperationException($"Could not create demo user '{email}': {errors}");
        }
    }
}
