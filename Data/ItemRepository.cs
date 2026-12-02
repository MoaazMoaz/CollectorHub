using CollectorHub.Models;
using Microsoft.Data.SqlClient;
using Verzamelaars_App.Models;

namespace CollectorHub.Data
{
    public class ItemRepository
    {
        private readonly Database _db;

        public ItemRepository(Database db)
        {
            _db = db;
        }

        public List<Item> GetAll()
        {
            var list = new List<Item>();
            using var conn = _db.GetConnection();
            conn.Open();

            var cmd = new SqlCommand(@"
                SELECT i.Id, i.Name, i.Platform, i.Genre,
                       i.OwnerId, i.ConditionId, i.CreatedAt, i.UpdatedAt,
                       o.Name AS OwnerName, c.Name AS ConditionName,
                       p.FilePath AS PhotoUrl
                FROM Items i
                LEFT JOIN Owners     o ON i.OwnerId     = o.Id
                LEFT JOIN Conditions c ON i.ConditionId = c.Id
                LEFT JOIN Photos     p ON p.ItemId      = i.Id AND p.IsMain = 1
                ORDER BY i.Name", conn);

            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(MapItem(r));
            return list;
        }

        public List<Item> GetByConditie(int conditieId)
        {
            var list = new List<Item>();
            using var conn = _db.GetConnection();
            conn.Open();

            var cmd = new SqlCommand(@"
                SELECT i.Id, i.Name, i.Platform, i.Genre,
                       i.OwnerId, i.ConditionId, i.CreatedAt, i.UpdatedAt,
                       o.Name AS OwnerName, c.Name AS ConditionName,
                       p.FilePath AS PhotoUrl
                FROM Items i
                LEFT JOIN Owners     o ON i.OwnerId     = o.Id
                LEFT JOIN Conditions c ON i.ConditionId = c.Id
                LEFT JOIN Photos     p ON p.ItemId      = i.Id AND p.IsMain = 1
                WHERE i.ConditionId = @ConditionId
                ORDER BY i.Name", conn);

            cmd.Parameters.AddWithValue("@ConditionId", conditieId);
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(MapItem(r));
            return list;
        }

        public Item? GetById(int id)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            var cmd = new SqlCommand(@"
                SELECT i.Id, i.Name, i.Platform, i.Genre,
                       i.OwnerId, i.ConditionId, i.CreatedAt, i.UpdatedAt,
                       o.Name AS OwnerName, c.Name AS ConditionName,
                       p.FilePath AS PhotoUrl
                FROM Items i
                LEFT JOIN Owners     o ON i.OwnerId     = o.Id
                LEFT JOIN Conditions c ON i.ConditionId = c.Id
                LEFT JOIN Photos     p ON p.ItemId      = i.Id AND p.IsMain = 1
                WHERE i.Id = @Id", conn);

            cmd.Parameters.AddWithValue("@Id", id);
            using var r = cmd.ExecuteReader();
            return r.Read() ? MapItem(r) : null;
        }

        public void Create(Item item)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            var cmd = new SqlCommand(@"
                INSERT INTO Items (Name, Platform, Genre,
                                   OwnerId, ConditionId, CreatedAt, UpdatedAt)
                VALUES (@Name, @Platform, @Genre,
                        @OwnerId, @ConditionId, GETDATE(), GETDATE())", conn);

            cmd.Parameters.AddWithValue("@Name", item.Name);
            cmd.Parameters.AddWithValue("@Platform", item.Platform);
            cmd.Parameters.AddWithValue("@Genre", (object?)item.Genre ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@OwnerId", (object?)item.OwnerId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@ConditionId", (object?)item.ConditionId ?? DBNull.Value);
            

            cmd.ExecuteNonQuery();
        }

        public void Update(Item item)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            var cmd = new SqlCommand(@"
                UPDATE Items
                SET Name        = @Name,
                    Platform    = @Platform,
                    Genre       = @Genre,
                    OwnerId     = @OwnerId,
                    ConditionId = @ConditionId,
                    UpdatedAt   = GETDATE()
                WHERE Id = @Id", conn);

            cmd.Parameters.AddWithValue("@Id", item.Id);
            cmd.Parameters.AddWithValue("@Name", item.Name);
            cmd.Parameters.AddWithValue("@Platform", item.Platform);
            cmd.Parameters.AddWithValue("@Genre", (object?)item.Genre ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@OwnerId", (object?)item.OwnerId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@ConditionId", (object?)item.ConditionId ?? DBNull.Value);
            cmd.ExecuteNonQuery();
        }

        public void Delete(int id)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            var cmd = new SqlCommand("DELETE FROM Items WHERE Id = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            cmd.ExecuteNonQuery();
        }

        private static Item MapItem(SqlDataReader r) => new Item
        {
            Id = r.GetInt32(0),
            Name = r.IsDBNull(1) ? "" : r.GetString(1),
            Platform = r.IsDBNull(2) ? "" : r.GetString(2),
            Genre = r.IsDBNull(3) ? "" : r.GetString(3),
            OwnerId = r.IsDBNull(4) ? null : r.GetInt32(4),
            ConditionId = r.IsDBNull(5) ? null : r.GetInt32(5),
            CreatedAt = r.GetDateTime(6),
            UpdatedAt = r.GetDateTime(7),
            OwnerName = r.IsDBNull(8) ? null : r.GetString(8),
            ConditionName = r.IsDBNull(9) ? null : r.GetString(9),
            PhotoUrl = r.IsDBNull(10) ? null : r.GetString(10),
        };
    }
}