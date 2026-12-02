using CollectorHub.Data;
using CollectorHub.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace CollectorHub.Pages.Conditions
{
    public class DeleteModel : PageModel
    {
        private readonly IConfiguration _configuration;

        public DeleteModel(IConfiguration configuration)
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
            string connectionString = _configuration.GetConnectionString("DefaultConnection")!;

            using SqlConnection connection = new SqlConnection(connectionString);
            connection.Open();

            using SqlTransaction transaction = connection.BeginTransaction();
            try
            {
                string updateItemsQuery = @"
                    UPDATE Items    
                    SET ConditionId = NULL
                    WHERE ConditionId = @ConditionId;
                ";

                using SqlCommand updateItemsCmd = new SqlCommand(updateItemsQuery, connection, transaction);
                updateItemsCmd.Parameters.AddWithValue("@ConditionId", Condition.Id);
                updateItemsCmd.ExecuteNonQuery();

                string deleteQuery = "DELETE FROM Conditions WHERE Id = @ConditionId;";
                using SqlCommand deleteCmd = new SqlCommand(deleteQuery, connection, transaction);
                deleteCmd.Parameters.AddWithValue("@ConditionId", Condition.Id);
                deleteCmd.ExecuteNonQuery();

                transaction.Commit();

                TempData["Success"] = "Conditie verwijderd!";
                return RedirectToPage("Index");
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
    }
}
