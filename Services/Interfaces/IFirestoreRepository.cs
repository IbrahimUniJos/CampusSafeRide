namespace CampusSafeRide.Services.Interfaces;

/// <summary>
/// Generic repository interface for Firestore operations
/// </summary>
/// <typeparam name="T">Entity type that inherits from BaseFirestoreEntity</typeparam>
public interface IFirestoreRepository<T> where T : class
{
    /// <summary>
    /// Get entity by ID
    /// </summary>
    Task<T?> GetByIdAsync(string id);

    /// <summary>
    /// Get all entities (non-deleted)
    /// </summary>
    Task<IEnumerable<T>> GetAllAsync();

    /// <summary>
    /// Add new entity
    /// </summary>
    Task<string> AddAsync(T entity);

    /// <summary>
    /// Update existing entity
    /// </summary>
    Task<bool> UpdateAsync(T entity);

    /// <summary>
    /// Delete entity (soft delete)
    /// </summary>
    Task<bool> DeleteAsync(string id);

    /// <summary>
    /// Hard delete entity (permanently remove)
    /// </summary>
    Task<bool> HardDeleteAsync(string id);

    /// <summary>
    /// Query entities with custom conditions
    /// </summary>
    Task<IEnumerable<T>> QueryAsync(Func<Google.Cloud.Firestore.Query, Google.Cloud.Firestore.Query> queryBuilder);

    /// <summary>
    /// Check if entity exists
    /// </summary>
    Task<bool> ExistsAsync(string id);

    /// <summary>
    /// Get entities with pagination
    /// </summary>
    Task<(IEnumerable<T> Items, bool HasMore, string? LastDocumentId)> GetPagedAsync(
        int limit, 
        string? startAfterDocumentId = null, 
        Func<Google.Cloud.Firestore.Query, Google.Cloud.Firestore.Query>? queryBuilder = null);

    /// <summary>
    /// Batch operations
    /// </summary>
    Task<bool> BatchAddAsync(IEnumerable<T> entities);
    Task<bool> BatchUpdateAsync(IEnumerable<T> entities);
    Task<bool> BatchDeleteAsync(IEnumerable<string> ids);

    /// <summary>
    /// Get count of entities
    /// </summary>
    Task<long> GetCountAsync(Func<Google.Cloud.Firestore.Query, Google.Cloud.Firestore.Query>? queryBuilder = null);
}