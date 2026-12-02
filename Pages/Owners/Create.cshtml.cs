using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using System.ComponentModel.DataAnnotations;

namespace CollectorHub.Pages.Owners
{
    public class CreateModel : PageModel
    {
        // IConfiguration wordt gebruikt om de connection string uit appsettings.json op te halen.
        private readonly IConfiguration _configuration;

        public CreateModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // BindProperty zorgt ervoor dat de formuliergegevens automatisch worden gekoppeld aan dit model.
        [BindProperty]
        public OwnerInputModel Owner { get; set; } = new();

        // Wordt uitgevoerd wanneer de pagina voor het eerst wordt geopend.
        public void OnGet()
        {
        }

        // Wordt uitgevoerd wanneer het formulier wordt verzonden.
        public IActionResult OnPost()
        {
            // Controleert of alle validatieregels correct zijn ingevuld.
            if (!ModelState.IsValid)
            {
                return Page();
            }

            // Haalt de database connection string op uit appsettings.json.
            string connectionString = _configuration.GetConnectionString("DefaultConnection")!;

            // Maakt een nieuwe verbinding met de SQL Server database.
            using SqlConnection connection = new SqlConnection(connectionString);

            // SQL-query om een nieuwe eigenaar toe te voegen aan de Owners tabel.
            // ItemCount begint standaard op 0, omdat de eigenaar nog geen gekoppelde items heeft.
            string query = @"
                INSERT INTO Owners (Name, Email, ContactType, ItemCount, Status)
                VALUES (@Name, @Email, @ContactType, 0, @Status);
            ";

            using SqlCommand command = new SqlCommand(query, connection);

            // Parameters voorkomen SQL-injection en vullen de waarden uit het formulier in.
            command.Parameters.AddWithValue("@Name", Owner.Name);
            command.Parameters.AddWithValue("@Email", Owner.Email);
            command.Parameters.AddWithValue("@ContactType", Owner.ContactType);
            command.Parameters.AddWithValue("@Status", Owner.Status);

            // Opent de databaseverbinding.
            connection.Open();

            // Voert de INSERT-query uit en geeft terug hoeveel rijen zijn toegevoegd.
            int affectedRows = command.ExecuteNonQuery();

            // Als er geen rij is toegevoegd, wordt er een foutmelding getoond.
            if (affectedRows == 0)
            {
                TempData["ToastMessage"] = "Eigenaar kon niet worden toegevoegd.";
                TempData["ToastType"] = "danger";

                return RedirectToPage("/Owners/Index");
            }

            // Succesmelding wanneer de eigenaar goed is toegevoegd.
            TempData["ToastMessage"] = "Eigenaar succesvol toegevoegd.";
            TempData["ToastType"] = "success";

            // Na het opslaan gaat de gebruiker terug naar de eigenarenlijst.
            return RedirectToPage("/Owners/Index");
        }
    }

    // InputModel voor het formulier waarmee een nieuwe eigenaar wordt aangemaakt.
    public class OwnerInputModel
    {
        // Naam is verplicht en mag maximaal 100 tekens bevatten.
        [Required(ErrorMessage = "Naam is verplicht.")]
        [StringLength(100)]
        public string Name { get; set; } = "";

        // E-mail is verplicht en moet een geldig e-mailadres zijn.
        [Required(ErrorMessage = "E-mail is verplicht.")]
        [EmailAddress(ErrorMessage = "Vul een geldig e-mailadres in.")]
        public string Email { get; set; } = "";

        // Standaard contacttype is E-mail.
        public string ContactType { get; set; } = "E-mail";

        // Standaard status is Actief.
        public string Status { get; set; } = "Actief";
    }
}