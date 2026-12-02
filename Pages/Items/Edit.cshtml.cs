using CollectorHub.Data;
using CollectorHub.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Verzamelaars_App.Models;

namespace Verzamelaars_App.Pages.Items
{
    public class EditModel : PageModel
    {
        private readonly Database _db;

        public EditModel(Database db)
        {
            _db = db;
        }

        [BindProperty]
        public Item Item { get; set; } = new();

        public List<Condition> ConditionOptions { get; set; } = new();

        public IActionResult OnGet(int id)
        {
            LoadConditions();

            using var conn = _db.GetConnection();
            conn.Open();

            var itemCmd = new SqlCommand(@"
                SELECT Id, Name, Platform, Genre, OwnerId, ConditionId, CreatedAt, UpdatedAt
                FROM Items
                WHERE Id = @Id", conn);

            itemCmd.Parameters.AddWithValue("@Id", id);

            using (var r = itemCmd.ExecuteReader())
            {
                if (!r.Read())
                {
                    return NotFound();
                }

                Item = new Item
                {
                    Id = r.GetInt32(0),
                    Name = r.IsDBNull(1) ? "" : r.GetString(1),
                    Platform = r.IsDBNull(2) ? "" : r.GetString(2),
                    Genre = r.IsDBNull(3) ? "" : r.GetString(3),
                    OwnerId = r.IsDBNull(4) ? null : r.GetInt32(4),
                    ConditionId = r.IsDBNull(5) ? null : r.GetInt32(5),
                    CreatedAt = r.GetDateTime(6),
                    UpdatedAt = r.GetDateTime(7)
                };
            }

            var noteCmd = new SqlCommand(@"
                SELECT TOP 1 Text
                FROM Notes
                WHERE ItemId = @ItemId", conn);

            noteCmd.Parameters.AddWithValue("@ItemId", id);

            using (var r = noteCmd.ExecuteReader())
            {
                if (r.Read())
                {
                    Item.Note = r.IsDBNull(0) ? "" : r.GetString(0);
                }
            }

            return Page();
        }

        public IActionResult OnPost()
        {
            using var conn = _db.GetConnection();
            conn.Open();

            var itemCmd = new SqlCommand(@"
                UPDATE Items
                SET 
                    Name = @Name,
                    Platform = @Platform,
                    Genre = @Genre,
                    ConditionId = @ConditionId,
                    UpdatedAt = GETDATE()
                WHERE Id = @Id", conn);

            itemCmd.Parameters.AddWithValue("@Id", Item.Id);
            itemCmd.Parameters.AddWithValue("@Name", Item.Name ?? "");
            itemCmd.Parameters.AddWithValue("@Platform", Item.Platform ?? "");
            itemCmd.Parameters.AddWithValue("@Genre", Item.Genre ?? "");
            itemCmd.Parameters.AddWithValue("@ConditionId", (object?)Item.ConditionId ?? DBNull.Value);

            itemCmd.ExecuteNonQuery();

            var checkNoteCmd = new SqlCommand(@"
                SELECT COUNT(1)
                FROM Notes
                WHERE ItemId = @ItemId", conn);

            checkNoteCmd.Parameters.AddWithValue("@ItemId", Item.Id);

            int noteExists = Convert.ToInt32(checkNoteCmd.ExecuteScalar());

            if (noteExists > 0)
            {
                var updateNoteCmd = new SqlCommand(@"
                    UPDATE Notes
                    SET Text = @Text,
                        UpdatedAt = GETDATE()
                    WHERE ItemId = @ItemId", conn);

                updateNoteCmd.Parameters.AddWithValue("@ItemId", Item.Id);
                updateNoteCmd.Parameters.AddWithValue("@Text", Item.Note ?? "");

                updateNoteCmd.ExecuteNonQuery();
            }
            else if (!string.IsNullOrWhiteSpace(Item.Note))
            {
                var insertNoteCmd = new SqlCommand(@"
                    INSERT INTO Notes (ItemId, Text, CreatedAt, UpdatedAt)
                    VALUES (@ItemId, @Text, GETDATE(), GETDATE())", conn);

                insertNoteCmd.Parameters.AddWithValue("@ItemId", Item.Id);
                insertNoteCmd.Parameters.AddWithValue("@Text", Item.Note ?? "");

                insertNoteCmd.ExecuteNonQuery();
            }

            TempData["Success"] = "Game bijgewerkt!";
            return RedirectToPage("/Items/Index");
        }

        private void LoadConditions()
        {
            ConditionOptions.Clear();

            using var conn = _db.GetConnection();
            conn.Open();

            var conditionCmd = new SqlCommand(@"
                SELECT Id, Name
                FROM Conditions
                ORDER BY Name", conn);

            using var r = conditionCmd.ExecuteReader();

            while (r.Read())
            {
                ConditionOptions.Add(new Condition
                {
                    Id = r.GetInt32(0),
                    Name = r.IsDBNull(1) ? "" : r.GetString(1)
                });
            }
        }
    }
}