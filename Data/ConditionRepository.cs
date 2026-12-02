using CollectorHub.Models;
using Microsoft.Data.SqlClient;

namespace CollectorHub.Data
{
    public class ConditionRepository
    {
        private readonly Database _db;

        public ConditionRepository(Database db)
        {
            _db = db;
        }

        public List<Condition> GetAll()
        {
            var list = new List<Condition>();
            using var conn = _db.GetConnection();
            conn.Open();

            var cmd = new SqlCommand(
                "SELECT Id, Name, Description, CreatedAt, UpdatedAt FROM Conditions ORDER BY Name", conn);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new Condition
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Description = reader.IsDBNull(2) ? null : reader.GetString(2),
                    CreatedAt = reader.GetDateTime(3),
                    UpdatedAt = reader.GetDateTime(4)
                });
            }
            return list;
        }

        public Condition? GetById(int id)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            var cmd = new SqlCommand(
                "SELECT Id, Name, Description, CreatedAt, UpdatedAt FROM Conditions WHERE Id = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return new Condition
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Description = reader.IsDBNull(2) ? null : reader.GetString(2),
                    CreatedAt = reader.GetDateTime(3),
                    UpdatedAt = reader.GetDateTime(4)
                };
            }
            return null;
        }

        public void Create(Condition condition)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            var cmd = new SqlCommand(@"
                INSERT INTO Conditions (Name, Description, CreatedAt, UpdatedAt)
                VALUES (@Name, @Description, GETDATE(), GETDATE())", conn);

            cmd.Parameters.AddWithValue("@Name", condition.Name);
            cmd.Parameters.AddWithValue("@Description", (object?)condition.Description ?? DBNull.Value);
            cmd.ExecuteNonQuery();
        }

        public void Update(Condition condition)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            var cmd = new SqlCommand(@"
                UPDATE Conditions
                SET Name        = @Name,
                    Description = @Description,
                    UpdatedAt   = GETDATE()
                WHERE Id = @Id", conn);

            cmd.Parameters.AddWithValue("@Id", condition.Id);
            cmd.Parameters.AddWithValue("@Name", condition.Name);
            cmd.Parameters.AddWithValue("@Description", (object?)condition.Description ?? DBNull.Value);
            cmd.ExecuteNonQuery();
        }

        public void Delete(int id)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            var cmd = new SqlCommand("DELETE FROM Conditions WHERE Id = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            cmd.ExecuteNonQuery();
        }
    }
}
