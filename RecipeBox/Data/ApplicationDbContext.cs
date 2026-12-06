using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RecipeBox.Models;
using System.Reflection.Emit;

namespace RecipeBox.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
    {
        public DbSet<Recipe> Recipes { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Ingredient> Ingredients { get; set; }
        public DbSet<Comment> Comments { get; set; }
        public DbSet<Vote> Votes { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // O categorie care are rețete nu poate fi ștearsă
            builder.Entity<Recipe>().HasOne(r => r.Category).WithMany(c => c.Recipes).OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Category>().HasIndex(c => c.Name).IsUnique();

            // Lista fixă de categorii din care se alege în formular
            builder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Mic dejun" },
                new Category { Id = 2, Name = "Aperitive" },
                new Category { Id = 3, Name = "Supe și ciorbe" },
                new Category { Id = 4, Name = "Fel principal" },
                new Category { Id = 5, Name = "Salate" },
                new Category { Id = 6, Name = "Desert" },
                new Category { Id = 7, Name = "Băuturi" });

            // Definirea cheii primare compuse
            builder.Entity<Vote>()
                .HasKey(v => new { v.UserId, v.RecipeId });

            // Relatia dintre Vote si ApplicationUser
            builder.Entity<Vote>()
                .HasOne(v => v.User)
                .WithMany(u => u.Votes)
                .HasForeignKey(v => v.UserId);

            // Relatia dintre Vote si Recipe
            builder.Entity<Vote>()
                .HasOne(v => v.Recipe)
                .WithMany(r => r.Votes)
                .HasForeignKey(v => v.RecipeId);
        }
    }
}
