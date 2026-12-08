# SkillPledge – rules for Copilot

## The app

SkillPledge is a crowdfunding app where students back projects with knowledge and time
instead of money. A pledge = one skill + a number of hours offered to a project.
Built in an Erasmus+ BIP by an international student team.

## Tech stack

- ASP.NET Core MVC, .NET 10, C#, Razor views, Bootstrap 5 (already in wwwroot/lib)
- Entity Framework Core with SQL Server: LocalDB on Windows, SQL Server in Docker on a Mac
- ASP.NET Core Identity (IdentityUser), no e-mail confirmation
- Models: Project, Skill, Pledge (many-to-many Project–Skill through the table ProjectSkills)
- Data/ApplicationDbContext.cs, Data/DbSeeder.cs (demo data, runs only in Development)

## Rules

- Work only on the user story of this session. Do not change files the story does not need.
- Before changing code, show a short plan (files and steps) and wait for my OK.
- Keep the existing style: primary constructors in controllers, async EF Core calls,
  AsNoTracking for read-only queries, Bootstrap classes in views, short comments in English.
- Forms use view models in the folder ViewModels – never bind an entity directly (overposting).
- POST actions use [ValidateAntiForgeryToken]. Pages that change data use [Authorize].
- Only the owner of a project may edit or delete it: check OwnerId in the action and return Forbid().
- Change the database model only when the story says so. Then create ONE migration with a clear
  name in Data/Migrations and tell me the command to apply it. Never edit old migrations.
- Never write passwords or real connection strings into any file. Mac connection strings go into
  .NET user secrets.
- All texts in the app and in the code are in English.
- After the changes: run dotnet build and fix all errors, then tell me how to test every
  acceptance criterion in the browser, and suggest a commit message. If the session was started
  from an issue, end the commit message with "Fixes #<issue number>".

Do not change any other file. Show me the file when you are done.
