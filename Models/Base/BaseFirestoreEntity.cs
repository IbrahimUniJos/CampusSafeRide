using Google.Cloud.Firestore;

namespace CampusSafeRide.Models.Base;

/// <summary>
/// Base class for all Firestore entities with common properties
/// </summary>
[FirestoreData]
public abstract class BaseFirestoreEntity
{
    /// <summary>
    /// Unique identifier for the entity
    /// </summary>
    [FirestoreProperty("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// Creation timestamp
    /// </summary>
    [FirestoreProperty("createdAt")]
    public Timestamp CreatedAt { get; set; } = Timestamp.GetCurrentTimestamp();

    /// <summary>
    /// Last update timestamp
    /// </summary>
    [FirestoreProperty("updatedAt")]
    public Timestamp UpdatedAt { get; set; } = Timestamp.GetCurrentTimestamp();

    /// <summary>
    /// Soft delete flag
    /// </summary>
    [FirestoreProperty("isDeleted")]
    public bool IsDeleted { get; set; } = false;

    /// <summary>
    /// Version for optimistic concurrency control
    /// </summary>
    [FirestoreProperty("version")]
    public long Version { get; set; } = 1;

    /// <summary>
    /// Updates the UpdatedAt timestamp and increments version
    /// </summary>
    public virtual void UpdateTimestamp()
    {
        UpdatedAt = Timestamp.GetCurrentTimestamp();
        Version++;
    }

    /// <summary>
    /// Marks entity as deleted (soft delete)
    /// </summary>
    public virtual void MarkAsDeleted()
    {
        IsDeleted = true;
        UpdateTimestamp();
    }
}