using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace CollectorHub.Pages.Dashboard
{
    public class IndexModel : PageModel
    {
        // IConfiguration wordt gebruikt om de database connection string uit appsettings.json te lezen.
        private readonly IConfiguration _configuration;

        public IndexModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // Statistieken die op het dashboard worden weergegeven.
        public int TotalItems { get; set; }
        public int TotalOwners { get; set; }
        public int TotalConditions { get; set; }
        public int TotalNotes { get; set; }
        public int TotalPhotos { get; set; }
        public int ItemsWithoutOwner { get; set; }
        public int ItemsWithoutCondition { get; set; }

        // Lijst met recent toegevoegde items.
        public List<DashboardItemViewModel> RecentItems { get; set; } = new();

        public void OnGet()
        {
            // Haalt de database connection string op uit appsettings.json.
            string connectionString = _configuration.GetConnectionString("DefaultConnection")!;

            // Maakt verbinding met de SQL Server database.
            using SqlConnection connection = new SqlConnection(connectionString);
            connection.Open();

            // Haalt de totale aantallen op voor de dashboardstatistieken.
            TotalItems = GetCount(connection, "SELECT COUNT(*) FROM Items;");
            TotalOwners = GetCount(connection, "SELECT COUNT(*) FROM Owners;");
            TotalConditions = GetCount(connection, "SELECT COUNT(*) FROM Conditions;");
            TotalNotes = GetCount(connection, "SELECT COUNT(*) FROM Notes;");
            TotalPhotos = GetCount(connection, "SELECT COUNT(*) FROM Photos;");

            // Items zonder eigenaar zijn items die niet gekoppeld zijn via de OwnerItems tabel.
            ItemsWithoutOwner = GetCount(connection, @"
                SELECT COUNT(*)
                FROM Items i
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM OwnerItems oi
                    WHERE oi.ItemId = i.Id
                );
            ");

            // Telt hoeveel items geen conditie hebben.
            ItemsWithoutCondition = GetCount(connection, @"
                SELECT COUNT(*) 
                FROM Items 
                WHERE ConditionId IS NULL;
            ");

            // Laadt de laatst toegevoegde items voor het dashboard.
            LoadRecentItems(connection);
        }

        // Voert een COUNT-query uit en geeft het resultaat terug als integer.
        private static int GetCount(SqlConnection connection, string query)
        {
            using SqlCommand command = new SqlCommand(query, connection);

            object? result = command.ExecuteScalar();

            // Als de query geen resultaat teruggeeft, wordt 0 gebruikt.
            if (result == null || result == DBNull.Value)
            {
                return 0;
            }

            return Convert.ToInt32(result);
        }

        // Haalt de 6 meest recent toegevoegde items op uit de database.
        private void LoadRecentItems(SqlConnection connection)
        {
            string query = @"
                SELECT TOP 6 Id, Name
                FROM Items
                ORDER BY Id DESC;
            ";

            using SqlCommand command = new SqlCommand(query, connection);

            using SqlDataReader reader = command.ExecuteReader();

            // Leest de database-resultaten en voegt ze toe aan de RecentItems lijst.
            while (reader.Read())
            {
                RecentItems.Add(new DashboardItemViewModel
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    Name = reader["Name"].ToString() ?? ""
                });
            }
        }
    }

    // ViewModel voor items die op het dashboard worden getoond.
    public class DashboardItemViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";
    }
}