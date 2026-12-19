using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models;
using ProductManagement_DB.ViewModels;

namespace ProductManagement_DB.Services;

/// <summary>Gestion des adresses enregistrées d'un client.</summary>
public interface IAddressService
{
    Task<IReadOnlyList<Address>> ListAsync(string userId, CancellationToken cancellationToken);

    Task<Address?> GetAsync(int id, string userId, CancellationToken cancellationToken);

    Task AddAsync(string userId, AddressFormViewModel form, CancellationToken cancellationToken);

    Task<bool> UpdateAsync(int id, string userId, AddressFormViewModel form, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(int id, string userId, CancellationToken cancellationToken);

    Task<bool> SetDefaultAsync(int id, string userId, CancellationToken cancellationToken);
}

public sealed class AddressService : IAddressService
{
    private readonly AppDbContext context;

    public AddressService(AppDbContext context)
    {
        this.context = context;
    }

    public async Task<IReadOnlyList<Address>> ListAsync(string userId, CancellationToken cancellationToken) =>
        await context.Addresses
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.IsDefault)
            .ThenByDescending(a => a.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<Address?> GetAsync(int id, string userId, CancellationToken cancellationToken) =>
        context.Addresses.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId, cancellationToken);

    public async Task AddAsync(string userId, AddressFormViewModel form, CancellationToken cancellationToken)
    {
        var isFirst = !await context.Addresses.AnyAsync(a => a.UserId == userId, cancellationToken);
        var makeDefault = form.IsDefault || isFirst;

        if (makeDefault)
        {
            await ClearDefaultAsync(userId, cancellationToken);
        }

        context.Addresses.Add(new Address
        {
            UserId = userId,
            FullName = form.FullName.Trim(),
            Phone = Normalize(form.Phone),
            AddressLine = form.AddressLine.Trim(),
            City = form.City.Trim(),
            Governorate = form.Governorate.Trim(),
            IsDefault = makeDefault
        });

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(int id, string userId, AddressFormViewModel form, CancellationToken cancellationToken)
    {
        var address = await context.Addresses.FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId, cancellationToken);
        if (address is null)
        {
            return false;
        }

        if (form.IsDefault && !address.IsDefault)
        {
            await ClearDefaultAsync(userId, cancellationToken);
            address.IsDefault = true;
        }

        address.FullName = form.FullName.Trim();
        address.Phone = Normalize(form.Phone);
        address.AddressLine = form.AddressLine.Trim();
        address.City = form.City.Trim();
        address.Governorate = form.Governorate.Trim();

        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, string userId, CancellationToken cancellationToken)
    {
        var address = await context.Addresses.FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId, cancellationToken);
        if (address is null)
        {
            return false;
        }

        var wasDefault = address.IsDefault;
        context.Addresses.Remove(address);
        await context.SaveChangesAsync(cancellationToken);

        // Si l'adresse par défaut disparaît, la plus récente prend le relais.
        if (wasDefault)
        {
            var next = await context.Addresses
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (next is not null)
            {
                next.IsDefault = true;
                await context.SaveChangesAsync(cancellationToken);
            }
        }

        return true;
    }

    public async Task<bool> SetDefaultAsync(int id, string userId, CancellationToken cancellationToken)
    {
        var address = await context.Addresses.FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId, cancellationToken);
        if (address is null)
        {
            return false;
        }

        await ClearDefaultAsync(userId, cancellationToken);
        address.IsDefault = true;
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task ClearDefaultAsync(string userId, CancellationToken cancellationToken)
    {
        var current = await context.Addresses
            .Where(a => a.UserId == userId && a.IsDefault)
            .ToListAsync(cancellationToken);

        foreach (var item in current)
        {
            item.IsDefault = false;
        }
    }

    private static string Normalize(string phone) =>
        phone.Replace(" ", string.Empty).Replace(".", string.Empty).Replace("-", string.Empty).Trim();
}
