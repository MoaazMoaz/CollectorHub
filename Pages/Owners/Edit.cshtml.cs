using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using System.ComponentModel.DataAnnotations;

namespace CollectorHub.Pages.Owners
{
    public class EditModel : PageModel
    {
        // IConfiguration wordt gebruikt om de connection string uit appsettings.json op te halen.
        private readonly IConfiguration _configuration;

        public EditModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // BindProperty koppelt de formuliergegevens automatisch aan dit model.
        [BindProperty]
        public EditOwnerInputModel Owner { get; set; } = new();

        // Lijst met items die aan deze eigenaar gekoppeld zijn.
        public List<OwnerItemViewModel> OwnerItems { get; set; } = new();

        // Lijst met items die gekoppeld kunnen worden aan deze eigenaar.
        public List<AvailableItemViewModel> AvailableItems { get; set; } = new();

        // Het geselecteerde item uit de dropdown voor koppelen.
        [BindProperty]
        public int SelectedItemId { get; set; }

        // Wordt uitgevoerd wanneer de edit-pagina wordt geopend.
        public IActionResult OnGet(int id)
        {
            // Haalt de database connection string op uit appsettings.json.
            string connectionString = _configuration.GetConnectionString("DefaultConnection")!;

            using SqlConnection connection = new SqlConnection(connectionString);
            connection.Open();

            // Controleert of de eigenaar bestaat en laadt de gegevens.
            if (!LoadOwner(connection, id))
            {
                TempData["ToastMessage"] = "Eigenaar niet gevonden.";
                TempData["ToastType"] = "danger";

                return RedirectToPage("/Owners/Index");
            }

            // Laadt gekoppelde items en beschikbare items voor de pagina.
            LoadOwnerItems(connection, id);
            LoadAvailableItems(connection);

            return Page();
        }

        // Wordt uitgevoerd wanneer het hoofdformulier wordt opgeslagen.
        public IActionResult OnPost()
        {
            // Controleert of alle formuliergegevens geldig zijn.
            if (!ModelState.IsValid)
            {
                ReloadPageData();
                return Page();
            }

            // Haalt de database connection string op uit appsettings.json.
            string connectionString = _configuration.GetConnectionString("DefaultConnection")!;

            using SqlConnection connection = new SqlConnection(connectionString);

            // SQL-query om de gegevens van de eigenaar bij te werken.
            string query = @"
                UPDATE Owners
                SET 
                    Name = @Name,
                    Email = @Email,
                    ContactType = @ContactType,
                    Status = @Status
                WHERE Id = @Id;
            ";

            using SqlCommand command = new SqlCommand(query, connection);

            // Parameters voorkomen SQL-injection.
            command.Parameters.AddWithValue("@Id", Owner.Id);
            command.Parameters.AddWithValue("@Name", Owner.Name);
            command.Parameters.AddWithValue("@Email", Owner.Email);
            command.Parameters.AddWithValue("@ContactType", Owner.ContactType);
            command.Parameters.AddWithValue("@Status", Owner.Status);

            connection.Open();

            // Voert de UPDATE-query uit en controleert hoeveel rijen zijn aangepast.
            int affectedRows = command.ExecuteNonQuery();

            // Als er geen rij is aangepast, is de eigenaar waarschijnlijk niet gevonden.
            if (affectedRows == 0)
            {
                TempData["ToastMessage"] = "Eigenaar kon niet worden bijgewerkt.";
                TempData["ToastType"] = "danger";

                return RedirectToPage("/Owners/Index");
            }

            // Werkt het aantal gekoppelde items opnieuw bij.
            UpdateOwnerItemCount(connection, Owner.Id);

            TempData["ToastMessage"] = "Eigenaar succesvol bijgewerkt.";
            TempData["ToastType"] = "success";

            return RedirectToPage("/Owners/Index");
        }

        // Wordt uitgevoerd wanneer een item aan deze eigenaar wordt gekoppeld.
        public IActionResult OnPostAssignItem()
        {
            // Controleert of er een geldig item is geselecteerd.
            if (SelectedItemId <= 0)
            {
                TempData["ToastMessage"] = "Selecteer eerst een item.";
                TempData["ToastType"] = "danger";

                return RedirectToPage("/Owners/Edit", new { id = Owner.Id });
            }

            string connectionString = _configuration.GetConnectionString("DefaultConnection")!;

            using SqlConnection connection = new SqlConnection(connectionString);
            connection.Open();

            // Transaction zorgt ervoor dat alle databaseacties samen worden uitgevoerd.
            using SqlTransaction transaction = connection.BeginTransaction();

            try
            {
                // Voegt een koppeling toe aan OwnerItems als deze nog niet bestaat.
                string insertOwnerItemQuery = @"
                    IF NOT EXISTS (
                        SELECT 1
                        FROM OwnerItems
                        WHERE OwnerId = @OwnerId AND ItemId = @ItemId
                    )
                    BEGIN
                        INSERT INTO OwnerItems (OwnerId, ItemId)
                        VALUES (@OwnerId, @ItemId);
                    END
                ";

                using SqlCommand insertCommand = new SqlCommand(insertOwnerItemQuery, connection, transaction);
                insertCommand.Parameters.AddWithValue("@OwnerId", Owner.Id);
                insertCommand.Parameters.AddWithValue("@ItemId", SelectedItemId);
                insertCommand.ExecuteNonQuery();

                // Werkt ook de OwnerId in de Items tabel bij.
                string updateItemOwnerQuery = @"
                    UPDATE Items
                    SET OwnerId = @OwnerId,
                        UpdatedAt = GETDATE()
                    WHERE Id = @ItemId;
                ";

                using SqlCommand updateItemCommand = new SqlCommand(updateItemOwnerQuery, connection, transaction);
                updateItemCommand.Parameters.AddWithValue("@OwnerId", Owner.Id);
                updateItemCommand.Parameters.AddWithValue("@ItemId", SelectedItemId);
                updateItemCommand.ExecuteNonQuery();

                // Werkt het ItemCount veld van de eigenaar bij.
                UpdateOwnerItemCount(connection, transaction, Owner.Id);

                // Bevestigt alle databasewijzigingen.
                transaction.Commit();

                TempData["ToastMessage"] = "Item succesvol gekoppeld aan eigenaar.";
                TempData["ToastType"] = "success";

                return RedirectToPage("/Owners/Edit", new { id = Owner.Id });
            }
            catch
            {
                // Bij een fout worden alle wijzigingen teruggedraaid.
                transaction.Rollback();

                TempData["ToastMessage"] = "Item kon niet worden gekoppeld.";
                TempData["ToastType"] = "danger";

                return RedirectToPage("/Owners/Edit", new { id = Owner.Id });
            }
        }

        // Wordt uitgevoerd wanneer een item wordt losgekoppeld van deze eigenaar.
        public IActionResult OnPostRemoveItem(int itemId)
        {
            string connectionString = _configuration.GetConnectionString("DefaultConnection")!;

            using SqlConnection connection = new SqlConnection(connectionString);
            connection.Open();

            // Transaction zorgt ervoor dat verwijderen en bijwerken samen veilig gebeuren.
            using SqlTransaction transaction = connection.BeginTransaction();

            try
            {
                // Verwijdert de koppeling tussen de eigenaar en het item.
                string deleteQuery = @"
                    DELETE FROM OwnerItems
                    WHERE OwnerId = @OwnerId AND ItemId = @ItemId;
                ";

                using SqlCommand deleteCommand = new SqlCommand(deleteQuery, connection, transaction);
                deleteCommand.Parameters.AddWithValue("@OwnerId", Owner.Id);
                deleteCommand.Parameters.AddWithValue("@ItemId", itemId);
                deleteCommand.ExecuteNonQuery();

                // Zet OwnerId opnieuw op de laatste gekoppelde eigenaar van dit item.
                // Als er geen eigenaar meer over is, wordt OwnerId automatisch NULL.
                string updateItemOwnerQuery = @"
                    UPDATE Items
                    SET OwnerId = (
                        SELECT TOP 1 OwnerId
                        FROM OwnerItems
                        WHERE ItemId = @ItemId
                        ORDER BY Id DESC
                    ),
                    UpdatedAt = GETDATE()
                    WHERE Id = @ItemId AND OwnerId = @OwnerId;
                ";

                using SqlCommand updateItemCommand = new SqlCommand(updateItemOwnerQuery, connection, transaction);
                updateItemCommand.Parameters.AddWithValue("@ItemId", itemId);
                updateItemCommand.Parameters.AddWithValue("@OwnerId", Owner.Id);
                updateItemCommand.ExecuteNonQuery();

                // Werkt het aantal gekoppelde items van de eigenaar opnieuw bij.
                UpdateOwnerItemCount(connection, transaction, Owner.Id);

                // Bevestigt alle wijzigingen.
                transaction.Commit();

                TempData["ToastMessage"] = "Item is losgekoppeld van eigenaar.";
                TempData["ToastType"] = "danger";

                return RedirectToPage("/Owners/Edit", new { id = Owner.Id });
            }
            catch
            {
                // Bij een fout worden alle wijzigingen teruggedraaid.
                transaction.Rollback();

                TempData["ToastMessage"] = "Item kon niet worden losgekoppeld.";
                TempData["ToastType"] = "danger";

                return RedirectToPage("/Owners/Edit", new { id = Owner.Id });
            }
        }

        // Laadt de gegevens van één eigenaar uit de database.
        private bool LoadOwner(SqlConnection connection, int id)
        {
            string query = @"
                SELECT Id, Name, Email, ContactType, ItemCount, Status
                FROM Owners
                WHERE Id = @Id;
            ";

            using SqlCommand command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Id", id);

            using SqlDataReader reader = command.ExecuteReader();

            // Geeft false terug als de eigenaar niet bestaat.
            if (!reader.Read())
            {
                return false;
            }

            // Vult het formuliermodel met gegevens uit de database.
            Owner = new EditOwnerInputModel
            {
                Id = Convert.ToInt32(reader["Id"]),
                Name = reader["Name"].ToString() ?? "",
                Email = reader["Email"].ToString() ?? "",
                ContactType = reader["ContactType"].ToString() ?? "E-mail",
                ItemCount = Convert.ToInt32(reader["ItemCount"]),
                Status = reader["Status"].ToString() ?? "Actief"
            };

            return true;
        }

        // Laadt alle items die aan deze eigenaar gekoppeld zijn.
        private void LoadOwnerItems(SqlConnection connection, int ownerId)
        {
            OwnerItems.Clear();

            string query = @"
                SELECT 
                    i.Id,
                    i.Name
                FROM OwnerItems oi
                INNER JOIN Items i ON oi.ItemId = i.Id
                WHERE oi.OwnerId = @OwnerId
                ORDER BY i.Name;
            ";

            using SqlCommand command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@OwnerId", ownerId);

            using SqlDataReader reader = command.ExecuteReader();

            while (reader.Read())
            {
                OwnerItems.Add(new OwnerItemViewModel
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    Name = reader["Name"].ToString() ?? ""
                });
            }
        }

        // Laadt alle items die in de dropdown getoond kunnen worden.
        private void LoadAvailableItems(SqlConnection connection)
        {
            AvailableItems.Clear();

            string query = @"
                SELECT 
                    Id,
                    Name
                FROM Items
                ORDER BY Name;
            ";

            using SqlCommand command = new SqlCommand(query, connection);

            using SqlDataReader reader = command.ExecuteReader();

            while (reader.Read())
            {
                AvailableItems.Add(new AvailableItemViewModel
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    Name = reader["Name"].ToString() ?? ""
                });
            }
        }

        // Werkt het ItemCount veld van de eigenaar bij zonder transaction.
        private void UpdateOwnerItemCount(SqlConnection connection, int ownerId)
        {
            string query = @"
                UPDATE Owners
                SET ItemCount = (
                    SELECT COUNT(*)
                    FROM OwnerItems
                    WHERE OwnerId = @OwnerId
                )
                WHERE Id = @OwnerId;
            ";

            using SqlCommand command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@OwnerId", ownerId);

            command.ExecuteNonQuery();
        }

        // Werkt het ItemCount veld van de eigenaar bij binnen een transaction.
        private void UpdateOwnerItemCount(SqlConnection connection, SqlTransaction transaction, int ownerId)
        {
            string query = @"
                UPDATE Owners
                SET ItemCount = (
                    SELECT COUNT(*)
                    FROM OwnerItems
                    WHERE OwnerId = @OwnerId
                )
                WHERE Id = @OwnerId;
            ";

            using SqlCommand command = new SqlCommand(query, connection, transaction);
            command.Parameters.AddWithValue("@OwnerId", ownerId);

            command.ExecuteNonQuery();
        }

        // Laadt opnieuw de gegevens die nodig zijn wanneer validatie faalt.
        private void ReloadPageData()
        {
            string connectionString = _configuration.GetConnectionString("DefaultConnection")!;

            using SqlConnection connection = new SqlConnection(connectionString);
            connection.Open();

            LoadOwnerItems(connection, Owner.Id);
            LoadAvailableItems(connection);
        }
    }

    // InputModel voor het bewerken van een eigenaar.
    public class EditOwnerInputModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Naam is verplicht.")]
        [StringLength(100)]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "E-mail is verplicht.")]
        [EmailAddress(ErrorMessage = "Vul een geldig e-mailadres in.")]
        public string Email { get; set; } = "";

        public string ContactType { get; set; } = "E-mail";

        [Range(0, 999)]
        public int ItemCount { get; set; }

        public string Status { get; set; } = "Actief";
    }

    // ViewModel voor items die al gekoppeld zijn aan de eigenaar.
    public class OwnerItemViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";
    }

    // ViewModel voor items die in de dropdown getoond worden.
    public class AvailableItemViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";
    }
}