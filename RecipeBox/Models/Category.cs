using System.ComponentModel.DataAnnotations;

namespace RecipeBox.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Numele categoriei este obligatoriu.")]
        [StringLength(100)]
        [Display(Name = "Categorie")]
        public string Name { get; set; } = string.Empty;

        public virtual ICollection<Recipe> Recipes { get; set; } = [];
    }
}
