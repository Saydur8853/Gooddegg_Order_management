using GooddeggOrderManagement.Data;
using GooddeggOrderManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace GooddeggOrderManagement.Services;

public class AuthService
{
    private const string DefaultUsername = "saydur";
    private const string DefaultPin = "7532";

    public void InitializeAuthStorage()
    {
        using var db = new AppDbContext();

        db.Database.EnsureCreated();
        db.Database.ExecuteSqlRaw(
            "CREATE TABLE IF NOT EXISTS AppUsers (Id INTEGER PRIMARY KEY AUTOINCREMENT, Username TEXT NOT NULL, Pin TEXT NOT NULL, CreatedAt TEXT NOT NULL);");
        db.Database.ExecuteSqlRaw(
            "CREATE UNIQUE INDEX IF NOT EXISTS IX_AppUsers_Username ON AppUsers(Username);");

        if (db.AppUsers.Any())
        {
            return;
        }

        db.AppUsers.Add(new AppUser
        {
            Username = DefaultUsername,
            Pin = DefaultPin,
            CreatedAt = DateTime.Now
        });

        db.SaveChanges();
    }

    public bool ValidateCredentials(string username, string pin)
    {
        using var db = new AppDbContext();
        return db.AppUsers
            .AsNoTracking()
            .Any(x => x.Username.ToLower() == username.ToLower() && x.Pin == pin);
    }

    public List<AppUser> GetAllUsers()
    {
        using var db = new AppDbContext();
        return db.AppUsers
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .ToList();
    }

    public AppUser? GetUserByUsername(string username)
    {
        using var db = new AppDbContext();
        return db.AppUsers
            .AsNoTracking()
            .FirstOrDefault(x => x.Username.ToLower() == username.ToLower());
    }

    public (bool Success, string Message) AddUser(string username, string pin)
    {
        using var db = new AppDbContext();

        string normalizedUser = username.Trim();
        string normalizedPin = pin.Trim();

        bool exists = db.AppUsers.Any(x => x.Username.ToLower() == normalizedUser.ToLower());
        if (exists)
        {
            return (false, "Username already exists.");
        }

        db.AppUsers.Add(new AppUser
        {
            Username = normalizedUser,
            Pin = normalizedPin,
            CreatedAt = DateTime.Now
        });
        db.SaveChanges();
        return (true, "Profile created.");
    }

    public (bool Success, string Message) UpdateUser(int id, string username, string pin)
    {
        using var db = new AppDbContext();

        string normalizedUser = username.Trim();
        string normalizedPin = pin.Trim();

        AppUser? existing = db.AppUsers.FirstOrDefault(x => x.Id == id);
        if (existing is null)
        {
            return (false, "Profile not found.");
        }

        bool duplicate = db.AppUsers.Any(x => x.Id != id && x.Username.ToLower() == normalizedUser.ToLower());
        if (duplicate)
        {
            return (false, "Username already exists.");
        }

        existing.Username = normalizedUser;
        existing.Pin = normalizedPin;
        db.SaveChanges();

        return (true, "Profile updated.");
    }

    public (bool Success, string Message) DeleteUser(int id)
    {
        using var db = new AppDbContext();

        AppUser? existing = db.AppUsers.FirstOrDefault(x => x.Id == id);
        if (existing is null)
        {
            return (false, "Profile not found.");
        }

        int totalUsers = db.AppUsers.Count();
        if (totalUsers <= 1)
        {
            return (false, "At least one user must remain.");
        }

        db.AppUsers.Remove(existing);
        db.SaveChanges();
        return (true, "Profile deleted.");
    }
}
