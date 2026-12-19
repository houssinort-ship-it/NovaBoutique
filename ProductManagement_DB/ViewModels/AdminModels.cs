namespace ProductManagement_DB.ViewModels;

/// <summary>Ligne de la liste clients du back-office.</summary>
public sealed record CustomerRow(string Id, string Email, int OrderCount, decimal TotalSpent, DateTime? LastOrder);
