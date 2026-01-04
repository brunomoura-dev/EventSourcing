using OrderHub.Domain.MessageError;

namespace OrderHubPoc.Application;

public record ValidationResult<T>(T? Data = default)
{
    public bool IsValid => Errors.Count == 0;
    public List<ValidationError> Errors { get; set; } = [];
    public T? Data { get; set; } = Data;

    public ValidationResult<T> AddError(ValidationError validationError) 
    {
        Errors.Add(validationError);
        return this;
    }
    public ValidationResult<T> AddError(string message, string? code = null) 
    {
        Errors.Add(new ValidationError(message, code));
        return this;
    }
    
    public ValidationResult<T> AddErrors(List<ValidationError> validatorErrors)
    {
        Errors.AddRange(validatorErrors);
        return this;   
    }
}