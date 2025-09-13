using Google.Cloud.Firestore;

namespace CampusSafeRide.Extensions;

/// <summary>
/// Extension methods for DateTime and Timestamp conversions
/// </summary>
public static class TimestampExtensions
{
    /// <summary>
    /// Converts DateTime to Firestore Timestamp
    /// </summary>
    public static Timestamp ToFirestoreTimestamp(this DateTime dateTime)
    {
        return Timestamp.FromDateTime(dateTime.ToUniversalTime());
    }

    /// <summary>
    /// Converts nullable DateTime to nullable Firestore Timestamp
    /// </summary>
    public static Timestamp? ToFirestoreTimestamp(this DateTime? dateTime)
    {
        return dateTime?.ToFirestoreTimestamp();
    }

    /// <summary>
    /// Converts Firestore Timestamp to DateTime
    /// </summary>
    public static DateTime ToDateTime(this Timestamp timestamp)
    {
        return timestamp.ToDateTime();
    }

    /// <summary>
    /// Converts nullable Firestore Timestamp to nullable DateTime
    /// </summary>
    public static DateTime? ToDateTime(this Timestamp? timestamp)
    {
        return timestamp?.ToDateTime();
    }

    /// <summary>
    /// Gets current time as Firestore Timestamp
    /// </summary>
    public static Timestamp UtcNowAsTimestamp()
    {
        return Timestamp.GetCurrentTimestamp();
    }
}