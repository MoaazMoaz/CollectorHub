using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace CollectorHub.Pages.Owners
{
    public class IndexModel : PageModel
    {

        private readonly IConfiguration _configuration;

        public IndexModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // Lijst met eigenaren die op de Index-pagina worden getoond.
        public List<OwnerListItemViewModel> Owners { get; set; } = new();

        // Filterwaarde uit de URL, bijvoorbeeld: all, active, withitems of withoutitems.
        [BindProperty(SupportsGet = true)]
        public string Filter { get; set; } = "all";

        public int TotalOwners { get; set; }

        public int ActiveOwners { get; set; }

        public int TotalLinkedItems { get; set; }

        public int OwnersWithoutItems { get; set; }

        // Wordt uitgevoerd wanneer de pagina wordt geopend.
        public void OnGet()
        {
            // Haalt de database connection string op uit appsettings.json.
            string connectionString = _configuration.GetConnectionString("DefaultConnection")!;

            // Maakt verbinding met de SQL Server database.
            using SqlConnection connection = new SqlConnection(connectionString);
            connection.Open();

            // Laadt eerst de statistieken, daarna de eigenaren en hun gekoppelde items.
            LoadStats(connection);
            LoadOwners(connection, Filter);
            LoadOwnerItems(connection);
        }

        // Laadt de statistieken voor de kaarten bovenaan de pagina.
        private void LoadStats(SqlConnection connection)
        {
            // Telt alle eigenaren.
            TotalOwners = GetCount(connection, @"
                SELECT COUNT(*)
                FROM Owners;
            ");

            // Telt alleen eigenaren met status Actief.
            ActiveOwners = GetCount(connection, @"
                SELECT COUNT(*)
                FROM Owners
                WHERE Status = 'Actief';
            ");

            // Telt alle koppelingen tussen eigenaren en items.
            TotalLinkedItems = GetCount(connection, @"
                SELECT COUNT(*)
                FROM OwnerItems;
            ");

            // Telt eigenaren die geen gekoppelde items hebben.
            OwnersWithoutItems = GetCount(connection, @"
                SELECT COUNT(*)
                FROM Owners o
                LEFT JOIN OwnerItems oi ON o.Id = oi.OwnerId
                WHERE oi.ItemId IS NULL;
            ");
        }

        // Laadt de eigenaren op basis van de gekozen filter.
        private void LoadOwners(SqlConnection connection, string filter)
        {
            Owners.Clear();

            // Basisquery voor het ophalen van eigenaren met het aantal gekoppelde items.
            string query = @"
                SELECT 
                    o.Id,
                    o.Name,
                    o.Email,
                    o.ContactType,
                    o.Status,
                    COUNT(oi.ItemId) AS ItemCount
                FROM Owners o
                LEFT JOIN OwnerItems oi ON o.Id = oi.OwnerId
            ";

            string whereClause = "";
            string havingClause = "";

            // Bepaalt welke filter op de query wordt toegepast.
            switch ((filter ?? "all").ToLower())
            {
                case "active":
                    // Toont alleen actieve eigenaren.
                    whereClause = " WHERE o.Status = 'Actief' ";
                    break;

                case "withitems":
                    // Toont alleen eigenaren met één of meer gekoppelde items.
                    havingClause = " HAVING COUNT(oi.ItemId) > 0 ";
                    break;

                case "withoutitems":
                    // Toont alleen eigenaren zonder gekoppelde items.
                    havingClause = " HAVING COUNT(oi.ItemId) = 0 ";
                    break;

                default:
                    // Geen extra filter, toont alle eigenaren.
                    break;
            }

            // Maakt de uiteindelijke query af met GROUP BY, filter en sortering.
            query += whereClause + @"
                GROUP BY 
                    o.Id,
                    o.Name,
                    o.Email,
                    o.ContactType,
                    o.Status
            " + havingClause + @"
                ORDER BY o.Name;
            ";

            using SqlCommand command = new SqlCommand(query, connection);

            using SqlDataReader reader = command.ExecuteReader();

            // Leest alle eigenaren uit de database en voegt ze toe aan de lijst.
            while (reader.Read())
            {
                string status = reader["Status"].ToString() ?? "Actief";

                Owners.Add(new OwnerListItemViewModel
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    Name = reader["Name"].ToString() ?? "",
                    Email = reader["Email"].ToString() ?? "",
                    ContactType = reader["ContactType"].ToString() ?? "E-mail",
                    Status = status,
                    ItemCount = Convert.ToInt32(reader["ItemCount"]),

                    // CSS-class voor de statusbadge.
                    StatusClass = GetStatusClass(status)
                });
            }
        }

        // Laadt de itemnamen die aan elke eigenaar gekoppeld zijn.
        private void LoadOwnerItems(SqlConnection connection)
        {
            // Als er geen eigenaren zijn, hoeft er niets geladen te worden.
            if (Owners.Count == 0)
            {
                return;
            }

            // Dictionary wordt gebruikt om snel de juiste eigenaar te vinden op basis van OwnerId.
            Dictionary<int, OwnerListItemViewModel> ownerDictionary =
                Owners.ToDictionary(owner => owner.Id, owner => owner);

            // Haalt alle gekoppelde itemnamen op uit OwnerItems en Items.
            string query = @"
                SELECT 
                    oi.OwnerId,
                    i.Name
                FROM OwnerItems oi
                INNER JOIN Items i ON oi.ItemId = i.Id
                ORDER BY i.Name;
            ";

            using SqlCommand command = new SqlCommand(query, connection);

            using SqlDataReader reader = command.ExecuteReader();

            // Voegt elk item toe aan de juiste eigenaar.
            while (reader.Read())
            {
                int ownerId = Convert.ToInt32(reader["OwnerId"]);
                string itemName = reader["Name"].ToString() ?? "";

                if (ownerDictionary.ContainsKey(ownerId))
                {
                    ownerDictionary[ownerId].ItemNames.Add(itemName);
                }
            }
        }

        // Voert een COUNT-query uit en geeft het resultaat terug als integer.
        private static int GetCount(SqlConnection connection, string query)
        {
            using SqlCommand command = new SqlCommand(query, connection);

            object? result = command.ExecuteScalar();

            // Als de database geen resultaat teruggeeft, wordt 0 gebruikt.
            if (result == null || result == DBNull.Value)
            {
                return 0;
            }

            return Convert.ToInt32(result);
        }

        // Geeft de juiste CSS-class terug voor de statusbadge.
        private static string GetStatusClass(string status)
        {
            return status switch
            {
                "Actief" => "status-actief",
                "Uitgeleend" => "status-uitgeleend",
                "Favoriet" => "status-favoriet",
                "Nieuw" => "status-nieuw",
                _ => "status-default"
            };
        }
    }

    // ViewModel voor één eigenaar in de lijst.
    public class OwnerListItemViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";

        public string Email { get; set; } = "";

        public string ContactType { get; set; } = "";

        public int ItemCount { get; set; }

        public string Status { get; set; } = "";

        public string StatusClass { get; set; } = "";

        // Lijst met namen van items die aan deze eigenaar gekoppeld zijn.
        public List<string> ItemNames { get; set; } = new();
    }
}