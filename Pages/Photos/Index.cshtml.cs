using CollectorHub.Data;
using CollectorHub.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Verzamelaars_App.Models;

namespace CollectorHub.Pages.Photos

{
    public class IndexModel : PageModel
    {
        private readonly PhotoRepository _photos;
        private readonly ItemRepository _items;
        private readonly IWebHostEnvironment _env;

        public IndexModel(PhotoRepository photos, ItemRepository items, IWebHostEnvironment env)
        {
            _photos = photos;
            _items = items;
            _env = env;
        }

        [BindProperty(SupportsGet = true)]
        public int? FilterItemId { get; set; }

        [BindProperty] public int NewItemId { get; set; }
        [BindProperty] public bool NewIsMain { get; set; }

        public List<Item> Items { get; set; } = new();
        public List<Photo> Photos { get; set; } = new();

        public void OnGet()
        {
            Items = _items.GetAll();
            Photos = FilterItemId.HasValue
                ? _photos.GetByItem(FilterItemId.Value)
                : _photos.GetAll();
        }

        public IActionResult OnPostUpload(string photoUrl)
        {
            if (string.IsNullOrWhiteSpace(photoUrl))
                return RedirectToPage(new { FilterItemId });

            _photos.Create(new Photo
            {
                ItemId = NewItemId,
                FilePath = photoUrl.Trim(),
                IsMain = NewIsMain
            });

            TempData["Success"] = "Foto toegevoegd!";
            return RedirectToPage(new { FilterItemId });
        }

        // WIJZIGING: Nieuwe methode om de bewerkte gegevens op te slaan
        public IActionResult OnPostUpdate(int editId, int editItemId, string editPhotoUrl, bool editIsMain)
        {
            if (string.IsNullOrWhiteSpace(editPhotoUrl))
                return RedirectToPage(new { FilterItemId });

            // Haal de bestaande foto op uit de repository
            var photo = _photos.GetAll().FirstOrDefault(p => p.Id == editId);
            if (photo != null)
            {
                photo.ItemId = editItemId;
                photo.FilePath = editPhotoUrl.Trim();
                photo.IsMain = editIsMain;

                // Als deze foto nu de hoofdfoto wordt, regelt SetMain dat de rest uitgaat
                if (editIsMain)
                {
                    _photos.SetMain(editId, editItemId);
                }

                // Update de foto in de database via de repository
                _photos.Update(photo);
            }

            TempData["Success"] = "Foto bijgewerkt!";
            return RedirectToPage(new { FilterItemId });
        }

        public IActionResult OnPostSetMain(int id, int itemId)
        {
            _photos.SetMain(id, itemId);
            TempData["Success"] = "Hoofdfoto gewijzigd!";
            return RedirectToPage(new { FilterItemId });
        }

        public IActionResult OnPostDelete(int id)
        {
            var filePath = _photos.GetFilePath(id);
            if (filePath != null)
            {
                var fullPath = Path.Combine(_env.WebRootPath, filePath.TrimStart('/'));
                if (System.IO.File.Exists(fullPath))
                    System.IO.File.Delete(fullPath);
            }
            _photos.Delete(id);
            TempData["Success"] = "Foto verwijderd!";
            return RedirectToPage(new { FilterItemId });
        }
    }
}