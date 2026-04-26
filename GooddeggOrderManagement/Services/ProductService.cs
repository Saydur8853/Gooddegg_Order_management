using System.Data;
using System.IO;
using ExcelDataReader;
using GooddeggOrderManagement.Data;
using GooddeggOrderManagement.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;

namespace GooddeggOrderManagement.Services;

public class ProductService
{
    public void InitializeDatabase()
    {
        using var db = new AppDbContext();
        db.Database.EnsureCreated();

        db.Database.ExecuteSqlRaw(
            "CREATE TABLE IF NOT EXISTS ProductItems (Id INTEGER PRIMARY KEY AUTOINCREMENT, Sku TEXT NOT NULL, PartsForGroupItems TEXT NOT NULL, Category TEXT NOT NULL, Subcategory TEXT NOT NULL, East TEXT NOT NULL, ShippingLengthIn TEXT NOT NULL, ShippingWidthIn TEXT NOT NULL, ShippingHeightIn TEXT NOT NULL, VolumeCuft TEXT NOT NULL, WeightLb TEXT NOT NULL, ProductDimensionInch TEXT NOT NULL, Color TEXT NOT NULL, SourceFile TEXT NOT NULL, UpdatedAt TEXT NOT NULL);");
        db.Database.ExecuteSqlRaw(
            "CREATE UNIQUE INDEX IF NOT EXISTS IX_ProductItems_Sku ON ProductItems(Sku);");
    }

    public List<ProductItem> GetAll()
    {
        using var db = new AppDbContext();
        return db.ProductItems
            .AsNoTracking()
            .OrderBy(x => x.Sku)
            .ToList();
    }

    public ProductItem? GetBySku(string sku)
    {
        using var db = new AppDbContext();
        return db.ProductItems
            .AsNoTracking()
            .FirstOrDefault(x => x.Sku.ToLower() == sku.ToLower());
    }

    public (int Inserted, int Updated, int Skipped) UpsertFromFile(string filePath)
    {
        string extension = Path.GetExtension(filePath).ToLowerInvariant();

        List<Dictionary<string, string>> rows = extension switch
        {
            ".csv" => ReadCsvRows(filePath),
            ".xlsx" => ReadExcelRows(filePath),
            _ => throw new InvalidOperationException("Only CSV or XLSX files are supported.")
        };

        using var db = new AppDbContext();
        var existingBySku = db.ProductItems.ToDictionary(x => x.Sku.ToLowerInvariant(), x => x);

        int inserted = 0;
        int updated = 0;
        int skipped = 0;
        string sourceName = Path.GetFileName(filePath);

        foreach (Dictionary<string, string> row in rows)
        {
            string sku = GetFirst(row, "SKU", "Sku", "Item", "ItemCode", "Item Code").Trim();
            if (string.IsNullOrWhiteSpace(sku))
            {
                skipped++;
                continue;
            }

            string parts = GetFirst(row, "Parts for Group Items", "Parts For Group Items", "PartsForGroupItems");
            string category = GetFirst(row, "Category");
            string subcategory = GetFirst(row, "Subcategory", "Sub Category");
            string east = GetFirst(row, "East");
            string shipLen = GetFirst(row, "Shipping Length (IN)", "Shipping Length", "Ship Length");
            string shipWidth = GetFirst(row, "Shipping Width (IN)", "Shipping Width", "Ship Width");
            string shipHeight = GetFirst(row, "Shipping Height (IN)", "Shipping Height", "Ship Height");
            string volume = GetFirst(row, "Volume (CUFT)", "Volume", "Volume CUFT");
            string weight = GetFirst(row, "Weight (LB)", "Weight", "Weight LB");
            string dimension = GetFirst(row, "Product Dimension (Inch)", "Product Dimension", "Product Dimension Inch");
            string color = GetFirst(row, "Color");

            string key = sku.ToLowerInvariant();
            if (existingBySku.TryGetValue(key, out ProductItem? existing))
            {
                existing.PartsForGroupItems = parts;
                existing.Category = category;
                existing.Subcategory = subcategory;
                existing.East = east;
                existing.ShippingLengthIn = shipLen;
                existing.ShippingWidthIn = shipWidth;
                existing.ShippingHeightIn = shipHeight;
                existing.VolumeCuft = volume;
                existing.WeightLb = weight;
                existing.ProductDimensionInch = dimension;
                existing.Color = color;
                existing.SourceFile = sourceName;
                existing.UpdatedAt = DateTime.Now;
                updated++;
                continue;
            }

            var newItem = new ProductItem
            {
                Sku = sku,
                PartsForGroupItems = parts,
                Category = category,
                Subcategory = subcategory,
                East = east,
                ShippingLengthIn = shipLen,
                ShippingWidthIn = shipWidth,
                ShippingHeightIn = shipHeight,
                VolumeCuft = volume,
                WeightLb = weight,
                ProductDimensionInch = dimension,
                Color = color,
                SourceFile = sourceName,
                UpdatedAt = DateTime.Now
            };

            db.ProductItems.Add(newItem);
            existingBySku[key] = newItem;
            inserted++;
        }

        db.SaveChanges();
        return (inserted, updated, skipped);
    }

    private static List<Dictionary<string, string>> ReadCsvRows(string filePath)
    {
        var rows = new List<Dictionary<string, string>>();

        using var parser = new TextFieldParser(filePath);
        parser.TextFieldType = FieldType.Delimited;
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;

        if (parser.EndOfData)
        {
            return rows;
        }

        string[]? headers = parser.ReadFields();
        if (headers is null || headers.Length == 0)
        {
            return rows;
        }

        while (!parser.EndOfData)
        {
            string[]? fields = parser.ReadFields();
            if (fields is null)
            {
                continue;
            }

            var row = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < headers.Length; i++)
            {
                string key = headers[i].Trim();
                string value = i < fields.Length ? fields[i].Trim() : string.Empty;
                row[key] = value;
            }

            rows.Add(row);
        }

        return rows;
    }

    private static List<Dictionary<string, string>> ReadExcelRows(string filePath)
    {
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

        var rows = new List<Dictionary<string, string>>();

        using var stream = File.Open(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = ExcelReaderFactory.CreateReader(stream);
        DataSet result = reader.AsDataSet();

        if (result.Tables.Count == 0)
        {
            return rows;
        }

        DataTable table = result.Tables[0];
        if (table.Rows.Count == 0 || table.Columns.Count == 0)
        {
            return rows;
        }

        var headers = new List<string>();
        for (int c = 0; c < table.Columns.Count; c++)
        {
            headers.Add((table.Rows[0][c]?.ToString() ?? string.Empty).Trim());
        }

        for (int r = 1; r < table.Rows.Count; r++)
        {
            DataRow dataRow = table.Rows[r];
            var row = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            for (int c = 0; c < headers.Count; c++)
            {
                string key = headers[c];
                string value = dataRow[c]?.ToString()?.Trim() ?? string.Empty;
                row[key] = value;
            }

            rows.Add(row);
        }

        return rows;
    }

    private static string GetFirst(Dictionary<string, string> row, params string[] keys)
    {
        foreach (string key in keys)
        {
            if (row.TryGetValue(key, out string? value) && !string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return string.Empty;
    }
}
