using Npgsql;
using System;
using System.Collections.Generic;

public class DatabaseService
{
    private readonly string connectionString = "Host=localhost;Port=5432;Database=Lesson_Planer;Username=postgres;Password=K121212k12!";

    public List<Lesson> GetLessons()
    {
        var lessons = new List<Lesson>();
        using (var conn = new NpgsqlConnection(connectionString))
        {
            conn.Open();
            var cmd = new NpgsqlCommand("SELECT * FROM Lessons", conn);
            var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                lessons.Add(new Lesson
                {
                    Id = reader.GetInt32(0),
                    DateTime = reader.GetDateTime(1),
                    StudentName = reader.GetString(2),
                    Price = reader.GetDecimal(3),
                    IsPaid = reader.GetBoolean(4)
                });
                
            }
        }
        return lessons;
    }

    public void AddLesson(Lesson lesson)
    {
        var conn = new NpgsqlConnection(connectionString);
        conn.Open();
        var cmd = new NpgsqlCommand("INSERT INTO Lessons (DateTime, StudentName, Price, IsPaid) VALUES (@dt, @sn, @p, @ip)", conn);
        cmd.Parameters.AddWithValue("dt", lesson.DateTime);
        cmd.Parameters.AddWithValue("sn", lesson.StudentName);
        cmd.Parameters.AddWithValue("p", lesson.Price);
        cmd.Parameters.AddWithValue("ip", lesson.IsPaid);
        cmd.ExecuteNonQuery();
    }

    public void UpdateLessonPayment(int id, bool isPaid)
    {
        var conn = new NpgsqlConnection(connectionString); 
        conn.Open();
        var cmd = new NpgsqlCommand("UPDATE Lessons SET IsPaid = @ip WHERE Id = @id", conn);
        cmd.Parameters.AddWithValue("ip", isPaid);
        cmd.Parameters.AddWithValue("id", id);
        cmd.ExecuteNonQuery();
    }

    public decimal GetIncome(DateTime startDate)
    {
        var conn = new NpgsqlConnection(connectionString);
        conn.Open();
        var cmd = new NpgsqlCommand("SELECT SUM(Price) FROM Lessons WHERE DateTime >= @start AND IsPaid = true", conn);
        cmd.Parameters.AddWithValue("start", startDate);
        var result = cmd.ExecuteScalar();
        return result is DBNull ? 0 : Convert.ToDecimal(result); 
    }

    public void PayForMonth(string studentName, DateTime monthStart, DateTime monthEnd)
    {
        var conn = new NpgsqlConnection(connectionString);
        conn.Open();
        var cmd = new NpgsqlCommand("UPDATE Lessons SET IsPaid = true WHERE StudentName = @sn AND DateTime BETWEEN @start AND @end", conn);
        cmd.Parameters.AddWithValue("sn", studentName);
        cmd.Parameters.AddWithValue("start", monthStart);
        cmd.Parameters.AddWithValue("end", monthEnd);
        cmd.ExecuteNonQuery();
    }
}