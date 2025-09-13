using Google.Cloud.Firestore;
using CampusSafeRide.Models;

namespace CampusSafeRide.Converters;

/// <summary>
/// Generic converter for Enums to/from Firestore
/// </summary>
/// <typeparam name="TEnum">The enum type to convert</typeparam>
public class EnumConverter<TEnum> : IFirestoreConverter<TEnum> where TEnum : struct, Enum
{
    public TEnum FromFirestore(object value)
    {
        if (value == null)
        {
            return default(TEnum);
        }

        // Handle string representation
        if (value is string stringValue)
        {
            if (Enum.TryParse<TEnum>(stringValue, true, out var enumResult))
            {
                return enumResult;
            }
            throw new ArgumentException($"Cannot convert string '{stringValue}' to {typeof(TEnum).Name}");
        }

        // Handle numeric representation
        if (value is long longValue)
        {
            if (Enum.IsDefined(typeof(TEnum), (int)longValue))
            {
                return (TEnum)Enum.ToObject(typeof(TEnum), (int)longValue);
            }
            return (TEnum)Enum.ToObject(typeof(TEnum), (int)longValue);
        }

        if (value is int intValue)
        {
            return (TEnum)Enum.ToObject(typeof(TEnum), intValue);
        }

        // Handle if the value is already the correct enum type
        if (value is TEnum enumValue)
        {
            return enumValue;
        }

        throw new ArgumentException($"Cannot convert {value.GetType().Name} to {typeof(TEnum).Name}");
    }

    public object ToFirestore(TEnum value)
    {
        // Store as string for better readability in Firestore
        return value.ToString();
    }
}

/// <summary>
/// Generic converter for nullable Enums to/from Firestore
/// </summary>
/// <typeparam name="TEnum">The enum type to convert</typeparam>
public class NullableEnumConverter<TEnum> : IFirestoreConverter<TEnum?> where TEnum : struct, Enum
{
    public TEnum? FromFirestore(object value)
    {
        if (value == null)
        {
            return null;
        }

        // Handle string representation
        if (value is string stringValue)
        {
            if (string.IsNullOrEmpty(stringValue))
            {
                return null;
            }
            
            if (Enum.TryParse<TEnum>(stringValue, true, out var enumResult))
            {
                return enumResult;
            }
            throw new ArgumentException($"Cannot convert string '{stringValue}' to {typeof(TEnum).Name}?");
        }

        // Handle numeric representation
        if (value is long longValue)
        {
            return (TEnum)Enum.ToObject(typeof(TEnum), (int)longValue);
        }

        if (value is int intValue)
        {
            return (TEnum)Enum.ToObject(typeof(TEnum), intValue);
        }

        // Handle if the value is already the correct enum type
        if (value is TEnum enumValue)
        {
            return enumValue;
        }

        throw new ArgumentException($"Cannot convert {value.GetType().Name} to {typeof(TEnum).Name}?");
    }

    public object? ToFirestore(TEnum? value)
    {
        if (value == null)
        {
            return null;
        }
        
        // Store as string for better readability in Firestore
        return value.ToString();
    }
}

/// <summary>
/// Specific converters for your project enums
/// </summary>
public class IncidentTypeConverter : EnumConverter<IncidentType> { }
public class IncidentReportStatusConverter : EnumConverter<IncidentReportStatus> { }
public class IncidentPriorityConverter : EnumConverter<IncidentPriority> { }
public class RideStatusConverter : EnumConverter<RideStatus> { }
public class DriverAccountStatusConverter : EnumConverter<DriverAccountStatus> { }
public class StudentAccountStatusConverter : EnumConverter<StudentAccountStatus> { }

/// <summary>
/// Nullable versions of specific enum converters
/// </summary>
public class NullableIncidentTypeConverter : NullableEnumConverter<IncidentType> { }
public class NullableIncidentReportStatusConverter : NullableEnumConverter<IncidentReportStatus> { }
public class NullableIncidentPriorityConverter : NullableEnumConverter<IncidentPriority> { }
public class NullableRideStatusConverter : NullableEnumConverter<RideStatus> { }
public class NullableDriverAccountStatusConverter : NullableEnumConverter<DriverAccountStatus> { }
public class NullableStudentAccountStatusConverter : NullableEnumConverter<StudentAccountStatus> { }