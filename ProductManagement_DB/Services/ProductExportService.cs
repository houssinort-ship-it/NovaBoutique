using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models.Repositories;

namespace ProductManagement_DB.Services;

/// <summary>Export du catalogue (CSV et Excel).</summary>
public interface IProductExportService
{
    Task<byte[]> ToCsvAsync(CancellationToken cancellationToken = default);

    Task<byte[]> ToExcelAsync(CancellationToken cancellationToken = default);
}

public sealed class ProductExportService : IProductExportService
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("fr-FR");

    private readonly IProductRepository products;

    public ProductExportService(IProductRepository products)
    {
        this.products = products;
    }

    public async Task<byte[]> ToCsvAsync(CancellationToken cancellationToken = default)
    {
        var rows = await products.GetAllProducts()
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);

        var builder = new StringBuilder();
        builder.AppendLine("Identifiant;Nom;Catégorie;Prix (TND);Quantité;Seuil d'alerte;Valeur du stock (TND);Créé le");

        foreach (var p in rows)
        {
            builder.Append(p.ProductId).Append(';')
                .Append(Escape(p.Name)).Append(';')
                .Append(Escape(p.Category?.CategoryName ?? "Sans catégorie")).Append(';')
                .Append(p.Price.ToString("0.00", Culture)).Append(';')
                .Append(p.QteStock).Append(';')
                .Append(p.StockAlertThreshold).Append(';')
                .Append((p.Price * p.QteStock).ToString("0.00", Culture)).Append(';')
                .Append(p.CreatedAt.ToLocalTime().ToString("dd/MM/yyyy", Culture))
                .AppendLine();
        }

        // BOM UTF-8 pour qu'Excel reconnaisse les accents.
        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(builder.ToString());
        var result = new byte[preamble.Length + body.Length];
        preamble.CopyTo(result, 0);
        body.CopyTo(result, preamble.Length);
        return result;
    }

    public async Task<byte[]> ToExcelAsync(CancellationToken cancellationToken = default)
    {
        var rows = await products.GetAllProducts()
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Articles");

        string[] headers =
        [
            "Identifiant", "Nom", "Catégorie", "Prix (TND)", "Quantité",
            "Seuil d'alerte", "Valeur du stock (TND)", "Disponibilité", "Créé le"
        ];

        for (var i = 0; i < headers.Length; i++)
        {
            sheet.Cell(1, i + 1).Value = headers[i];
        }

        var headerRange = sheet.Range(1, 1, 1, headers.Length);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#EEEBE2");

        var row = 2;
        foreach (var p in rows)
        {
            sheet.Cell(row, 1).Value = p.ProductId;
            sheet.Cell(row, 2).Value = p.Name;
            sheet.Cell(row, 3).Value = p.Category?.CategoryName ?? "Sans catégorie";
            sheet.Cell(row, 4).Value = Math.Round(p.Price, 2);
            sheet.Cell(row, 4).Style.NumberFormat.Format = "#,##0.00";
            sheet.Cell(row, 5).Value = p.QteStock;
            sheet.Cell(row, 6).Value = p.StockAlertThreshold;
            sheet.Cell(row, 7).Value = Math.Round(p.Price * p.QteStock, 2);
            sheet.Cell(row, 7).Style.NumberFormat.Format = "#,##0.00";
            sheet.Cell(row, 8).Value = p.IsOutOfStock ? "Rupture" : p.IsLowStock ? "Stock faible" : "Disponible";
            sheet.Cell(row, 9).Value = p.CreatedAt.ToLocalTime();
            sheet.Cell(row, 9).Style.DateFormat.Format = "dd/MM/yyyy";
            row++;
        }

        if (row > 2)
        {
            sheet.Range(1, 1, row - 1, headers.Length).SetAutoFilter();
            sheet.SheetView.FreezeRows(1);
        }

        sheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static string Escape(string value)
    {
        var clean = (value ?? string.Empty).Replace(';', ',').Replace('\r', ' ').Replace('\n', ' ');
        return clean;
    }
}
