namespace RecipeBox.Models
{
    public class Vote
    {
        public string UserId { get; set; } = string.Empty;

        public int RecipeId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public virtual ApplicationUser? User { get; set; }

        public virtual Recipe? Recipe { get; set; }
    }
}