using Google.Cloud.Firestore;

namespace CampusSafeRide.Converters;

/// <summary>
/// Converter for DateTime to/from Firestore Timestamp
/// </summary>
public class DateTimeConverter : IFirestoreConverter<DateTime>
{
    public DateTime FromFirestore(object value)
    {
        if (value is Timestamp timestamp)
        {
            return timestamp.ToDateTime();
        }
        
        if (value is DateTime dateTime)
        {
            return dateTime;
        }
        
        throw new ArgumentException($"Cannot convert {value?.GetType().Name ?? "null"} to DateTime");
    }

    public object ToFirestore(DateTime value)
    {
        return Timestamp.FromDateTime(value.ToUniversalTime());
    }
}

/// <summary>
/// Converter for nullable DateTime to/from Firestore Timestamp
/// </summary>
public class NullableDateTimeConverter : IFirestoreConverter<DateTime?>
{
    public DateTime? FromFirestore(object value)
    {
        if (value == null)
        {
            return null;
        }
        
        if (value is Timestamp timestamp)
        {
            return timestamp.ToDateTime();
        }
        
        if (value is DateTime dateTime)
        {
            return dateTime;
        }
        
        throw new ArgumentException($"Cannot convert {value.GetType().Name} to DateTime?");
    }

    public object? ToFirestore(DateTime? value)
    {
        if (value == null)
        {
            return null;
        }
        
        return Timestamp.FromDateTime(value.Value.ToUniversalTime());
    }
}