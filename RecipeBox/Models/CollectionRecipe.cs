using Microsoft.EntityFrameworkCore; // pentru [PrimaryKey]

namespace RecipeBox.Models
{
    // Tabelul asociativ dintre Collection și Recipe
    // Cheia primară compusă: aceeași rețetă nu poate fi salvată de două ori în aceeași colecție
    [PrimaryKey(nameof(CollectionId), nameof(RecipeId))]
    public class CollectionRecipe
    {
        public int CollectionId { get; set; }

        public int RecipeId { get; set; }

        public virtual Collection? Collection { get; set; }

        public virtual Recipe? Recipe { get; set; }

        // Data și ora la care rețeta a fost adăugată în colecție
        public DateTime AddedDate { get; set; } = DateTime.Now;
    }
}
