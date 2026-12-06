using System.ComponentModel.DataAnnotations;

namespace RecipeBox.Models
{
    public class Ingredient
    {
        public int Id { get; set; }

        // Ex: "200 g făină", "2 ouă"
        [Required(ErrorMessage = "Ingredientul nu poate fi gol.")]
        [StringLength(200)]
        [Display(Name = "Ingredient")]
        public string Description { get; set; } = string.Empty;

        public int RecipeId { get; set; }
        public virtual Recipe? Recipe { get; set; }
    }
}
