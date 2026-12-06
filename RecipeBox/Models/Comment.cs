using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace RecipeBox.Models
{
    public class Comment
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Nu poți trimite un comentariu gol!")]
        [StringLength(500, ErrorMessage = "Comentariul poate avea maxim 500 de caractere")]
        public string Content { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;


        public int RecipeId { get; set; }
        public virtual Recipe? Recipe { get; set; }


        public string? UserId { get; set; }
        public virtual IdentityUser? User { get; set; }
    }
}
