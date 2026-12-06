using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RecipeBox.Data;

namespace RecipeBox.Models
{
    public static class SeedData
    {
        public static void Initialize(IServiceProvider serviceProvider)
        {
            using (var context = new ApplicationDbContext(
                serviceProvider.GetRequiredService
                <DbContextOptions<ApplicationDbContext>>()))
            {
                if (context.Roles.Any())
                {
                    return;
                }

                var configuration = serviceProvider
                    .GetRequiredService<IConfiguration>();

                string password = configuration["Seed:Password"]
                    ?? throw new Exception("Parola pentru SeedData lipsește.");

                context.Roles.AddRange(
                    new IdentityRole
                    {
                        Id = "2c5e174e-3b0e-446f-86af-483d56fd7210",
                        Name = "Admin",
                        NormalizedName = "ADMIN"
                    },

                    new IdentityRole
                    {
                        Id = "2c5e174e-3b0e-446f-86af-483d56fd7211",
                        Name = "User",
                        NormalizedName = "USER"
                    }
                );

                var hasher = new PasswordHasher<ApplicationUser>();

                context.Users.AddRange(
                    new ApplicationUser
                    {
                        Id = "8e445865-a24d-4543-a6c6-9443d048cdb0",
                        UserName = "admin@recipebox.test",
                        Email = "admin@recipebox.test",
                        NormalizedEmail = "ADMIN@RECIPEBOX.TEST",
                        NormalizedUserName = "ADMIN@RECIPEBOX.TEST",
                        EmailConfirmed = true,
                        FirstName = "RecipeBox",
                        LastName = "Admin",
                        PasswordHash = hasher.HashPassword(null!, password)
                    },

                    new ApplicationUser
                    {
                        Id = "8e445865-a24d-4543-a6c6-9443d048cdb1",
                        UserName = "user1@recipebox.test",
                        Email = "user1@recipebox.test",
                        NormalizedEmail = "USER1@RECIPEBOX.TEST",
                        NormalizedUserName = "USER1@RECIPEBOX.TEST",
                        EmailConfirmed = true,
                        FirstName = "Andrei",
                        LastName = "Popescu",
                        PasswordHash = hasher.HashPassword(null!, password)
                    },

                    new ApplicationUser
                    {
                        Id = "8e445865-a24d-4543-a6c6-9443d048cdb2",
                        UserName = "user2@recipebox.test",
                        Email = "user2@recipebox.test",
                        NormalizedEmail = "USER2@RECIPEBOX.TEST",
                        NormalizedUserName = "USER2@RECIPEBOX.TEST",
                        EmailConfirmed = true,
                        FirstName = "Maria",
                        LastName = "Ionescu",
                        PasswordHash = hasher.HashPassword(null!, password)
                    }
                );

                context.UserRoles.AddRange(
                    new IdentityUserRole<string>
                    {
                        RoleId = "2c5e174e-3b0e-446f-86af-483d56fd7210",
                        UserId = "8e445865-a24d-4543-a6c6-9443d048cdb0"
                    },

                    new IdentityUserRole<string>
                    {
                        RoleId = "2c5e174e-3b0e-446f-86af-483d56fd7211",
                        UserId = "8e445865-a24d-4543-a6c6-9443d048cdb1"
                    },

                    new IdentityUserRole<string>
                    {
                        RoleId = "2c5e174e-3b0e-446f-86af-483d56fd7211",
                        UserId = "8e445865-a24d-4543-a6c6-9443d048cdb2"
                    }
                );

                context.SaveChanges();
            }
        }
    }
}