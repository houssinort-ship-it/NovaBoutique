using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.Services;

/// <summary>Export des commandes (CSV et Excel).</summary>
public interface IOrderExportService
{
    Task<byte[]> ToCsvAsync(CancellationToken cancellationToken);

    Task<byte[]> ToExcelAsync(CancellationToken cancellationToken);
}

public sealed class OrderExportService : IOrderExportService
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("fr-FR");

    private readonly AppDbContext context;

    public OrderExportService(AppDbContext context)
    {
        this.context = context;
    }

    public async Task<byte[]> ToCsvAsync(CancellationToken cancellationToken)
    {
        var orders = await LoadAsync(cancellationToken);

        var builder = new StringBuilder();
        builder.AppendLine("Numéro;Date;Client;E-mail;Téléphone;Ville;Gouvernorat;Statut;Sous-total;Livraison;Remise;Total;Articles");

        foreach (var o in orders)
        {
            builder.Append(Esc(o.OrderNumber ?? o.Id.ToString())).Append(';')
                .Append(o.OrderDate.ToLocalTime().ToString("dd/MM/yyyy HH:mm", Culture)).Append(';')
                .Append(Esc(o.CustomerName)).Append(';')
                .Append(Esc(o.Email)).Append(';')
                .Append(Esc(o.Phone)).Append(';')
                .Append(Esc(o.City)).Append(';')
                .Append(Esc(o.Governorate)).Append(';')
                .Append(o.Status.Label()).Append(';')
                .Append(o.Subtotal.ToString("0.00", Culture)).Append(';')
                .Append(o.ShippingFee.ToString("0.00", Culture)).Append(';')
                .Append(o.DiscountAmount.ToString("0.00", Culture)).Append(';')
                .Append(o.TotalAmount.ToString("0.00", Culture)).Append(';')
                .Append(o.Items.Count)
                .AppendLine();
        }

        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(builder.ToString());
        var result = new byte[preamble.Length + body.Length];
        preamble.CopyTo(result, 0);
        body.CopyTo(result, preamble.Length);
        return result;
    }

    public async Task<byte[]> ToExcelAsync(CancellationToken cancellationToken)
    {
        var orders = await LoadAsync(cancellationToken);

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Commandes");

        string[] headers =
        [
            "Numéro", "Date", "Client", "E-mail", "Téléphone", "Ville", "Gouvernorat",
            "Statut", "Sous-total", "Livraison", "Remise", "Total", "Articles"
        ];

        for (var i = 0; i < headers.Length; i++)
        {
            sheet.Cell(1, i + 1).Value = headers[i];
        }

        var headerRange = sheet.Range(1, 1, 1, headers.Length);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#EEEBE2");

        var row = 2;
        foreach (var o in orders)
        {
            sheet.Cell(row, 1).Value = o.OrderNumber ?? o.Id.ToString();
            sheet.Cell(row, 2).Value = o.OrderDate.ToLocalTime();
            sheet.Cell(row, 2).Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
            sheet.Cell(row, 3).Value = o.CustomerName;
            sheet.Cell(row, 4).Value = o.Email;
            sheet.Cell(row, 5).Value = o.Phone;
            sheet.Cell(row, 6).Value = o.City;
            sheet.Cell(row, 7).Value = o.Governorate;
            sheet.Cell(row, 8).Value = o.Status.Label();
            sheet.Cell(row, 9).Value = Math.Round(o.Subtotal, 2);
            sheet.Cell(row, 10).Value = Math.Round(o.ShippingFee, 2);
            sheet.Cell(row, 11).Value = Math.Round(o.DiscountAmount, 2);
            sheet.Cell(row, 12).Value = Math.Round(o.TotalAmount, 2);
            sheet.Cell(row, 13).Value = o.Items.Count;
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

    private Task<List<Order>> LoadAsync(CancellationToken cancellationToken) =>
        context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync(cancellationToken);

    private static string Esc(string? value) =>
        (value ?? string.Empty).Replace(';', ',').Replace('\r', ' ').Replace('\n', ' ').Trim();
}
