using Google.Cloud.Firestore;
using CampusSafeRide.Models.Base;
using CampusSafeRide.Services.Interfaces;

namespace CampusSafeRide.Services.Repositories;

/// <summary>
/// Generic Firestore repository implementation with best practices
/// </summary>
/// <typeparam name="T">Entity type that inherits from BaseFirestoreEntity</typeparam>
public class FirestoreRepository<T> : IFirestoreRepository<T> where T : BaseFirestoreEntity, new()
{
    private readonly FirestoreDb _firestoreDb;
    private readonly CollectionReference _collection;
    private readonly string _collectionName;

    public FirestoreRepository(FirestoreDb firestoreDb, string collectionName)
    {
        _firestoreDb = firestoreDb ?? throw new ArgumentNullException(nameof(firestoreDb));
        _collectionName = collectionName ?? throw new ArgumentNullException(nameof(collectionName));
        _collection = _firestoreDb.Collection(_collectionName);
    }

    public virtual async Task<T?> GetByIdAsync(string id)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(id))
                return null;

            var documentSnapshot = await _collection.Document(id).GetSnapshotAsync();
            
            if (!documentSnapshot.Exists)
                return null;

            var entity = documentSnapshot.ConvertTo<T>();
            
            // Return null if soft deleted
            if (entity?.IsDeleted == true)
                return null;

            return entity;
        }
        catch (Exception ex)
        {
            // Log exception here
            throw new InvalidOperationException($"Error retrieving entity with ID {id} from {_collectionName}", ex);
        }
    }

    public virtual async Task<IEnumerable<T>> GetAllAsync()
    {
        try
        {
            var query = _collection.WhereEqualTo("isDeleted", false);
            var querySnapshot = await query.GetSnapshotAsync();
            
            return querySnapshot.Documents.Select(doc => doc.ConvertTo<T>()).ToList();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error retrieving all entities from {_collectionName}", ex);
        }
    }

    public virtual async Task<string> AddAsync(T entity)
    {
        try
        {
            if (entity == null)
                throw new ArgumentNullException(nameof(entity));

            // Ensure timestamps are set
            entity.CreatedAt = Timestamp.GetCurrentTimestamp();
            entity.UpdatedAt = Timestamp.GetCurrentTimestamp();
            entity.Version = 1;
            entity.IsDeleted = false;

            // Use the entity's ID if provided, otherwise let Firestore generate one
            DocumentReference docRef;
            if (!string.IsNullOrWhiteSpace(entity.Id))
            {
                docRef = _collection.Document(entity.Id);
            }
            else
            {
                docRef = _collection.Document();
                entity.Id = docRef.Id;
            }

            await docRef.SetAsync(entity);
            return entity.Id;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error adding entity to {_collectionName}", ex);
        }
    }

    public virtual async Task<bool> UpdateAsync(T entity)
    {
        try
        {
            if (entity == null)
                throw new ArgumentNullException(nameof(entity));

            if (string.IsNullOrWhiteSpace(entity.Id))
                throw new ArgumentException("Entity ID cannot be null or empty");

            // Check if document exists and is not deleted
            var existingEntity = await GetByIdAsync(entity.Id);
            if (existingEntity == null)
                return false;

            // Optimistic concurrency control
            if (entity.Version != existingEntity.Version)
                throw new InvalidOperationException("Entity has been modified by another process");

            // Update timestamps and version
            entity.UpdateTimestamp();

            var docRef = _collection.Document(entity.Id);
            await docRef.SetAsync(entity, SetOptions.Overwrite);
            
            return true;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error updating entity with ID {entity?.Id} in {_collectionName}", ex);
        }
    }

    public virtual async Task<bool> DeleteAsync(string id)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(id))
                return false;

            var entity = await GetByIdAsync(id);
            if (entity == null)
                return false;

            // Soft delete
            entity.MarkAsDeleted();
            
            var docRef = _collection.Document(id);
            await docRef.SetAsync(entity, SetOptions.Overwrite);
            
            return true;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error soft deleting entity with ID {id} from {_collectionName}", ex);
        }
    }

    public virtual async Task<bool> HardDeleteAsync(string id)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(id))
                return false;

            var docRef = _collection.Document(id);
            await docRef.DeleteAsync();
            
            return true;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error hard deleting entity with ID {id} from {_collectionName}", ex);
        }
    }

    public virtual async Task<IEnumerable<T>> QueryAsync(Func<Query, Query> queryBuilder)
    {
        try
        {
            if (queryBuilder == null)
                throw new ArgumentNullException(nameof(queryBuilder));

            var baseQuery = _collection.WhereEqualTo("isDeleted", false);
            var customQuery = queryBuilder(baseQuery);
            var querySnapshot = await customQuery.GetSnapshotAsync();
            
            return querySnapshot.Documents.Select(doc => doc.ConvertTo<T>()).ToList();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error executing custom query on {_collectionName}", ex);
        }
    }

    public virtual async Task<bool> ExistsAsync(string id)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(id))
                return false;

            var entity = await GetByIdAsync(id);
            return entity != null;
        }
        catch
        {
            return false;
        }
    }

    public virtual async Task<(IEnumerable<T> Items, bool HasMore, string? LastDocumentId)> GetPagedAsync(
        int limit, 
        string? startAfterDocumentId = null, 
        Func<Query, Query>? queryBuilder = null)
    {
        try
        {
            var baseQuery = _collection.WhereEqualTo("isDeleted", false);
            
            // Apply custom query if provided
            var query = queryBuilder?.Invoke(baseQuery) ?? baseQuery;
            
            // Add pagination
            if (!string.IsNullOrWhiteSpace(startAfterDocumentId))
            {
                var startAfterDoc = await _collection.Document(startAfterDocumentId).GetSnapshotAsync();
                if (startAfterDoc.Exists)
                {
                    query = query.StartAfter(startAfterDoc);
                }
            }
            
            // Add one extra to check if there are more results
            var querySnapshot = await query.Limit(limit + 1).GetSnapshotAsync();
            var documents = querySnapshot.Documents.ToList();
            
            var hasMore = documents.Count > limit;
            if (hasMore)
            {
                documents.RemoveAt(documents.Count - 1); // Remove the extra document
            }
            
            var items = documents.Select(doc => doc.ConvertTo<T>()).ToList();
            var lastDocumentId = items.LastOrDefault()?.Id;
            
            return (items, hasMore, lastDocumentId);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error executing paged query on {_collectionName}", ex);
        }
    }

    public virtual async Task<bool> BatchAddAsync(IEnumerable<T> entities)
    {
        try
        {
            if (entities == null || !entities.Any())
                return false;

            var batch = _firestoreDb.StartBatch();
            var timestamp = Timestamp.GetCurrentTimestamp();

            foreach (var entity in entities)
            {
                entity.CreatedAt = timestamp;
                entity.UpdatedAt = timestamp;
                entity.Version = 1;
                entity.IsDeleted = false;

                var docRef = string.IsNullOrWhiteSpace(entity.Id) 
                    ? _collection.Document() 
                    : _collection.Document(entity.Id);
                
                if (string.IsNullOrWhiteSpace(entity.Id))
                    entity.Id = docRef.Id;

                batch.Set(docRef, entity);
            }

            await batch.CommitAsync();
            return true;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error batch adding entities to {_collectionName}", ex);
        }
    }

    public virtual async Task<bool> BatchUpdateAsync(IEnumerable<T> entities)
    {
        try
        {
            if (entities == null || !entities.Any())
                return false;

            var batch = _firestoreDb.StartBatch();
            var timestamp = Timestamp.GetCurrentTimestamp();

            foreach (var entity in entities)
            {
                if (string.IsNullOrWhiteSpace(entity.Id))
                    continue;

                entity.UpdatedAt = timestamp;
                entity.Version++;

                var docRef = _collection.Document(entity.Id);
                batch.Set(docRef, entity, SetOptions.Overwrite);
            }

            await batch.CommitAsync();
            return true;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error batch updating entities in {_collectionName}", ex);
        }
    }

    public virtual async Task<bool> BatchDeleteAsync(IEnumerable<string> ids)
    {
        try
        {
            if (ids == null || !ids.Any())
                return false;

            var batch = _firestoreDb.StartBatch();
            var timestamp = Timestamp.GetCurrentTimestamp();

            foreach (var id in ids.Where(id => !string.IsNullOrWhiteSpace(id)))
            {
                var entity = await GetByIdAsync(id);
                if (entity != null)
                {
                    entity.MarkAsDeleted();
                    var docRef = _collection.Document(id);
                    batch.Set(docRef, entity, SetOptions.Overwrite);
                }
            }

            await batch.CommitAsync();
            return true;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error batch deleting entities from {_collectionName}", ex);
        }
    }

    public virtual async Task<long> GetCountAsync(Func<Query, Query>? queryBuilder = null)
    {
        try
        {
            var baseQuery = _collection.WhereEqualTo("isDeleted", false);
            var query = queryBuilder?.Invoke(baseQuery) ?? baseQuery;
            
            var aggregateQuery = query.Count();
            var snapshot = await aggregateQuery.GetSnapshotAsync();
            
            return snapshot.Count ?? 0;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Error getting count from {_collectionName}", ex);
        }
    }
}