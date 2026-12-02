using CollectorHub.Data;
using CollectorHub.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient; 

namespace CollectorHub.Pages.Conditions
{
    public class CreateModel : PageModel
    {
        private readonly IConfiguration _configuration;

        public CreateModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [BindProperty]
        public Condition Condition { get; set; } = new();

        public void OnGet() { }

        public IActionResult OnPost()
        {
            if (!ModelState.IsValid)
                return Page();

            string connectionString = _configuration.GetConnectionString("DefaultConnection")!;

            using SqlConnection connection = new SqlConnection(connectionString);

            // Controleer of 1naam2 al bestaat (case-insensitive)
            string existsQuery = "SELECT COUNT(1) FROM Conditions WHERE LOWER(Name) = LOWER(@Name);";
            using SqlCommand existsCmd = new SqlCommand(existsQuery, connection);
            existsCmd.Parameters.AddWithValue("@Name", Condition.Name);//parameterize query

            connection.Open();
            int count = Convert.ToInt32(existsCmd.ExecuteScalar());

            if (count > 0)
            {
                TempData["Error"] = "Naam bestaat al -- kies een unieke naam.";
                return Page();
            }

            string insertQuery = @"
                INSERT INTO Conditions (Name, Description, CreatedAt, UpdatedAt)
                VALUES (@Name, @Description, GETDATE(), GETDATE());
            ";

            using SqlCommand insertCmd = new SqlCommand(insertQuery, connection);
            insertCmd.Parameters.AddWithValue("@Name", Condition.Name);
            insertCmd.Parameters.AddWithValue("@Description", (object?)Condition.Description ?? DBNull.Value);

            insertCmd.ExecuteNonQuery();

            TempData["Success"] = "Conditie opgeslagen!";
            return RedirectToPage("Index");
        }
    }
}
