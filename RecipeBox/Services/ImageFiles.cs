namespace RecipeBox.Services
{
    // Codul comun pentru imaginile încărcate (rețete și profil).
    // Clasa este statică: nu păstrează date, deci nu trebuie înregistrată în Program.cs.
    // webRootPath este calea folderului wwwroot: _env.WebRootPath din Controller
    public static class ImageFiles
    {
        public const long MaxImageSize = 10 * 1024 * 1024; // 10 MB
        private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };

        // Verifică extensia, dimensiunea și conținutul; întoarce mesajul de eroare sau null dacă imaginea este bună (ori lipsește)
        public static string? Validate(IFormFile? image)
        {
            if (image == null || image.Length == 0)
            {
                return null;
            }

            if (!ImageExtensions.Contains(Path.GetExtension(image.FileName).ToLowerInvariant()))
            {
                return "Imaginea trebuie să fie .jpg, .jpeg, .png, .gif sau .webp.";
            }

            if (image.Length > MaxImageSize)
            {
                return "Imaginea nu poate depăși 10 MB.";
            }

            if (!HasImageContent(image))
            {
                return "Fișierul nu este o imagine validă.";
            }

            return null;
        }

        // Extensia poate fi schimbată de oricine; primii octeți arată tipul real al fișierului
        private static bool HasImageContent(IFormFile image)
        {
            byte[] b = new byte[12];
            using (var stream = image.OpenReadStream())
            {
                // Dacă fișierul are mai puțin de 12 octeți, restul rămân 0
                stream.ReadAtLeast(b, b.Length, throwOnEndOfStream: false);
            }

            bool isJpg = b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF;
            bool isPng = b[0] == 0x89 && b[1] == 'P' && b[2] == 'N' && b[3] == 'G';
            bool isGif = b[0] == 'G' && b[1] == 'I' && b[2] == 'F' && b[3] == '8';
            bool isWebp = b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F'
                       && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P';

            return isJpg || isPng || isGif || isWebp;
        }

        // Salvează fișierul în wwwroot/{folder} și întoarce calea pentru baza de date (ex: /images/<nume>.png)
        // Se apelează doar după Validate: aici extensia nu mai este verificată
        public static async Task<string?> Save(IFormFile? file, string webRootPath, string folder)
        {
            if (file == null || file.Length == 0)
            {
                return null;
            }

            // Numele fișierului este generat de aplicație (Guid + extensia verificată).
            // Numele trimis de browser nu se folosește: ar putea suprascrie un fișier existent sau ar putea conține „../”
            var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var fileName = Guid.NewGuid().ToString() + fileExtension;

            var folderPath = Path.Combine(webRootPath, folder);
            Directory.CreateDirectory(folderPath);
            var storagePath = Path.Combine(folderPath, fileName);

            using (var fileStream = new FileStream(storagePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            return "/" + folder + "/" + fileName;
        }

        // Șterge fișierul de la calea salvată în baza de date; nu face nimic dacă acesta nu există
        public static void Delete(string? path, string webRootPath)
        {
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            var storagePath = Path.Combine(webRootPath, path.TrimStart('/'));
            if (File.Exists(storagePath))
            {
                File.Delete(storagePath);
            }
        }
    }
}
