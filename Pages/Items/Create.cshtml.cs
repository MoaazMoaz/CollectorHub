using CollectorHub.Data;
using CollectorHub.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Verzamelaars_App.Models;

namespace Verzamelaars_App.Pages.Items
{
    public class CreateModel : PageModel
    {
        private readonly Database _db;
        private readonly ItemRepository _itemRepository;

        public CreateModel(Database db, ItemRepository itemRepository)
        {
            _db = db;
            _itemRepository = itemRepository;
        }

        [BindProperty]
        public Item Item { get; set; } = new();

        public List<Condition> ConditionOptions { get; set; } = new();

        public void OnGet()
        {
            LoadConditions();
        }

        public IActionResult OnPost()
        {
            if (!ModelState.IsValid)
            {
                LoadConditions();
                return Page();
            }

            // Use the centralized repository so reads (Index) and writes (Create) target the same logic/shape.
            _itemRepository.Create(Item);

            TempData["Success"] = "Game toegevoegd!";
            return RedirectToPage("/Items/Index");
        }

        private void LoadConditions()
        {
            using var conn = _db.GetConnection();
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, Name FROM Conditions ORDER BY Name";

            using var r = cmd.ExecuteReader();

            while (r.Read())
            {
                ConditionOptions.Add(new Condition
                {
                    Id = r.GetInt32(0),
                    Name = r.GetString(1)
                });
            }
        }
    }
}