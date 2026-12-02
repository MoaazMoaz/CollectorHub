using CollectorHub.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Verzamelaars_App.Models;

namespace Verzamelaars_App.Pages.Items
{
    public class DeleteModel : PageModel
    {
        private readonly Database _db;

        public DeleteModel(Database db)
        {
            _db = db;
        }

        [BindProperty]
        public Item Item { get; set; } = new();

        public IActionResult OnGet(int id)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            var cmd = new SqlCommand(
                "SELECT Id, Name FROM Items WHERE Id = @Id",
                conn);

            cmd.Parameters.AddWithValue("@Id", id);

            using var r = cmd.ExecuteReader();

            if (!r.Read())
            {
                return RedirectToPage("/Items/Index");
            }

            Item.Id = r.GetInt32(0);
            Item.Name = r.GetString(1);

            return Page();
        }

        public IActionResult OnPost()
        {
            using var conn = _db.GetConnection();
            conn.Open();

            var cmd1 = new SqlCommand(
                "DELETE FROM Photos WHERE ItemId = @Id",
                conn);

            cmd1.Parameters.AddWithValue("@Id", Item.Id);
            cmd1.ExecuteNonQuery();

            var cmd2 = new SqlCommand(
                "DELETE FROM Notes WHERE ItemId = @Id",
                conn);

            cmd2.Parameters.AddWithValue("@Id", Item.Id);
            cmd2.ExecuteNonQuery();

            var cmd3 = new SqlCommand(
                "DELETE FROM Items WHERE Id = @Id",
                conn);

            cmd3.Parameters.AddWithValue("@Id", Item.Id);
            cmd3.ExecuteNonQuery();

            TempData["Success"] = "Game verwijderd!";
            return RedirectToPage("/Items/Index");
        }
    }
}