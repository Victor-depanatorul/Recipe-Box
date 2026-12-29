// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using RecipeBox.Models;
using Microsoft.EntityFrameworkCore;
using RecipeBox.Data;

namespace RecipeBox.Areas.Identity.Pages.Account.Manage
{
    public class DeletePersonalDataModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ILogger<DeletePersonalDataModel> _logger;

        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public DeletePersonalDataModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ILogger<DeletePersonalDataModel> logger,
            ApplicationDbContext context,
            IWebHostEnvironment env)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _logger = logger;
            _context = context;
            _env = env;
        }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [BindProperty]
        public InputModel Input { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public class InputModel
        {
            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Required]
            [DataType(DataType.Password)]
            public string Password { get; set; }
        }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public bool RequirePassword { get; set; }

        public async Task<IActionResult> OnGet()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
            }

            RequirePassword = await _userManager.HasPasswordAsync(user);
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
            }

            RequirePassword = await _userManager.HasPasswordAsync(user);
            if (RequirePassword)
            {
                if (!ModelState.IsValid)
                {
                    return Page();
                }

                if (!await _userManager.CheckPasswordAsync(user, Input.Password))
                {
                    ModelState.AddModelError(string.Empty, "Incorrect password.");
                    return Page();
                }
            }

            var recipes = _context.Recipes.Where(r => r.UserId == user.Id);

            var files = await recipes.Select(r => new { r.ImageUrl, r.VideoUploadUrl }).ToListAsync();

            var userId = await _userManager.GetUserIdAsync(user);
            var movedFiles = new List<string>();

            try
            {
                using var tranzactie = await _context.Database.BeginTransactionAsync();
                await recipes.ExecuteDeleteAsync();

                await _context.Comments.Where(c => c.UserId == user.Id).ExecuteDeleteAsync();

                var result = await _userManager.DeleteAsync(user);
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException($"Unexpected error occurred deleting user.");
                }

                // Fișierele se redenumesc înainte de commit: dacă unul este blocat, nu se șterge nimic
                foreach (var path in files.SelectMany(f => new[] { f.ImageUrl, f.VideoUploadUrl }).Where(p => !string.IsNullOrEmpty(p)))
                {
                    var storagePath = Path.Combine(_env.WebRootPath, path.TrimStart('/'));
                    if (System.IO.File.Exists(storagePath))
                    {
                        System.IO.File.Move(storagePath, storagePath + ".deleted", overwrite: true);
                        movedFiles.Add(storagePath);
                    }
                }

                await tranzactie.CommitAsync();
            }
            catch (Exception ex)
            {
                // Tranzacția fără commit este anulată automat; aici fișierele revin la numele inițial
                _logger.LogError(ex, "Deleting the account of user '{UserId}' failed.", userId);
                foreach (var storagePath in movedFiles)
                {
                    System.IO.File.Move(storagePath + ".deleted", storagePath);
                }

                ModelState.AddModelError(string.Empty, "Contul nu a putut fi șters, iar datele tale au rămas neschimbate. Încearcă din nou.");
                return Page();
            }

            await _signInManager.SignOutAsync();

            foreach (var storagePath in movedFiles)
            {
                try
                {
                    System.IO.File.Delete(storagePath + ".deleted");
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // Contul este deja șters și fișierul nu mai este accesibil pe site; rămâne doar de curățat de pe disc
                    _logger.LogWarning(ex, "File '{Path}' could not be deleted.", storagePath + ".deleted");
                }
            }

            _logger.LogInformation("User with ID '{UserId}' deleted themselves.", userId);

            return Redirect("~/");
        }
    }
}
