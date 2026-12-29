using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecipeBox.Data;
using RecipeBox.Models;
using RecipeBox.Services;

namespace RecipeBox.Controllers
{
    public class ProfilesController : Controller
    {
        private readonly ApplicationDbContext db;

        // IWebHostEnvironment oferă calea folderului wwwroot, unde se salvează imaginea de profil
        private readonly IWebHostEnvironment _env;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProfilesController(ApplicationDbContext context, IWebHostEnvironment env, UserManager<ApplicationUser> userManager)
        {
            db = context;
            _env = env;
            _userManager = userManager;
        }

        // Profilul utilizatorului autentificat: /Profiles
        // Un vizitator este trimis la Login, apoi înapoi aici
        [Authorize]
        public IActionResult Index()
        {
            return RedirectToAction("Show", new { id = _userManager.GetUserId(User) });
        }

        // Datele unui utilizator; pagina este publică
        public async Task<IActionResult> Show(string? id)
        {
            ApplicationUser? user = await db.Users.FindAsync(id);
            if (user is null)
            {
                return NotFound();
            }

            ViewBag.IsOwner = IsOwner(user);

            // Mesajul trimis prin TempData din Edit
            if (TempData.ContainsKey("message"))
            {
                ViewBag.Message = TempData["message"];
                ViewBag.Alert = TempData["messageType"];
            }

            return View(user);
        }

        // Rețetele publicate de un utilizator, cele mai recente primele; pagina este publică
        public async Task<IActionResult> Recipes(string? id)
        {
            ApplicationUser? user = await db.Users.FindAsync(id);
            if (user is null)
            {
                return NotFound();
            }

            ViewBag.IsOwner = IsOwner(user);
            ViewBag.Recipes = await db.Recipes
                                      .Include(r => r.Category)
                                      .Include(r => r.User)
                                      .Include(r => r.Votes)
                                      .Where(r => r.UserId == id)
                                      .OrderByDescending(r => r.CreatedAt)
                                      .ThenByDescending(r => r.Id)
                                      .ToListAsync();

            return View(user);
        }

        // Formularul de editare, completat cu datele existente
        // Acțiunea nu primește un id: fiecare utilizator își poate edita doar propriul profil
        [Authorize]
        public async Task<IActionResult> Edit()
        {
            ApplicationUser? user = await db.Users.FindAsync(_userManager.GetUserId(User));
            if (user is null)
            {
                return NotFound();
            }

            ViewBag.IsOwner = true;
            return View(user);
        }

        // Bind: din formular se preiau doar aceste câmpuri; Email, UserName sau PasswordHash trimise în cerere sunt ignorate
        // Image este fișierul încărcat, iar RemoveImage este checkbox-ul „Șterge imaginea”
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> Edit([Bind("FirstName,LastName,About")] ApplicationUser requestUser,
            IFormFile? Image, bool RemoveImage)
        {
            ApplicationUser? user = await db.Users.FindAsync(_userManager.GetUserId(User));
            if (user is null)
            {
                return NotFound();
            }

            // Validările la nivel de Controller; formularul le verifică și el, dar cererea poate fi trimisă direct
            if (string.IsNullOrWhiteSpace(requestUser.FirstName))
            {
                ModelState.AddModelError("FirstName", "Prenumele este obligatoriu.");
            }
            else if (requestUser.FirstName.Length > 50)
            {
                ModelState.AddModelError("FirstName", "Prenumele poate avea maxim 50 de caractere.");
            }
            if (string.IsNullOrWhiteSpace(requestUser.LastName))
            {
                ModelState.AddModelError("LastName", "Numele este obligatoriu.");
            }
            else if (requestUser.LastName.Length > 50)
            {
                ModelState.AddModelError("LastName", "Numele poate avea maxim 50 de caractere.");
            }
            if (requestUser.About?.Length > 500)
            {
                ModelState.AddModelError("About", "Descrierea poate avea maxim 500 de caractere.");
            }

            string? imageError = ImageFiles.Validate(Image);
            if (imageError != null)
            {
                ModelState.AddModelError("Image", imageError);
            }

            if (ModelState.IsValid)
            {
                user.FirstName = requestUser.FirstName.Trim();
                user.LastName = requestUser.LastName.Trim();
                user.About = requestUser.About?.Trim();

                // Imagine nouă => o înlocuiește pe cea veche
                // Checkbox bifat fără imagine nouă => profilul rămâne fără imagine (Save întoarce null)
                string? oldImage = null;
                if (Image != null && Image.Length > 0 || RemoveImage)
                {
                    oldImage = user.ProfileImageUrl;
                    user.ProfileImageUrl = await ImageFiles.Save(Image, _env.WebRootPath, "images");
                }

                await db.SaveChangesAsync();

                // Fișierul vechi se șterge abia după salvare, ca să nu se piardă dacă salvarea eșuează
                ImageFiles.Delete(oldImage, _env.WebRootPath);

                TempData["message"] = "Profilul a fost modificat";
                TempData["messageType"] = "alert-success";
                return RedirectToAction("Show", new { id = user.Id });
            }

            // Formularul se afișează din nou: valorile scrise de utilizator sunt păstrate în ModelState,
            // iar din user se afișează username-ul și emailul
            ViewBag.IsOwner = true;
            return View(user);
        }

        // Profilul aparține utilizatorului autentificat
        private bool IsOwner(ApplicationUser user)
        {
            return user.Id == _userManager.GetUserId(User);
        }
    }
}
