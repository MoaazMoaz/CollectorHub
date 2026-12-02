using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Verzamelaars_App.Models;
using System.ComponentModel.DataAnnotations;

public class IndexModel : PageModel
{
    // Databasehelper voor connectie
    private readonly DatabaseHelper _db;
    // Lijst met notities voor weergave
    public List<Note> Notes { get; set; } = new();
    // Lijst met items voor dropdown-filter
    public List<(int Id, string Name)> Items { get; set; } = new();
    [BindProperty(SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    // Totaal aantal pagina's voor paginering
    public int TotalPages { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? FilterItemId { get; set; }

    [BindProperty]
    [Required(ErrorMessage = "Kies een game")]
    public int? NewItemId { get; set; }

    [BindProperty]
    [Required(ErrorMessage = "Voer een notitie in")]
    public string? NewText { get; set; }

    // De constructor
    public IndexModel(DatabaseHelper db) => _db = db;

    // Haalt alle items en notities op met paginering en filtering
    public void OnGet()
    {
        using var conn = _db.GetConnection();
        conn.Open();

        // Haal alle items op voor de filter-dropdown
        using var cmdItems = new SqlCommand("SELECT Id, Name FROM Items ORDER BY Name", conn);
        using var rItems = cmdItems.ExecuteReader();
        while (rItems.Read())
        {
            Items.Add((
                rItems.GetInt32(0),
                rItems.IsDBNull(1) ? "" : rItems.GetString(1)
            ));
        }
        rItems.Close();

        // Tel totaal aantal notities (met eventuele filter)
        var countSql = "SELECT COUNT(*) FROM Notes WHERE (@ItemId IS NULL OR ItemId = @ItemId)";
        using var countCmd = new SqlCommand(countSql, conn);
        countCmd.Parameters.AddWithValue("@ItemId", (object)FilterItemId ?? DBNull.Value);

        int totalNotes = (int)countCmd.ExecuteScalar();
        int pageSize = 10;
        int offset = (PageNumber - 1) * pageSize;

        TotalPages = (int)Math.Ceiling((double)totalNotes / pageSize);

        // Haal notities op met itemnaam, gesorteerd op UpdatedAt
        var sql = @"
            SELECT n.Id, n.ItemId, i.Name AS ItemName, n.Text, n.CreatedAt, n.UpdatedAt
            FROM Notes n
            JOIN Items i ON n.ItemId = i.Id
            WHERE (@ItemId IS NULL OR n.ItemId = @ItemId)
            ORDER BY n.UpdatedAt DESC
            OFFSET @Offset ROWS
            FETCH NEXT @PageSize ROWS ONLY";

        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@ItemId", (object)FilterItemId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Offset", offset);
        cmd.Parameters.AddWithValue("@PageSize", pageSize);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            Notes.Add(new Note
            {
                Id = (int)reader["Id"],
                ItemId = (int)reader["ItemId"],
                ItemName = reader["ItemName"].ToString(),
                Text = reader["Text"].ToString(),
                CreatedAt = (DateTime)reader["CreatedAt"],
                UpdatedAt = (DateTime)reader["UpdatedAt"]
            });
        }
    }

    // Voegt een nieuwe notitie toe
    public IActionResult OnPostAdd()
    {
        if (!ModelState.IsValid)
        {
            OnGet();
            return Page();
        }

        using var conn = _db.GetConnection();
        conn.Open();
        var sql = "INSERT INTO Notes (ItemId, Text, CreatedAt, UpdatedAt) VALUES (@ItemId, @Text, GETDATE(), GETDATE())";
        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@ItemId", NewItemId);
        cmd.Parameters.AddWithValue("@Text", NewText ?? "");
        cmd.ExecuteNonQuery();
        TempData["Success"] = "Notitie toegevoegd!";
        return RedirectToPage(new { FilterItemId });
    }

    // Verwijdert een notitie op basis van Id
    public IActionResult OnPostDelete(int id)
    {
        using var conn = _db.GetConnection();
        conn.Open();
        using var cmd = new SqlCommand("DELETE FROM Notes WHERE Id = @Id", conn);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.ExecuteNonQuery();
        TempData["Success"] = "Notitie verwijderd!";
        return RedirectToPage(new { FilterItemId });
    }

    // Bewerkt de tekst van een bestaande notitie
    public IActionResult OnPostEdit(int id, string text)
    {
        using var conn = _db.GetConnection();
        conn.Open();
        using var cmd = new SqlCommand("UPDATE Notes SET Text = @Text, UpdatedAt = GETDATE() WHERE Id = @Id", conn);
        cmd.Parameters.AddWithValue("@Text", text ?? "");
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.ExecuteNonQuery();
        TempData["Success"] = "Notitie bijgewerkt!";
        return RedirectToPage(new { FilterItemId });
    }
}