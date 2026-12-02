using CollectorHub.Data;
using CollectorHub.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace CollectorHub.Pages.Conditions
{
    public class EditModel : PageModel
    {
        private readonly IConfiguration _configuration;

        public EditModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [BindProperty]
        public Condition Condition { get; set; } = new();

        public IActionResult OnGet(int id)
        {
            string connectionString = _configuration.GetConnectionString("DefaultConnection")!;

            using SqlConnection connection = new SqlConnection(connectionString);

            string query = @"
                SELECT Id, Name, Description, CreatedAt, UpdatedAt
                FROM Conditions
                WHERE Id = @Id;
            ";

            using SqlCommand command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Id", id);

            connection.Open();

            using SqlDataReader reader = command.ExecuteReader();
            if (!reader.Read()) return NotFound();

            Condition = new Condition
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                Description = reader.IsDBNull(2) ? null : reader.GetString(2),
                CreatedAt = reader.GetDateTime(3),
                UpdatedAt = reader.GetDateTime(4)
            };

            return Page();
        }

        public IActionResult OnPost()
        {
            if (!ModelState.IsValid)
                return Page();

            string connectionString = _configuration.GetConnectionString("DefaultConnection")!;

            using SqlConnection connection = new SqlConnection(connectionString);
            connection.Open();

            // Check for existing name on other records
            string existsQuery = "SELECT COUNT(1) FROM Conditions WHERE LOWER(Name) = LOWER(@Name) AND Id <> @Id;";
            using (SqlCommand existsCmd = new SqlCommand(existsQuery, connection))
            {
                existsCmd.Parameters.AddWithValue("@Name", Condition.Name);
                existsCmd.Parameters.AddWithValue("@Id", Condition.Id);
                int count = Convert.ToInt32(existsCmd.ExecuteScalar());
                if (count > 0)
                {
                    TempData["Error"] = "Naam bestaat al -- kies een unieke naam.";
                    return Page();
                }
            }

            string updateQuery = @"
                UPDATE Conditions
                SET Name = @Name,
                    Description = @Description,
                    UpdatedAt = GETDATE()
                WHERE Id = @Id;
            ";

            using SqlCommand updateCmd = new SqlCommand(updateQuery, connection);
            updateCmd.Parameters.AddWithValue("@Id", Condition.Id);
            updateCmd.Parameters.AddWithValue("@Name", Condition.Name);
            updateCmd.Parameters.AddWithValue("@Description", (object?)Condition.Description ?? DBNull.Value);
            updateCmd.ExecuteNonQuery();

            TempData["Success"] = "Conditie bijgewerkt!";
            return RedirectToPage("Index");
        }
    }
}
