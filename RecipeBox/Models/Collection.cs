using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore; // pentru [DeleteBehavior]

namespace RecipeBox.Models
{
    public class Collection
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Numele colecției este obligatoriu.")]
        [StringLength(100, ErrorMessage = "Numele poate avea maxim 100 de caractere.")]
        [Display(Name = "Nume")]
        public string Name { get; set; } = string.Empty;

        // O colecție este privată până când autorul o face publică
        [Display(Name = "Colecție publică")]
        public bool IsPublic { get; set; } = false;

        // Autorul colecției; se setează în controller din contul autentificat, niciodată din formular
        public string? UserId { get; set; }

        // La ștergerea contului se șterg și colecțiile lui (implicit, un UserId nullable ar bloca ștergerea contului)
        [DeleteBehavior(DeleteBehavior.Cascade)]
        public virtual ApplicationUser? User { get; set; }

        // Relația many-to-many cu Recipe (tabelul asociativ CollectionRecipe)
        public virtual ICollection<CollectionRecipe> CollectionRecipes { get; set; }
            = new List<CollectionRecipe>();
    }
}
