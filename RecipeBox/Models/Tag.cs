using System.ComponentModel.DataAnnotations;

namespace RecipeBox.Models
{
    public class Tag
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Numele tag-ului este obligatoriu.")]
        [StringLength(50, ErrorMessage = "Tag-ul poate avea maxim 50 de caractere.")]
        [Display(Name = "Tag")]
        public string Name { get; set; } = string.Empty;

        public virtual ICollection<RecipeTag> RecipeTags { get; set; } = [];
    }
}