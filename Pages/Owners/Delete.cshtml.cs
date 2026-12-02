using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace CollectorHub.Pages.Owners
{
    public class DeleteModel : PageModel
    {
        // IConfiguration wordt gebruikt om de connection string uit appsettings.json op te halen.
        private readonly IConfiguration _configuration;

        public DeleteModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // BindProperty koppelt de gegevens van de pagina automatisch aan dit model.
        [BindProperty]
        public DeleteOwnerViewModel Owner { get; set; } = new();

        // Wordt uitgevoerd wanneer de delete-pagina wordt geopend.
        public IActionResult OnGet(int id)
        {
            // Haalt de database connection string op uit appsettings.json.
            string connectionString = _configuration.GetConnectionString("DefaultConnection")!;

            // Maakt een verbinding met de SQL Server database.
            using SqlConnection connection = new SqlConnection(connectionString);

            // Haalt de gegevens van de geselecteerde eigenaar op.
            string query = @"
                SELECT Id, Name, Email, ContactType, ItemCount, Status
                FROM Owners
                WHERE Id = @Id;
            ";

            using SqlCommand command = new SqlCommand(query, connection);

            // Parameter voorkomt SQL-injection.
            command.Parameters.AddWithValue("@Id", id);

            connection.Open();

            using SqlDataReader reader = command.ExecuteReader();

            // Als de eigenaar niet bestaat, wordt de gebruiker teruggestuurd naar de lijst.
            if (!reader.Read())
            {
                TempData["ToastMessage"] = "Eigenaar niet gevonden.";
                TempData["ToastType"] = "danger";

                return RedirectToPage("/Owners/Index");
            }

            // Vult het ViewModel met de gegevens uit de database.
            Owner = new DeleteOwnerViewModel
            {
                Id = Convert.ToInt32(reader["Id"]),
                Name = reader["Name"].ToString() ?? "",
                Email = reader["Email"].ToString() ?? "",
                ContactType = reader["ContactType"].ToString() ?? "E-mail",
                ItemCount = Convert.ToInt32(reader["ItemCount"]),
                Status = reader["Status"].ToString() ?? "Actief"
            };

            return Page();
        }

        // Wordt uitgevoerd wanneer de gebruiker het verwijderen bevestigt.
        public IActionResult OnPost()
        {
            // Haalt de database connection string op uit appsettings.json.
            string connectionString = _configuration.GetConnectionString("DefaultConnection")!;

            using SqlConnection connection = new SqlConnection(connectionString);
            connection.Open();

            // Transaction zorgt ervoor dat alle database-acties samen worden uitgevoerd.
            // Als er iets fout gaat, worden alle wijzigingen teruggedraaid.
            using SqlTransaction transaction = connection.BeginTransaction();

            try
            {
                // Verwijdert eerst de koppelingen tussen deze eigenaar en items uit de OwnerItems tabel.
                // Dit is nodig omdat OwnerItems de many-to-many koppeling bevat.
                string deleteOwnerItemsQuery = @"
                    DELETE FROM OwnerItems
                    WHERE OwnerId = @OwnerId;
                ";

                using SqlCommand deleteOwnerItemsCommand = new SqlCommand(deleteOwnerItemsQuery, connection, transaction);
                deleteOwnerItemsCommand.Parameters.AddWithValue("@OwnerId", Owner.Id);
                deleteOwnerItemsCommand.ExecuteNonQuery();

                // Zet OwnerId in Items op NULL voor items die nog direct aan deze eigenaar gekoppeld waren.
                // Zo blijven de items bestaan, maar zonder eigenaar.
                string updateItemsQuery = @"
                    UPDATE Items
                    SET OwnerId = NULL
                    WHERE OwnerId = @OwnerId;
                ";

                using SqlCommand updateItemsCommand = new SqlCommand(updateItemsQuery, connection, transaction);
                updateItemsCommand.Parameters.AddWithValue("@OwnerId", Owner.Id);
                updateItemsCommand.ExecuteNonQuery();

                // Verwijdert daarna de eigenaar zelf uit de Owners tabel.
                string deleteOwnerQuery = @"
                    DELETE FROM Owners
                    WHERE Id = @OwnerId;
                ";

                using SqlCommand deleteOwnerCommand = new SqlCommand(deleteOwnerQuery, connection, transaction);
                deleteOwnerCommand.Parameters.AddWithValue("@OwnerId", Owner.Id);

                int affectedRows = deleteOwnerCommand.ExecuteNonQuery();

                // Als er geen eigenaar is verwijderd, wordt dit als fout behandeld.
                if (affectedRows == 0)
                {
                    transaction.Rollback();

                    TempData["ToastMessage"] = "Eigenaar kon niet worden verwijderd.";
                    TempData["ToastType"] = "danger";

                    return RedirectToPage("/Owners/Index");
                }

                // Bevestigt alle databasewijzigingen.
                transaction.Commit();

                TempData["ToastMessage"] = "Eigenaar succesvol verwijderd.";
                TempData["ToastType"] = "danger";

                return RedirectToPage("/Owners/Index");
            }
            catch
            {
                // Bij een fout worden alle wijzigingen teruggedraaid.
                transaction.Rollback();

                TempData["ToastMessage"] = "Eigenaar kon niet worden verwijderd.";
                TempData["ToastType"] = "danger";

                return RedirectToPage("/Owners/Index");
            }
        }
    }

    // ViewModel met de gegevens die nodig zijn voor de delete-pagina.
    public class DeleteOwnerViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";

        public string Email { get; set; } = "";

        public string ContactType { get; set; } = "";

        public int ItemCount { get; set; }

        public string Status { get; set; } = "";
    }
}