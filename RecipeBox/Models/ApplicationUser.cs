using Microsoft.AspNetCore.Identity;

namespace RecipeBox.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FirstName { get; set; } = string.Empty;

        public string LastName { get; set; } = string.Empty;

        public string? ProfileImageUrl { get; set; }

        public string? About { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Un utilizator poate publica mai multe retete
        public virtual ICollection<Recipe> Recipes { get; set; }
            = new List<Recipe>();

        // Un utilizator poate posta mai multe comentarii
        public virtual ICollection<Comment> Comments { get; set; }
            = new List<Comment>();

        // Un utilizator poate vota mai multe retete
        public virtual ICollection<Vote> Votes { get; set; }
            = new List<Vote>();
    }
}