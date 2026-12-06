
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RecipeBox.Models;
using RecipeBox.Data;

namespace RecipeBox.Controllers;

public class CommentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public CommentsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: COMMENTS
    public async Task<IActionResult> Index()
    {
        var comments = await _context.Comments
            .Include(c => c.Recipe)
            .Include(c => c.User)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        // Id-ul utilizatorului curent, ca view-ul să arate Edit/Delete doar la comentariile proprii
        ViewBag.CurrentUserId = _userManager.GetUserId(User);
        ViewBag.IsAdmin = User.IsInRole("Admin");
        return View(comments);
    }

    // GET: COMMENTS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var comment = await _context.Comments
            .Include(c => c.Recipe)
            .Include(c => c.User)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (comment == null)
        {
            return NotFound();
        }

        ViewBag.CanEdit = CanEdit(comment);
        ViewBag.CanDelete = CanDelete(comment);
        return View(comment);
    }

    // GET: COMMENTS/Create?recipeId=5
    // Un comentariu se adaugă doar pentru o rețetă anume, din butonul de pe pagina rețetei
    [Authorize(Roles = "User,Admin")]
    public async Task<IActionResult> Create(int? recipeId)
    {
        if (recipeId == null)
        {
            return NotFound();
        }

        var recipe = await _context.Recipes.FindAsync(recipeId);
        if (recipe == null)
        {
            return NotFound();
        }

        ViewBag.RecipeTitle = recipe.Title;
        return View(new Comment { RecipeId = recipe.Id });
    }

    // POST: COMMENTS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    // Din formular vin doar textul și rețeta; autorul și data se setează aici
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "User,Admin")]
    public async Task<IActionResult> Create([Bind("Content,RecipeId")] Comment comment)
    {
        comment.UserId = _userManager.GetUserId(User);
        comment.CreatedAt = DateTime.Now;

        // RecipeId vine dintr-un câmp ascuns, deci poate fi modificat în browser: verificăm că rețeta există
        var recipe = await _context.Recipes.FindAsync(comment.RecipeId);
        if (recipe == null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            _context.Add(comment);
            await _context.SaveChangesAsync();
            // Înapoi la rețeta comentată, unde apare noul comentariu
            return RedirectToAction("Show", "Recipes", new { id = comment.RecipeId });
        }

        ViewBag.RecipeTitle = recipe.Title;
        return View(comment);
    }

    // GET: COMMENTS/Edit/5
    [Authorize(Roles = "User,Admin")]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var comment = await _context.Comments.FindAsync(id);
        if (comment == null)
        {
            return NotFound();
        }

        if (!CanEdit(comment))
        {
            return Forbid();
        }

        return View(comment);
    }

    // POST: COMMENTS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    // Se poate modifica doar textul: rețeta, autorul și data nu se preiau din formular
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "User,Admin")]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Content")] Comment comment)
    {
        if (id != comment.Id)
        {
            return NotFound();
        }

        // Comentariul se citește din baza de date și i se schimbă doar Content.
        // _context.Update(comment) ar fi suprascris RecipeId, UserId și CreatedAt cu valorile goale din formular
        var commentToUpdate = await _context.Comments.FindAsync(id);
        if (commentToUpdate == null)
        {
            return NotFound();
        }

        // Verificarea se face și la POST: cererea poate fi trimisă direct, fără să treacă prin pagina de editare
        if (!CanEdit(commentToUpdate))
        {
            return Forbid();
        }

        if (ModelState.IsValid)
        {
            commentToUpdate.Content = comment.Content;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!CommentExists(comment.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }
        return View(comment);
    }

    // GET: COMMENTS/Delete/5
    [Authorize(Roles = "User,Admin")]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var comment = await _context.Comments
            .Include(c => c.Recipe)
            .Include(c => c.User)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (comment == null)
        {
            return NotFound();
        }

        if (!CanDelete(comment))
        {
            return Forbid();
        }

        return View(comment);
    }

    // POST: COMMENTS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "User,Admin")]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var comment = await _context.Comments.FindAsync(id);
        if (comment != null)
        {
            if (!CanDelete(comment))
            {
                return Forbid();
            }

            _context.Comments.Remove(comment);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool CommentExists(int? id)
    {
        return _context.Comments.Any(e => e.Id == id);
    }

    // Autorul comentariului sau un administrator îl poate șterge
    private bool CanDelete(Comment comment)
    {
        return comment.UserId != null && comment.UserId == _userManager.GetUserId(User)
               || User.IsInRole("Admin");
    }

    // Doar autorul comentariului îl poate edita (nici administratorul)
    private bool CanEdit(Comment comment)
    {
        return comment.UserId != null && comment.UserId == _userManager.GetUserId(User);
    }

}
