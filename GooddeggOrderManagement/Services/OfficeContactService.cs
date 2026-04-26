using GooddeggOrderManagement.Data;
using GooddeggOrderManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace GooddeggOrderManagement.Services;

public class OfficeContactService
{
    public void InitializeDatabase()
    {
        using var db = new AppDbContext();
        db.Database.EnsureCreated();

        db.Database.ExecuteSqlRaw(
            "CREATE TABLE IF NOT EXISTS OfficeContacts (Id INTEGER PRIMARY KEY AUTOINCREMENT, Inventory TEXT NOT NULL, FullName TEXT NOT NULL, Email TEXT NOT NULL, OfficeAddress TEXT NOT NULL, OfficePhoneNumber TEXT NOT NULL, CreatedAt TEXT NOT NULL, UpdatedAt TEXT NOT NULL);");
        db.Database.ExecuteSqlRaw(
            "CREATE INDEX IF NOT EXISTS IX_OfficeContacts_Email ON OfficeContacts(Email);");
        db.Database.ExecuteSqlRaw(
            "CREATE INDEX IF NOT EXISTS IX_OfficeContacts_OfficePhoneNumber ON OfficeContacts(OfficePhoneNumber);");
    }

    public List<OfficeContact> GetAll()
    {
        using var db = new AppDbContext();
        return db.OfficeContacts
            .AsNoTracking()
            .OrderByDescending(x => x.Id)
            .ToList();
    }

    public void SeedVendorInfoData()
    {
        using var db = new AppDbContext();

        var seedRows = new List<OfficeContact>
        {
            new()
            {
                Inventory = "Los Angeles",
                FullName = "James Lai",
                Email = "Jamesl@foagroup.com",
                OfficeAddress = "20300 Business Parkway, City of Industry, CA 91789 (Furniture of America California, Inc.)",
                OfficePhoneNumber = "(909) 718-7276 ext 197"
            },
            new()
            {
                Inventory = "Los Angeles",
                FullName = "Andrew Pang",
                Email = "andrewp.ca@foagroup.com",
                OfficeAddress = "20300 Business Parkway, City of Industry, CA 91789 (Furniture of America California, Inc.)",
                OfficePhoneNumber = "(909) 718-7276 ext 197"
            },
            new()
            {
                Inventory = "Los Angeles",
                FullName = "Peter Tran",
                Email = "petert.ca@foagroup.com",
                OfficeAddress = "20300 Business Parkway, City of Industry, CA 91789 (Furniture of America California, Inc.)",
                OfficePhoneNumber = "(909) 718-7276 ext 197"
            },
            new()
            {
                Inventory = "Fresno",
                FullName = "Johnson Chang",
                Email = "johnsonc.nca@foagroup.com",
                OfficeAddress = "3695 S. Willow Ave, Fresno, CA 93725 (Furniture of America North California)",
                OfficePhoneNumber = "(559) 233-8899"
            },
            new()
            {
                Inventory = "Dallas Tx",
                FullName = "Sandra Trejo",
                Email = "sandrat.tx@foagroup.com",
                OfficeAddress = "2601 West Airport Freeway Suite 300, DFW Airport-Irving, TX 75261 (Furniture of America Texas, Inc.)",
                OfficePhoneNumber = "(972) 993-6585"
            },
            new()
            {
                Inventory = "New Jersey",
                FullName = "Ana Tavarez",
                Email = "anat.east@foagroup.com",
                OfficeAddress = "100 Industrial Dr, Suite 100, Jersey City, NJ 07305 (FOA East Coast)",
                OfficePhoneNumber = "(551) 571-1477 (Local) or (866) 897-2568 (Toll Free)"
            },
            new()
            {
                Inventory = "New Jersey",
                FullName = "Larry Selikoff",
                Email = "larrys.east@foagroup.com",
                OfficeAddress = "100 Industrial Dr, Suite 100, Jersey City, NJ 07305 (FOA East Coast)",
                OfficePhoneNumber = "(551) 571-1477 (Local) or (866) 897-2568 (Toll Free)"
            }
        };

        DateTime now = DateTime.Now;

        foreach (OfficeContact row in seedRows)
        {
            bool exists = db.OfficeContacts.Any(x => x.Email.ToLower() == row.Email.ToLower());
            if (exists)
            {
                continue;
            }

            row.CreatedAt = now;
            row.UpdatedAt = now;
            db.OfficeContacts.Add(row);
        }

        db.SaveChanges();
    }

    public OfficeContact Add(OfficeContact contact)
    {
        using var db = new AppDbContext();
        DateTime now = DateTime.Now;
        contact.CreatedAt = now;
        contact.UpdatedAt = now;

        db.OfficeContacts.Add(contact);
        db.SaveChanges();
        return contact;
    }

    public bool Update(OfficeContact contact)
    {
        using var db = new AppDbContext();
        OfficeContact? existing = db.OfficeContacts.FirstOrDefault(x => x.Id == contact.Id);
        if (existing is null)
        {
            return false;
        }

        existing.Inventory = contact.Inventory;
        existing.FullName = contact.FullName;
        existing.Email = contact.Email;
        existing.OfficeAddress = contact.OfficeAddress;
        existing.OfficePhoneNumber = contact.OfficePhoneNumber;
        existing.UpdatedAt = DateTime.Now;

        db.SaveChanges();
        return true;
    }

    public bool Delete(int id)
    {
        using var db = new AppDbContext();
        OfficeContact? existing = db.OfficeContacts.FirstOrDefault(x => x.Id == id);
        if (existing is null)
        {
            return false;
        }

        db.OfficeContacts.Remove(existing);
        db.SaveChanges();
        return true;
    }
}
