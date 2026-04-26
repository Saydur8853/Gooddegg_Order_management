using System.IO;
using GooddeggOrderManagement.Data;
using GooddeggOrderManagement.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;

namespace GooddeggOrderManagement.Services;

public class StockService
{
    public void InitializeDatabase()
    {
        using var db = new AppDbContext();
        db.Database.EnsureCreated();

        db.Database.ExecuteSqlRaw(
            "CREATE TABLE IF NOT EXISTS StockItems (Id INTEGER PRIMARY KEY AUTOINCREMENT, Sku TEXT NOT NULL, Quantity INTEGER NOT NULL, LastYearPage TEXT NOT NULL, CurrYearPage TEXT NOT NULL, SourceFile TEXT NOT NULL, UpdatedAt TEXT NOT NULL);");
        db.Database.ExecuteSqlRaw(
            "CREATE UNIQUE INDEX IF NOT EXISTS IX_StockItems_Sku ON StockItems(Sku);");
    }

    public List<StockItem> GetAll()
    {
        using var db = new AppDbContext();
        return db.StockItems
            .AsNoTracking()
            .OrderBy(x => x.Sku)
            .ToList();
    }

    public StockItem? GetBySku(string sku)
    {
        using var db = new AppDbContext();
        return db.StockItems
            .AsNoTracking()
            .FirstOrDefault(x => x.Sku.ToLower() == sku.ToLower());
    }

    public (int Inserted, int Updated, int Skipped) UpsertFromCsv(string filePath)
    {
        using var db = new AppDbContext();

        var existingBySku = db.StockItems
            .ToDictionary(x => x.Sku.ToLowerInvariant(), x => x);

        int inserted = 0;
        int updated = 0;
        int skipped = 0;
        string sourceName = Path.GetFileName(filePath);

        using var parser = new TextFieldParser(filePath);
        parser.TextFieldType = FieldType.Delimited;
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;

        if (parser.EndOfData)
        {
            return (0, 0, 0);
        }

        string[]? headers = parser.ReadFields();
        if (headers is null || headers.Length == 0)
        {
            return (0, 0, 0);
        }

        int skuIndex = FindColumnIndex(headers, "ItemCode", "SKU", "Item Code", "Item", "Item #", "Sku");
        int qtyIndex = FindColumnIndex(headers, "Qty", "Quantity", "Stock", "OnHand", "On Hand", "Available");
        int lastPageIndex = FindColumnIndex(headers, "Last_Year_Page", "LastYearPage", "Last Year Page");
        int currPageIndex = FindColumnIndex(headers, "Curr_Year_Page", "CurrentYearPage", "Current Year Page");

        if (skuIndex < 0 || qtyIndex < 0)
        {
            return (0, 0, 0);
        }

        while (!parser.EndOfData)
        {
            string[]? fields = parser.ReadFields();
            if (fields is null || fields.Length == 0)
            {
                skipped++;
                continue;
            }

            string sku = GetValue(fields, skuIndex).Trim();
            string qtyText = GetValue(fields, qtyIndex).Replace(",", string.Empty).Trim();
            string lastPage = GetValue(fields, lastPageIndex).Trim();
            string currPage = GetValue(fields, currPageIndex).Trim();

            if (string.IsNullOrWhiteSpace(sku) || !int.TryParse(qtyText, out int qty))
            {
                skipped++;
                continue;
            }

            string key = sku.ToLowerInvariant();
            if (existingBySku.TryGetValue(key, out StockItem? existing))
            {
                existing.Quantity = qty;
                existing.LastYearPage = lastPage;
                existing.CurrYearPage = currPage;
                existing.SourceFile = sourceName;
                existing.UpdatedAt = DateTime.Now;
                updated++;
                continue;
            }

            var newItem = new StockItem
            {
                Sku = sku,
                Quantity = qty,
                LastYearPage = lastPage,
                CurrYearPage = currPage,
                SourceFile = sourceName,
                UpdatedAt = DateTime.Now
            };

            db.StockItems.Add(newItem);
            existingBySku[key] = newItem;
            inserted++;
        }

        db.SaveChanges();
        return (inserted, updated, skipped);
    }

    private static int FindColumnIndex(string[] headers, params string[] candidates)
    {
        for (int i = 0; i < headers.Length; i++)
        {
            string header = headers[i].Trim();
            foreach (string candidate in candidates)
            {
                if (string.Equals(header, candidate, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
        }

        return -1;
    }

    private static string GetValue(string[] fields, int index)
    {
        return index >= 0 && index < fields.Length ? fields[index] : string.Empty;
    }
}
