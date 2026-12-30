using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RecipeBox.Data;
using RecipeBox.Models;
using RecipeBox.Services;

namespace RecipeBox.Controllers
{
    public class RecipesController : Controller
    {
        private readonly ApplicationDbContext db;

        // IWebHostEnvironment (injectat prin Dependency Injection) oferă calea folderului wwwroot: WebRootPath
        private readonly IWebHostEnvironment _env;

        // UserManager oferă id-ul utilizatorului autentificat: _userManager.GetUserId(User)
        private readonly UserManager<ApplicationUser> _userManager;

        // Serviciul AI pentru sugerarea tag-urilor și categoriilor
        private readonly IRecipeSuggestionService _recipeSuggestionService;

        public RecipesController(
            ApplicationDbContext context,
            IWebHostEnvironment env,
            UserManager<ApplicationUser> userManager,
            IRecipeSuggestionService recipeSuggestionService)
        {
            db = context;
            _env = env;
            _userManager = userManager;
            _recipeSuggestionService = recipeSuggestionService;
        }

        // Sugerează tag-uri și categorii folosind serviciul AI
        [HttpPost]
        [Authorize(Roles = "User,Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SuggestTags(
            [FromForm] string? title,
            [FromForm] string? ingredients)
        {
            if (string.IsNullOrWhiteSpace(title) ||
                string.IsNullOrWhiteSpace(ingredients))
            {
                return BadRequest(new
                {
                    message = "Completează titlul și lista de ingrediente."
                });
            }

            title = title.Trim();
            ingredients = ingredients.Trim();

            if (title.Length > 200 || ingredients.Length > 10000)
            {
                return BadRequest(new
                {
                    message = "Titlul sau lista de ingrediente este prea lungă."
                });
            }

            var categories = await db.Categories
                .AsNoTracking()
                .ToDictionaryAsync(c => c.Id, c => c.Name);

            var result = await _recipeSuggestionService.SuggestAsync(
                title,
                ingredients,
                categories);

            if (result == null)
            {
                return StatusCode(503, new
                {
                    message = "Sugestiile AI nu sunt disponibile momentan. Încearcă din nou mai târziu."
                });
            }

            return Json(result);
        }

        // Afișarea tuturor rețetelor, cele mai recente primele, împreună cu categoria fiecăreia
        public async Task<IActionResult> Index(
            string sort = "recent",
            int page = 1,
            int? categoryId = null)
        {
            int pageSize = 6;

            // Validarea criteriului de sortare
            if (sort != "popular")
            {
                sort = "recent";
            }

            // Construirea interogarii
            IQueryable<Recipe> recipes = db.Recipes
                                .Include(r => r.Category)
                                .Include(r => r.User)
                                .Include(r => r.Votes);

            // Preluarea textului cautat din URL
            var search = HttpContext.Request.Query["search"].ToString().Trim();

            // Motorul de cautare
            if (search != "")
            {
                // Cautare dupa titlu, descriere si categorie
                List<int> recipeIds = await db.Recipes
                    .Where(r => r.Title.Contains(search)
                             || r.Description.Contains(search)
                             || (r.Category != null &&
                                 r.Category.Name.Contains(search)))
                    .Select(r => r.Id)
                    .ToListAsync();

                // Cautare dupa ingrediente
                List<int> recipeIdsOfIngredients = await db.Ingredients
                    .Where(i => i.Description.Contains(search))
                    .Select(i => i.RecipeId)
                    .ToListAsync();

                // Reunirea rezultatelor fara duplicate
                List<int> mergedIds = recipeIds
                    .Union(recipeIdsOfIngredients)
                    .ToList();

                // Filtrarea retetelor dupa rezultatele cautarii
                recipes = recipes.Where(r => mergedIds.Contains(r.Id));
            }

            // Filtrarea dupa categoria selectata
            if (categoryId != null)
            {
                recipes = recipes.Where(r => r.CategoryId == categoryId);
            }

            // Calcularea numarului total de pagini
            int totalRecipes = await recipes.CountAsync();
            int totalPages = (int)Math.Ceiling((double)totalRecipes / pageSize);

            // Validarea numarului paginii
            if (page < 1 || totalPages == 0)
            {
                page = 1;
            }

            if (page > totalPages && totalPages > 0)
            {
                page = totalPages;
            }

            // Sortarea si paginarea retetelor
            if (sort == "popular")
            {
                ViewBag.Recipes = await recipes
                    .OrderByDescending(r => r.Votes.Count())
                    .ThenByDescending(r => r.CreatedAt)
                    .ThenByDescending(r => r.Id)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();
            }
            else
            {
                ViewBag.Recipes = await recipes
                    .OrderByDescending(r => r.CreatedAt)
                    .ThenByDescending(r => r.Id)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();
            }

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.CurrentSort = sort;
            ViewBag.CurrentUserId = _userManager.GetUserId(User);

            // Informatii necesare motorului de cautare
            ViewBag.SearchString = search;
            ViewBag.CurrentCategoryId = categoryId;
            ViewBag.Categories = await GetAllCategories();

            // Mesajul trimis prin TempData din New, Edit sau Delete
            if (TempData.ContainsKey("message"))
            {
                ViewBag.Message = TempData["message"];
                ViewBag.Alert = TempData["messageType"];
            }

            return View();
        }

        // Afișarea unei singure rețete, cu categoria și ingredientele ei
        public async Task<IActionResult> Show(int id)
        {
            Recipe? recipe = await db.Recipes
                                     .Include(r => r.Category)
                                     .Include(r => r.User)
                                     .Include(r => r.Votes)
                                     .Include(r => r.RecipeTags)
                                        .ThenInclude(rt => rt.Tag)
                                     .Include(r => r.Ingredients.OrderBy(i => i.Id))
                                     // comentariile rețetei, fiecare cu autorul lui
                                     .Include(r => r.Comments.OrderByDescending(c => c.CreatedAt))
                                         .ThenInclude(c => c.User)
                                     .FirstOrDefaultAsync(r => r.Id == id);
            if (recipe is null)
            {
                return NotFound();
            }

            // Butoanele Editează / Șterge apar doar pentru autor sau administrator
            ViewBag.CanEdit = CanEdit(recipe);
            ViewBag.CanDelete = CanDelete(recipe);

            // Pentru comentarii: Edit/Delete apar doar la comentariile utilizatorului curent
            ViewBag.CurrentUserId = _userManager.GetUserId(User);
            ViewBag.IsAdmin = User.IsInRole("Admin");

            // Mesajul trimis prin TempData (ex: încercare de editare fără drepturi)
            if (TempData.ContainsKey("message"))
            {
                ViewBag.Message = TempData["message"];
                ViewBag.Alert = TempData["messageType"];
            }

            return View(recipe);
        }

        // Formularul de adăugare; lista categoriilor se trimite prin proprietatea Categ
        // Doar utilizatorii autentificați pot adăuga rețete
        [Authorize(Roles = "User,Admin")]
        public async Task<IActionResult> New()
        {
            Recipe recipe = new Recipe();
            recipe.Categ = await GetAllCategories();
            return View(recipe);
        }

        // Adăugarea rețetei în baza de date
        // Image și Video sunt fișierele încărcate (input-urile name="Image" și name="Video" din formular)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(MaxVideoSize + MaxImageSize)]
        [Authorize(Roles = "User,Admin")]
        public async Task<IActionResult> New(
        [Bind("Title,Description,PrepTimeMinutes,Servings,CategoryId,VideoEmbedUrl,IngredientsText,TagsText")] Recipe recipe,
        IFormFile? Image, IFormFile? Video)
        {
            // Autorul se preia din contul autentificat, niciodată din formular:
            // orice valoare UserId trimisă în cerere este suprascrisă aici
            recipe.UserId = _userManager.GetUserId(User);

            // Căile fișierelor nu se preiau niciodată din formular, ci doar din fișierele încărcate
            recipe.ImageUrl = null;
            recipe.VideoUploadUrl = null;
            recipe.CreatedAt = DateTime.Now;

            recipe.Ingredients = ParseIngredients(recipe.IngredientsText);
            var tagNames = ParseTags(recipe.TagsText);

            ValidateFiles(Image, Video);
            ValidateEmbed(recipe.VideoEmbedUrl);

            await ValidateCategory(recipe.CategoryId);

            if (ModelState.IsValid)
            {
                await SyncRecipeTagsAsync(recipe, tagNames);

                recipe.ImageUrl = await SaveFile(Image, "images");
                recipe.VideoUploadUrl = await SaveFile(Video, "videos");
                recipe.VideoEmbedUrl = ToEmbedUrl(recipe.VideoEmbedUrl);

                db.Recipes.Add(recipe);
                await db.SaveChangesAsync();
                TempData["message"] = "Rețeta a fost adăugată";
                TempData["messageType"] = "alert-success";
                return RedirectToAction("Index");
            }
            else
            {
                // Formularul se afișează din nou, cu datele completate, cu mesajele de validare
                // și cu lista categoriilor (Categ nu se trimite prin formular)
                recipe.Categ = await GetAllCategories();
                return View(recipe);
            }
        }

        // GET: Recipes/Edit/5
        // Formularul de editare, completat cu datele existente
        [Authorize(Roles = "User,Admin")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var recipe = await db.Recipes
                     .Include(r => r.Ingredients.OrderBy(i => i.Id))
                     .Include(r => r.RecipeTags)
                         .ThenInclude(rt => rt.Tag)
                     .FirstOrDefaultAsync(r => r.Id == id);
            if (recipe == null)
            {
                return NotFound();
            }

            if (!CanEdit(recipe))
            {
                return Denied(recipe.Id);
            }

            // Ingredientele din baza de date devin din nou text, câte unul pe rând
            recipe.IngredientsText = string.Join("\n", recipe.Ingredients.Select(i => i.Description));
            // Tag-urile din baza de date devin text separat prin virgulă
            recipe.TagsText = string.Join(", ",
                recipe.RecipeTags
                    .Where(rt => rt.Tag != null)
                    .Select(rt => rt.Tag!.Name)
                    .OrderBy(name => name));
            recipe.Categ = await GetAllCategories();
            return View(recipe);
        }

        // POST: Recipes/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // ImageUrl, VideoUploadUrl și CreatedAt lipsesc intenționat din Bind: nu se pot modifica din formular
        // RemoveImage / RemoveVideo vin de la checkbox-urile "Șterge imaginea" / "Șterge videoclipul"
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(MaxVideoSize + MaxImageSize)]
        [Authorize(Roles = "User,Admin")]
        public async Task<IActionResult> Edit(int id,
            [Bind("Id,Title,Description,PrepTimeMinutes,Servings,CategoryId,VideoEmbedUrl,IngredientsText,TagsText")] Recipe recipe,
            IFormFile? Image, IFormFile? Video, bool RemoveImage, bool RemoveVideo)
        {
            if (id != recipe.Id)
            {
                return NotFound();
            }

            var recipeToUpdate = await db.Recipes
                             .Include(r => r.Ingredients)
                             .Include(r => r.RecipeTags)
                                 .ThenInclude(rt => rt.Tag)
                             .FirstOrDefaultAsync(r => r.Id == id);
            if (recipeToUpdate == null)
            {
                return NotFound();
            }

            // Verificarea se face și la POST: cererea poate fi trimisă direct, fără să treacă prin formular
            if (!CanEdit(recipeToUpdate))
            {
                return Denied(recipeToUpdate.Id);
            }

            var ingredients = ParseIngredients(recipe.IngredientsText);
            var tagNames = ParseTags(recipe.TagsText);
            ValidateFiles(Image, Video);
            ValidateEmbed(recipe.VideoEmbedUrl);

            await ValidateCategory(recipe.CategoryId);

            if (ModelState.IsValid)
            {
                // Spre deosebire de varianta generată (db.Update(recipe)), se copiază doar câmpurile editabile
                // peste rețeta din baza de date, ca să nu se piardă imaginea, videoclipul și data adăugării
                recipeToUpdate.Title = recipe.Title;
                recipeToUpdate.Description = recipe.Description;
                recipeToUpdate.PrepTimeMinutes = recipe.PrepTimeMinutes;
                recipeToUpdate.Servings = recipe.Servings;
                recipeToUpdate.CategoryId = recipe.CategoryId;
                recipeToUpdate.VideoEmbedUrl = ToEmbedUrl(recipe.VideoEmbedUrl);

                // Ingredientele vechi se înlocuiesc; EF le șterge pe cele scoase din listă
                recipeToUpdate.Ingredients.Clear();
                recipeToUpdate.Ingredients.AddRange(ingredients);

                // Actualizăm asocierile dintre rețetă și tag-uri
                await SyncRecipeTagsAsync(recipeToUpdate, tagNames);

                // Fișier nou => îl înlocuiește pe cel vechi
                // Checkbox bifat fără fișier nou => rețeta rămâne fără fișier (SaveFile întoarce null)
                var oldFiles = new List<string?>();
                if (Image != null && Image.Length > 0 || RemoveImage)
                {
                    oldFiles.Add(recipeToUpdate.ImageUrl);
                    recipeToUpdate.ImageUrl = await SaveFile(Image, "images");
                }
                if (Video != null && Video.Length > 0 || RemoveVideo)
                {
                    oldFiles.Add(recipeToUpdate.VideoUploadUrl);
                    recipeToUpdate.VideoUploadUrl = await SaveFile(Video, "videos");
                }

                try
                {
                    await db.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    // Rețeta a fost ștearsă de altcineva între timp
                    if (!RecipeExists(recipe.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }

                // Fișierele vechi se șterg abia după salvare, ca să nu se piardă dacă salvarea eșuează
                foreach (var file in oldFiles)
                {
                    DeleteFile(file);
                }

                TempData["message"] = "Rețeta a fost modificată";
                TempData["messageType"] = "alert-success";
                return RedirectToAction(nameof(Index));
            }

            // Formularul se afișează din nou, cu media existentă și cu lista categoriilor
            recipe.ImageUrl = recipeToUpdate.ImageUrl;
            recipe.VideoUploadUrl = recipeToUpdate.VideoUploadUrl;
            recipe.Categ = await GetAllCategories();
            return View(recipe);
        }

        // Doar autorul rețetei (sau un administrator) o poate edita sau șterge
        private bool CanEdit(Recipe recipe)
        {
            return recipe.UserId != null && recipe.UserId == _userManager.GetUserId(User);

        }

        private bool CanDelete(Recipe recipe)
        {
            return CanEdit(recipe) || User.IsInRole("Admin");
        }
        // Răspunsul pentru cine încearcă să modifice o rețetă care nu îi aparține
        private IActionResult Denied(int recipeId)
        {
            TempData["message"] = "Nu aveți dreptul să faceți modificări asupra unei rețete care nu vă aparține";
            TempData["messageType"] = "alert-danger";
            return RedirectToAction("Show", new { id = recipeId });
        }

        private bool RecipeExists(int id)
        {
            return db.Recipes.Any(e => e.Id == id);
        }

        // Ștergerea se face doar prin POST, din formularul aflat în Show
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "User,Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            Recipe? recipe = await db.Recipes.FindAsync(id);
            if (recipe is null)
            {
                return NotFound();
            }

            if (!CanDelete(recipe))
            {
                return Denied(recipe.Id);
            }

            db.Recipes.Remove(recipe); // ingredientele se șterg în cascadă
            await db.SaveChangesAsync();
            DeleteFile(recipe.ImageUrl);
            DeleteFile(recipe.VideoUploadUrl);

            TempData["message"] = "Rețeta " + recipe.Title + " a fost ștearsă";
            TempData["messageType"] = "alert-success";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "User,Admin")]
        public async Task<IActionResult> ToggleVote(
            int id,
            string sort = "recent",
            int page = 1,
            string? search = null,
            int? categoryId = null)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Forbid();
            }

            var recipe = await db.Recipes.FindAsync(id);

            if (recipe == null)
            {
                return NotFound();
            }

            var vote = await db.Votes
                .FirstOrDefaultAsync(v => v.UserId == userId
                                       && v.RecipeId == id);

            if (vote == null)
            {
                var newVote = new Vote
                {
                    UserId = userId,
                    RecipeId = id,
                    CreatedAt = DateTime.Now
                };

                db.Votes.Add(newVote);
            }
            else
            {
                db.Votes.Remove(vote);
            }

            await db.SaveChangesAsync();

            return RedirectToAction("Index", new
            {
                sort = sort,
                page = page,
                search = search,
                categoryId = categoryId
            });
        }

        // Lista categoriilor pentru dropdown-ul din formular
        [NonAction]
        public async Task<IEnumerable<SelectListItem>> GetAllCategories()
        {
            var selectList = new List<SelectListItem>();

            var categories = await db.Categories
                                     .OrderBy(c => c.Name)
                                     .ToListAsync();

            foreach (var category in categories)
            {
                selectList.Add(new SelectListItem
                {
                    Value = category.Id.ToString(),
                    Text = category.Name
                });
            }

            return selectList;
        }

        private const long MaxImageSize = 10 * 1024 * 1024;  // 10 MB
        private const long MaxVideoSize = 100 * 1024 * 1024; // 100 MB
        private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        private static readonly string[] VideoExtensions = { ".mp4", ".webm", ".ogg" };

        // Textul din formular (un ingredient pe rând) devine o listă de obiecte Ingredient
        private List<Ingredient> ParseIngredients(string? text)
        {
            // Un câmp text trimis gol devine null, nu un șir vid
            List<Ingredient> ingredients = (text ?? string.Empty)
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(line => new Ingredient { Description = line })
                .ToList();

            if (ingredients.Any(i => i.Description.Length > 200))
            {
                ModelState.AddModelError(nameof(Recipe.IngredientsText), "Un ingredient poate avea maxim 200 de caractere.");
            }

            return ingredients;
        }

        // Transformă tag-urile din formular într-o listă de denumiri unice
        private List<string> ParseTags(string? text)
        {
            List<string> tags = (text ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries |
                            StringSplitOptions.TrimEntries)
                .Select(tag => tag.ToLowerInvariant())
                .Distinct()
                .ToList();

            if (tags.Any(tag => tag.Length > 50))
            {
                ModelState.AddModelError(
                    nameof(Recipe.TagsText),
                    "Un tag poate avea maxim 50 de caractere.");
            }

            return tags;
        }

        private async Task<List<Tag>> GetOrCreateTagsAsync(
            List<string> tagNames)
        {
            var tags = new List<Tag>();

            foreach (var name in tagNames)
            {
                // Verificăm mai întâi entitățile deja urmărite de EF Core
                var tag = db.Tags.Local
                    .FirstOrDefault(t => t.Name == name);

                // Căutăm tag-ul în baza de date
                if (tag == null)
                {
                    tag = await db.Tags
                        .FirstOrDefaultAsync(t => t.Name == name);
                }

                // Dacă nu există, pregătim un tag nou
                if (tag == null)
                {
                    tag = new Tag
                    {
                        Name = name
                    };

                    db.Tags.Add(tag);
                }

                if (!tags.Contains(tag))
                {
                    tags.Add(tag);
                }
            }

            return tags;
        }

        private async Task SyncRecipeTagsAsync(
            Recipe recipe,
            List<string> tagNames)
        {
            var tags = await GetOrCreateTagsAsync(tagNames);

            var existingTagIds = tags
                .Where(t => t.Id != 0)
                .Select(t => t.Id)
                .ToHashSet();

            // Eliminăm asocierile către tag-urile care nu mai sunt selectate
            var associationsToRemove = recipe.RecipeTags
                .Where(rt => !existingTagIds.Contains(rt.TagId))
                .ToList();

            foreach (var association in associationsToRemove)
            {
                recipe.RecipeTags.Remove(association);
                db.RecipeTags.Remove(association);
            }

            // Adăugăm doar asocierile care nu există deja
            foreach (var tag in tags)
            {
                bool alreadyAssociated = recipe.RecipeTags.Any(rt =>
                    rt.Tag == tag ||
                    (tag.Id != 0 && rt.TagId == tag.Id));

                if (!alreadyAssociated)
                {
                    recipe.RecipeTags.Add(new RecipeTag
                    {
                        Recipe = recipe,
                        Tag = tag
                    });
                }
            }
        }

        // Verificăm extensia și dimensiunea fișierelor încărcate
        private void ValidateFiles(IFormFile? image, IFormFile? video)
        {
            if (image != null && image.Length > 0)
            {
                if (!ImageExtensions.Contains(Path.GetExtension(image.FileName).ToLowerInvariant()))
                {
                    ModelState.AddModelError("Image", "Imaginea trebuie să fie .jpg, .jpeg, .png, .gif sau .webp.");
                }
                else if (image.Length > MaxImageSize)
                {
                    ModelState.AddModelError("Image", "Imaginea nu poate depăși 10 MB.");
                }
            }

            if (video != null && video.Length > 0)
            {
                if (!VideoExtensions.Contains(Path.GetExtension(video.FileName).ToLowerInvariant()))
                {
                    ModelState.AddModelError("Video", "Videoclipul trebuie să fie .mp4, .webm sau .ogg.");
                }
                else if (video.Length > MaxVideoSize)
                {
                    ModelState.AddModelError("Video", "Videoclipul nu poate depăși 100 MB.");
                }
            }
        }

        private void ValidateEmbed(string? url)
        {
            if (!string.IsNullOrWhiteSpace(url) && ToEmbedUrl(url) == null)
            {
                ModelState.AddModelError(nameof(Recipe.VideoEmbedUrl), "Sunt acceptate doar link-uri YouTube sau Vimeo.");
            }
        }

        // Salvează fișierul în wwwroot/{folder} și întoarce calea salvată în baza de date (ex: /images/<nume>.png)
        private async Task<string?> SaveFile(IFormFile? file, string folder)
        {
            if (file == null || file.Length == 0)
            {
                return null;
            }

            // Numele fișierului este generat de aplicație (Guid + extensia verificată).
            // Numele trimis de browser nu se folosește: ar putea suprascrie un fișier existent sau ar putea conține „../”
            var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var fileName = Guid.NewGuid().ToString() + fileExtension;

            var folderPath = Path.Combine(_env.WebRootPath, folder);
            Directory.CreateDirectory(folderPath);
            var storagePath = Path.Combine(folderPath, fileName);

            using (var fileStream = new FileStream(storagePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            return "/" + folder + "/" + fileName;
        }

        private void DeleteFile(string? path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            var storagePath = Path.Combine(_env.WebRootPath, path.TrimStart('/'));
            if (System.IO.File.Exists(storagePath))
            {
                System.IO.File.Delete(storagePath);
            }
        }

        // Transformă link-ul de YouTube/Vimeo în link de embed pentru <iframe>; null dacă nu este recunoscut
        private static string? ToEmbedUrl(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return null;
            }

            // youtube.com/watch?v=ID, youtu.be/ID, youtube.com/embed/ID, youtube.com/shorts/ID
            var youtube = Regex.Match(url, @"^https?://(www\.|m\.)?(youtube\.com/(watch\?.*v=|embed/|shorts/)|youtu\.be/)([\w-]{11})");
            if (youtube.Success)
            {
                return "https://www.youtube.com/embed/" + youtube.Groups[4].Value;
            }

            // vimeo.com/ID, player.vimeo.com/video/ID
            var vimeo = Regex.Match(url, @"^https?://(www\.|player\.)?vimeo\.com/(video/)?(\d+)");
            if (vimeo.Success)
            {
                return "https://player.vimeo.com/video/" + vimeo.Groups[3].Value;
            }

            return null;
        }

        private async Task ValidateCategory(int? categoryId)
        {
            if (categoryId != null && !await db.Categories.AnyAsync(c => c.Id == categoryId))
            {
                ModelState.AddModelError(nameof(Recipe.CategoryId), "Categoria aleasă nu există.");
            }
        }
    }
}
