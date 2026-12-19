using System.Globalization;
using ProductManagement_DB.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ProductManagement_DB.Services;

/// <summary>Génération de la facture PDF (QuestPDF) d'une commande.</summary>
public interface IInvoiceService
{
    byte[] BuildInvoice(Order order);
}

public sealed class InvoiceService : IInvoiceService
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("fr-FR");

    public byte[] BuildInvoice(Order order)
    {
        var number = order.OrderNumber ?? $"NOVA-{order.Id:D6}";
        var status = order.Status.Label();

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(style => style.FontSize(10).FontColor(Colors.Black));

                page.Header().Column(header =>
                {
                    header.Item().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("NØVA").FontSize(22).Bold();
                            col.Item().Text("Atelier de mobilier et d'objets").FontColor(Colors.Grey.Darken1);
                            col.Item().Text("Avenue Habib Bourguiba, 1000 Tunis").FontColor(Colors.Grey.Darken1);
                            col.Item().Text("contact@atelier-nova.tn").FontColor(Colors.Grey.Darken1);
                        });

                        row.ConstantItem(180).Column(col =>
                        {
                            col.Item().AlignRight().Text("FACTURE").FontSize(20).Bold().FontColor("#b03a2e");
                            col.Item().AlignRight().Text(number).FontSize(12).SemiBold();
                            col.Item().AlignRight().Text(order.OrderDate.ToLocalTime().ToString("dd/MM/yyyy HH:mm", Culture)).FontColor(Colors.Grey.Darken1);
                            col.Item().AlignRight().Text($"Statut : {status}").FontColor(Colors.Grey.Darken1);
                        });
                    });
                    header.Item().PaddingTop(10).LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                });

                page.Content().PaddingVertical(12).Column(col =>
                {
                    col.Spacing(6);

                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("Facturé à").Bold().FontColor(Colors.Grey.Darken1);
                            c.Item().Text(order.CustomerName).SemiBold();
                            c.Item().Text(order.Address);
                            c.Item().Text($"{order.City} — {order.Governorate}");
                            c.Item().Text(order.Phone);
                            c.Item().Text(order.Email);
                        });
                    });

                    col.Item().PaddingTop(8).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(5);
                            columns.ConstantColumn(60);
                            columns.ConstantColumn(90);
                            columns.ConstantColumn(90);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(6).Text("Article").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(6).Text("Qté").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(6).AlignRight().Text("Prix unitaire").Bold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(6).AlignRight().Text("Total ligne").Bold();
                        });

                        foreach (var item in order.Items)
                        {
                            table.Cell().Padding(6).Text(item.ProductName);
                            table.Cell().Padding(6).Text(item.Quantity.ToString(Culture));
                            table.Cell().Padding(6).AlignRight().Text(item.Price.ToString("N3", Culture));
                            table.Cell().Padding(6).AlignRight().Text(item.LineTotal.ToString("N3", Culture));
                        }
                    });

                    col.Item().PaddingTop(10).AlignRight().Column(totals =>
                    {
                        totals.Item().Text($"Sous-total : {order.Subtotal.ToString("N3", Culture)} TND");
                        totals.Item().Text($"Livraison : {(order.ShippingFee <= 0 ? "Offerte" : order.ShippingFee.ToString("N3", Culture) + " TND")}");
                        if (order.DiscountAmount > 0)
                        {
                            totals.Item().Text($"Remise {(order.PromoCode is null ? "" : "(" + order.PromoCode + ")")} : -{order.DiscountAmount.ToString("N3", Culture)} TND");
                        }
                        totals.Item().Text($"TOTAL : {order.TotalAmount.ToString("N3", Culture)} TND").Bold().FontSize(13).FontColor("#b03a2e");
                    });

                    if (!string.IsNullOrWhiteSpace(order.Notes))
                    {
                        col.Item().PaddingTop(10).Text($"Notes : {order.Notes}").FontColor(Colors.Grey.Darken1);
                    }
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Merci de votre confiance — NØVA · ").FontColor(Colors.Grey.Darken1);
                    text.Span("Les prix sont en dinars tunisiens, taxes comprises.").FontColor(Colors.Grey.Darken1);
                });
            });
        }).GeneratePdf();
    }
}
