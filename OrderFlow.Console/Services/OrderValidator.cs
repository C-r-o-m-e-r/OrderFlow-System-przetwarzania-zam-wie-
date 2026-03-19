using OrderFlow.Console.Models;

namespace OrderFlow.Console.Services;

// Własny delegat z out parameter
public delegate bool ValidationRule(Order order, out string errorMessage);

public class OrderValidator
{
    private readonly List<ValidationRule> _namedRules = new();
    private readonly List<Func<Order, bool>> _lambdaRules = new();

    public OrderValidator()
    {
        // Rejestracja Named Methods (Zadanie 2)
        _namedRules.Add(HasItemsRule);
        _namedRules.Add(AmountLimitRule);
        _namedRules.Add(PositiveQuantityRule);

        // Rejestracja reguł opartych na Func<Order, bool> jako lambdy (Zadanie 2)
        _lambdaRules.Add(order => order.OrderDate <= DateTime.Now);
        _lambdaRules.Add(order => order.Status != OrderStatus.Cancelled);
    }

    // --- Named Methods ---
    private bool HasItemsRule(Order order, out string error)
    {
        error = order.Items.Any() ? string.Empty : "Zamówienie nie zawiera żadnych pozycji.";
        return order.Items.Any();
    }

    private bool AmountLimitRule(Order order, out string error)
    {
        decimal limit = order.Customer.IsVip ? 50000m : 10000m;
        bool isValid = order.TotalAmount <= limit;
        error = isValid ? string.Empty : $"Kwota zamówienia ({order.TotalAmount:C}) przekracza limit ({limit:C}).";
        return isValid;
    }

    private bool PositiveQuantityRule(Order order, out string error)
    {
        bool isValid = order.Items.All(i => i.Quantity > 0);
        error = isValid ? string.Empty : "Ilość produktów w zamówieniu musi być większa niż 0.";
        return isValid;
    }

    // --- Metoda walidująca ---
    public List<string> ValidateAll(Order order)
    {
        var errors = new List<string>();

        // Walidacja przez własny delegat
        foreach (var rule in _namedRules)
        {
            if (!rule(order, out string errorMsg))
            {
                errors.Add(errorMsg);
            }
        }

        // Walidacja przez lambdy (Func)
        if (!_lambdaRules[0](order)) errors.Add("Data zamówienia nie może być z przyszłości.");
        if (!_lambdaRules[1](order)) errors.Add("Zamówienie ma status Anulowane.");

        return errors;
    }
}