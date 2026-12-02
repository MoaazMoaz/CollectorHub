using CollectorHub.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Verzamelaars_App.Models;

namespace Verzamelaars_App.Pages.Items
{
    public class IndexModel : PageModel
    {
        private readonly Database _db;

        public IndexModel(Database db)
        {
            _db = db;
        }

        public List<Item> Items { get; set; } = new();
        public List<string> GameNames { get; set; } = new();

        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
        public int TotalItems { get; set; }
        public int TotalNotes { get; set; }

        public string Search { get; set; } = "";
        public string PlatformFilter { get; set; } = "";
        public string GenreFilter { get; set; } = "";
        public string ConditionFilter { get; set; } = "";

        private const int PageSize = 50;

        public void OnGet(
            string search = "",
            string platformFilter = "",
            string genreFilter = "",
            string conditionFilter = "",
            int pageNumber = 1)
        {
            Search = search ?? "";
            PlatformFilter = platformFilter ?? "";
            GenreFilter = genreFilter ?? "";
            ConditionFilter = conditionFilter ?? "";

            CurrentPage = pageNumber < 1 ? 1 : pageNumber;

            using var conn = _db.GetConnection();
            conn.Open();

            LoadGameNames(conn);
            LoadTotalNotes(conn);

            string where = @"
                WHERE (@Search = '' OR i.Name LIKE '%' + @Search + '%')
                AND (@PlatformFilter = '' OR i.Platform = @PlatformFilter)
                AND (@GenreFilter = '' OR i.Genre = @GenreFilter)
                AND (@ConditionFilter = '' OR c.Name = @ConditionFilter)
            ";

            var countCmd = new SqlCommand($@"
                SELECT COUNT(*)
                FROM Items i
                LEFT JOIN Conditions c ON i.ConditionId = c.Id
                {where}", conn);

            AddFilterParameters(countCmd);

            TotalItems = Convert.ToInt32(countCmd.ExecuteScalar());
            TotalPages = (int)Math.Ceiling(TotalItems / (double)PageSize);

            if (TotalPages == 0)
                TotalPages = 1;

            if (CurrentPage > TotalPages)
                CurrentPage = TotalPages;

            int offset = (CurrentPage - 1) * PageSize;

            var cmd = new SqlCommand($@"
                SELECT 
                    i.Id,
                    i.Name,
                    i.Platform,
                    i.Genre,
                    i.ConditionId,
                    c.Name AS ConditionName,
                    p.FilePath AS PhotoUrl
                FROM Items i
                LEFT JOIN Conditions c ON i.ConditionId = c.Id
                OUTER APPLY (
                    SELECT TOP 1 FilePath
                    FROM Photos
                    WHERE ItemId = i.Id
                    ORDER BY Id DESC
                ) p
                {where}
                ORDER BY i.Name
                OFFSET @Offset ROWS
                FETCH NEXT @PageSize ROWS ONLY", conn);

            AddFilterParameters(cmd);
            cmd.Parameters.AddWithValue("@Offset", offset);
            cmd.Parameters.AddWithValue("@PageSize", PageSize);

            using var r = cmd.ExecuteReader();

            while (r.Read())
            {
                Items.Add(new Item
                {
                    Id = r.GetInt32(0),
                    Name = r.IsDBNull(1) ? "" : r.GetString(1),
                    Platform = r.IsDBNull(2) ? "" : r.GetString(2),
                    Genre = r.IsDBNull(3) ? "" : r.GetString(3),
                    ConditionId = r.IsDBNull(4) ? null : r.GetInt32(4),
                    ConditionName = r.IsDBNull(5) ? null : r.GetString(5),
                    PhotoUrl = r.IsDBNull(6) ? null : r.GetString(6)
                });
            }
        }

        private void LoadGameNames(SqlConnection conn)
        {
            var cmd = new SqlCommand(@"
                SELECT Name
                FROM Items
                WHERE Name IS NOT NULL
                ORDER BY Name", conn);

            using var r = cmd.ExecuteReader();

            while (r.Read())
            {
                GameNames.Add(r.GetString(0));
            }
        }

        private void LoadTotalNotes(SqlConnection conn)
        {
            var cmd = new SqlCommand(@"
                SELECT COUNT(*)
                FROM Notes", conn);

            TotalNotes = Convert.ToInt32(cmd.ExecuteScalar());
        }

        private void AddFilterParameters(SqlCommand cmd)
        {
            cmd.Parameters.AddWithValue("@Search", Search);
            cmd.Parameters.AddWithValue("@PlatformFilter", PlatformFilter);
            cmd.Parameters.AddWithValue("@GenreFilter", GenreFilter);
            cmd.Parameters.AddWithValue("@ConditionFilter", ConditionFilter);
        }
    }
}