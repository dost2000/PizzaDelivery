namespace PizzaDelivery.Core.Exceptions;

/// <summary>Base type for every business-rule violation. The UI catches this type and shows Message.</summary>
public abstract class DomainException(string message) : Exception(message);
