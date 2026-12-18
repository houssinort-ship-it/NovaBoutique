namespace ProductManagement_DB.Models.Repositories;

/// <summary>
/// Contrat d'accès aux articles.
/// Expose l'API synchrone historique et les variantes asynchrones utilisées par l'application.
/// </summary>
public interface IProductRepository
{
    Product? GetById(int Id);

    IList<Product> GetAll();

    void Add(Product t);

    Product? Update(Product t);

    void Delete(int Id);

    IList<Product> GetProductsByCategID(int? CategId);

    IList<Product> FindByName(string name);

    /// <summary>Requête de base (catégorie incluse) pour le filtrage et la pagination.</summary>
    IQueryable<Product> GetAllProducts();

    Task<Product?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken = default);

    Task AddAsync(Product product, CancellationToken cancellationToken = default);

    Task<Product?> UpdateAsync(Product product, CancellationToken cancellationToken = default);

    /// <summary>Suppression douce : l'article est marqué <see cref="Product.IsDeleted"/>.</summary>
    Task<bool> SoftDeleteAsync(int id, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);

    Task<int> CountAsync(CancellationToken cancellationToken = default);
}
