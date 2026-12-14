namespace ProjectV.CommonWebApi.Models
{
    public readonly record struct ModelStateValidationResult(bool IsValid, string? Error);
}
