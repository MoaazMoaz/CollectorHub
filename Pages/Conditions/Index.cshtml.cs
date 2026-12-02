using CollectorHub.Data;
using CollectorHub.Models;
using CollectorHub.Pages.Dashboard;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using System.Security.Cryptography.X509Certificates;

namespace CollectorHub.Pages.Conditions
{
    public class IndexModel : PageModel
    {
        private readonly IConfiguration _configuration;

        public IndexModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public List<ConditionViewModel> Conditions { get; set; } = new();
        public Dictionary<int, int> AantalPerConditie { get; set; } = new();
        public int TotaalItemsGekoppeld { get; set; }

        public void OnGet()
        {
            string connectionString = _configuration.GetConnectionString("DefaultConnection")!;

            using SqlConnection connection = new SqlConnection(connectionString);

            string query = @"
                SELECT c.Id, c.Name, c.Description, c.CreatedAt, c.UpdatedAt, COUNT(i.Id) AS ItemCount
                FROM Conditions c
                LEFT JOIN Items i ON i.ConditionId = c.Id
                GROUP BY c.Id, c.Name, c.Description, c.CreatedAt, c.UpdatedAt
                ORDER BY c.Name;
            ";

            using SqlCommand command = new SqlCommand(query, connection);
            connection.Open();

            using SqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                int id = reader.GetInt32(0);
                int itemCount = reader.GetInt32(5);

                Conditions.Add(new ConditionViewModel
                {
                    Id = id,
                    Name = reader.GetString(1),
                    Description = reader.IsDBNull(2) ? null : reader.GetString(2),
                    CreatedAt = reader.GetDateTime(3),
                    UpdatedAt = reader.GetDateTime(4),
                    ItemCount = itemCount
                });

                AantalPerConditie[id] = itemCount;
            }

            TotaalItemsGekoppeld = AantalPerConditie.Values.Sum();
        }
        public List<ItemViewModel> ItemVoorConditie { get; set; } = new();
        public int GeselecteerdeConditieId { get; set; }

        public string? ZoekTerm { get; set; }

        public void OnGetItems(int conditieId, string? zoek = null)
        {
            GeselecteerdeConditieId = conditieId;
            ZoekTerm = zoek;
            OnGet();
            string connectionString = _configuration.GetConnectionString("DefaultConnection")!;
            using SqlConnection connection = new SqlConnection(connectionString);
            string query = @"
            SELECT i.Id, i.Name, i.ConditionId
            FROM Items i
            WHERE i.ConditionId = @ConditionId
            ORDER BY i.Name;
        ";
            using SqlCommand command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@ConditionId", conditieId);
            connection.Open();
            using SqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                ItemVoorConditie.Add(new ItemViewModel
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    ConditionId = reader.IsDBNull(2) ? null : reader.GetInt32(2),
                });
            }

            if (!string.IsNullOrWhiteSpace(zoek))
            {
                ItemVoorConditie = ItemVoorConditie
                    .Where(i => i.Name.ToLower().Contains(zoek.ToLower()))
                    .ToList();
            }
        }

        public IActionResult OnPostChangeCondition(int itemId, int newConditionId, int cuurentConditionId)
        {
            string connectionString = _configuration.GetConnectionString("DefaultConnection")!;
            using SqlConnection connection = new SqlConnection(connectionString);
            string query = @"
                UPDATE Items
                SET ConditionId = @NewConditionId, UpdatedAt = @UpdatedAt
                WHERE Id = @ItemId;
            ";
            using SqlCommand command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@NewConditionId", newConditionId);
            command.Parameters.AddWithValue("@UpdatedAt", DateTime.Now);
            command.Parameters.AddWithValue("@ItemId", itemId);
            connection.Open();
            command.ExecuteNonQuery();
            return RedirectToPage();
        }

        public IActionResult OnGetZoek(string naam)
        {
            if (string.IsNullOrWhiteSpace(naam)) return RedirectToPage();

            string connectionString = _configuration.GetConnectionString("DefaultConnection")!;
            using SqlConnection connection = new SqlConnection(connectionString);
            string query = @"
                    SELECT i.ConditionId
                    FROM Items i
                    WHERE i.Name LIKE @Naam
                    AND i.ConditionId IS NOT NULL
                ";
            using SqlCommand command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Naam", "%" + naam + "%");
            connection.Open();
            using SqlDataReader reader = command.ExecuteReader();
            if (reader.Read())
            {
                var condId = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
                return RedirectToPage(new { handler = "Items", conditieId = condId, zoek = naam });
            }
            TempData["Error"] = $"'{naam}' niet gevonden in de verzameling.";
            return RedirectToPage();
        }

        public class ConditionViewModel : Condition
        {
            public int ItemCount { get; set; }
        }
        public class ItemViewModel
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public int? ConditionId { get; set; }
        }
    }
}
