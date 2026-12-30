using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace RecipeBox.Models
{
    public class Recipe
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Titlul este obligatoriu.")]
        [StringLength(200, ErrorMessage = "Titlul poate avea maxim 200 de caractere.")]
        [Display(Name = "Titlu")]
        public string Title { get; set; } = string.Empty;

        // Conținutul media de tip text
        [Required(ErrorMessage = "Descrierea este obligatorie.")]
        [Display(Name = "Mod de preparare")]
        public string Description { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Timpul de preparare trebuie să fie un număr întreg pozitiv.")]
        [Display(Name = "Timp de preparare (minute)")]
        public int PrepTimeMinutes { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Numărul de porții trebuie să fie un număr întreg pozitiv.")]
        [Display(Name = "Porții")]
        public int Servings { get; set; }

        // Calea în wwwroot a imaginii încărcate, ex: /uploads/images/abc.jpg
        [Display(Name = "Imagine")]
        public string? ImageUrl { get; set; }

        // Calea în wwwroot a videoclipului încărcat
        [Display(Name = "Videoclip încărcat")]
        public string? VideoUploadUrl { get; set; }

        // Link YouTube/Vimeo, salvat deja în format embed
        [Url(ErrorMessage = "Link-ul video nu este valid.")]
        [Display(Name = "Videoclip integrat (link YouTube sau Vimeo)")]
        public string? VideoEmbedUrl { get; set; }

        [Display(Name = "Adăugată la")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Nullable ca dropdown-ul gol să pice validarea [Required]
        [Required(ErrorMessage = "Categoria este obligatorie.")]
        [Display(Name = "Categorie")]
        public int? CategoryId { get; set; }
        public virtual Category? Category { get; set; }

        // Autorul rețetei; se setează în controller din contul autentificat, niciodată din formular
        public string? UserId { get; set; }
        public virtual ApplicationUser? User { get; set; }

        public virtual List<Ingredient> Ingredients { get; set; } = [];

        public virtual ICollection<Comment> Comments { get; set; } = [];

        // Un utilizator poate vota mai multe retete
        public virtual ICollection<Vote> Votes { get; set; }
            = new List<Vote>();

        // O rețetă poate avea mai multe tag-uri
        public virtual ICollection<RecipeTag> RecipeTags { get; set; } = [];

        // Doar pentru formular (nu e coloană în DB): un ingredient pe rând; controller-ul îl transformă în Ingredients
        [NotMapped]
        [Required(ErrorMessage = "Lista de ingrediente este obligatorie.")]
        [Display(Name = "Ingrediente (câte unul pe rând)")]
        public string IngredientsText { get; set; } = string.Empty;

        // Tag-urile introduse sau acceptate în formular
        [NotMapped]
        [StringLength(500, ErrorMessage = "Lista de tag-uri poate avea maxim 500 de caractere.")]
        [Display(Name = "Tag-uri")]
        public string? TagsText { get; set; }

        // Lista categoriilor pentru dropdown-ul din formular (nu e coloană în DB)
        [NotMapped]
        public IEnumerable<SelectListItem> Categ { get; set; } = Enumerable.Empty<SelectListItem>();
    }
}
