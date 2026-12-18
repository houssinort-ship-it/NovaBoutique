namespace ProductManagement_DB.Models.Repositories;

/// <summary>Contrat d'accès aux catégories.</summary>
public interface ICategorieRepository
{
    Category? GetById(int Id);

    IList<Category> GetAll();

    void Add(Category t);

    Category? Update(Category t);

    void Delete(int Id);

    Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken = default);

    Task AddAsync(Category category, CancellationToken cancellationToken = default);

    Task<Category?> UpdateAsync(Category category, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);

    Task<int> CountProductsAsync(int categoryId, CancellationToken cancellationToken = default);

    /// <summary>Nombre d'articles actifs par catégorie, en une seule requête agrégée.</summary>
    Task<IReadOnlyDictionary<int, int>> GetProductCountsAsync(CancellationToken cancellationToken = default);

    Task<bool> NameExistsAsync(string name, int? excludedId = null, CancellationToken cancellationToken = default);
}
