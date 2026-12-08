using System.ComponentModel.DataAnnotations;

namespace SkillPledge.Models;

public class Skill
{
    public int Id { get; set; }

    [Required]
    [StringLength(60)]
    public string Name { get; set; } = string.Empty;

    public List<Project> Projects { get; set; } = [];
}
