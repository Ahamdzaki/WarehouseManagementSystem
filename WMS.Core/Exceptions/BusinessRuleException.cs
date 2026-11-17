namespace WMS.Core.Exceptions;

// Thrown when the request is valid but not allowed now (wrong status, not enough stock...).
public class BusinessRuleException : Exception
{
    public BusinessRuleException(string message) : base(message) { }
}