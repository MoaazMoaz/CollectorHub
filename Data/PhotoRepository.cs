using CollectorHub.Models;
using Microsoft.Data.SqlClient;

namespace CollectorHub.Data
{
    public class PhotoRepository
    {
        private readonly Database _db;

        public PhotoRepository(Database db)
        {
            _db = db;
        }

        public List<Photo> GetAll()
        {
            var list = new List<Photo>();
            using var conn = _db.GetConnection();
            conn.Open();

            var cmd = new SqlCommand(@"
                SELECT p.Id, p.ItemId, p.FilePath, p.IsMain, p.CreatedAt, i.Name AS ItemName
                FROM Photos p
                JOIN Items i ON p.ItemId = i.Id
                ORDER BY p.CreatedAt DESC", conn);

            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(MapPhoto(r));
            return list;
        }

        public List<Photo> GetByItem(int itemId)
        {
            var list = new List<Photo>();
            using var conn = _db.GetConnection();
            conn.Open();

            var cmd = new SqlCommand(@"
                SELECT p.Id, p.ItemId, p.FilePath, p.IsMain, p.CreatedAt, i.Name AS ItemName
                FROM Photos p
                JOIN Items i ON p.ItemId = i.Id
                WHERE p.ItemId = @ItemId
                ORDER BY p.CreatedAt DESC", conn);

            cmd.Parameters.AddWithValue("@ItemId", itemId);
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(MapPhoto(r));
            return list;
        }

        public void Create(Photo photo)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            var cmd = new SqlCommand(@"
                INSERT INTO Photos (ItemId, FilePath, IsMain, CreatedAt)
                VALUES (@ItemId, @FilePath, @IsMain, GETDATE())", conn);

            cmd.Parameters.AddWithValue("@ItemId", photo.ItemId);
            cmd.Parameters.AddWithValue("@FilePath", photo.FilePath);
            cmd.Parameters.AddWithValue("@IsMain", photo.IsMain);
            cmd.ExecuteNonQuery();
        }

        public void SetMain(int id, int itemId)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            // First unset all IsMain for this item
            var reset = new SqlCommand("UPDATE Photos SET IsMain = 0 WHERE ItemId = @ItemId", conn);
            reset.Parameters.AddWithValue("@ItemId", itemId);
            reset.ExecuteNonQuery();

            // Then set the chosen one
            var set = new SqlCommand("UPDATE Photos SET IsMain = 1 WHERE Id = @Id", conn);
            set.Parameters.AddWithValue("@Id", id);
            set.ExecuteNonQuery();
        }

        public string? GetFilePath(int id)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            var cmd = new SqlCommand("SELECT FilePath FROM Photos WHERE Id = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            return cmd.ExecuteScalar() as string;
        }

        public void Delete(int id)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            var cmd = new SqlCommand("DELETE FROM Photos WHERE Id = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            cmd.ExecuteNonQuery();
        }


        public void Update(Photo photo)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            var cmd = new SqlCommand(@"
                UPDATE Photos 
                SET ItemId = @ItemId, 
                    FilePath = @FilePath, 
                    IsMain = @IsMain 
                WHERE Id = @Id", conn);

            cmd.Parameters.AddWithValue("@ItemId", photo.ItemId);
            cmd.Parameters.AddWithValue("@FilePath", photo.FilePath);
            cmd.Parameters.AddWithValue("@IsMain", photo.IsMain);
            cmd.Parameters.AddWithValue("@Id", photo.Id);

            cmd.ExecuteNonQuery();
        }

        private static Photo MapPhoto(SqlDataReader r) => new Photo
        {
            Id = r.GetInt32(0),
            ItemId = r.GetInt32(1),
            FilePath = r.GetString(2),
            IsMain = r.GetBoolean(3),
            CreatedAt = r.GetDateTime(4),
            ItemName = r.GetString(5),
        };
    }
}
