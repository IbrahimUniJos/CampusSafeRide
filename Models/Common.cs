namespace CampusSafeRide.Models;

/// <summary>
/// Result object for validation operations
/// </summary>
public class ValidationResult
{
    public bool IsValid { get; set; } = false;
    public string ErrorMessage { get; set; } = string.Empty;
    public List<string> ValidationErrors { get; set; } = new();
}

/// <summary>
/// Result object for QR code generation operations
/// </summary>
public class QRCodeGenerationResult
{
    public bool IsSuccess { get; set; } = false;
    public string ErrorMessage { get; set; } = string.Empty;
    public string QRCodeData { get; set; } = string.Empty;
    public byte[]? QRCodeImage { get; set; }
    public DateTime ExpiryTime { get; set; }
    public string? SessionId { get; set; }
}