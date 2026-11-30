using Microsoft.AspNetCore.Components;
using PizzaDelivery.Core.Exceptions;
using PizzaDelivery.Infrastructure;

namespace PizzaDelivery.Web.Components;

/// <summary>
/// Base class for pages that change data. <see cref="Run"/> catches every business error
/// (DomainException and its subclasses, argument errors such as quantity 0) and shows it
/// as an alert instead of breaking the page.
/// </summary>
public abstract class OperatorPage : ComponentBase
{
    /// <summary>
    /// The services are singletons shared by all browser tabs, and the domain objects are not
    /// thread-safe, so changes from different tabs are applied one at a time.
    /// </summary>
    private static readonly object WriteLock = new();

    protected string? ErrorMessage { get; set; }

    protected string? SuccessMessage { get; set; }

    protected string? WarningMessage { get; set; }

    protected void ClearMessages()
    {
        ErrorMessage = null;
        SuccessMessage = null;
        WarningMessage = null;
    }

    /// <summary>
    /// Runs one operator action. On success shows <paramref name="success"/> (if given; the action
    /// may also set <see cref="SuccessMessage"/> itself). Returns false if the action was refused.
    /// </summary>
    protected bool Run(Action action, string? success = null)
    {
        ArgumentNullException.ThrowIfNull(action);
        ClearMessages();
        try
        {
            lock (WriteLock)
            {
                action();
            }

            if (success is not null)
            {
                SuccessMessage = success;
            }

            return true;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (ArgumentException ex)
        {
            ErrorMessage = DisplayFormat.ErrorText(ex);
        }
        catch (InvalidOperationException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ErrorMessage = $"Деректерді сақтау мүмкін болмады: {ex.Message}";
        }

        WarningMessage = null;
        return false;
    }
}
