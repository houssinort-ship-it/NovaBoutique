namespace ProductManagement_DB.Models.Repositories;

/// <summary>Contrat d'accès aux commandes.</summary>
public interface IOrderRepository
{
    Order? GetById(int Id);

    void Add(Order o);

    Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task AddAsync(Order order, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Order>> GetByUserAsync(string userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Order>> GetAllWithItemsAsync(CancellationToken cancellationToken = default);
}
