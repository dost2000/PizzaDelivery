namespace PizzaDelivery.Core.Discounts;

/// <summary>Finds discount rules by code, ignoring case and surrounding spaces.</summary>
public sealed class DiscountRuleCatalog
{
    private readonly Dictionary<string, IDiscountRule> _rules = new(StringComparer.OrdinalIgnoreCase);

    public DiscountRuleCatalog(IEnumerable<IDiscountRule> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        foreach (var rule in rules)
        {
            ArgumentNullException.ThrowIfNull(rule, nameof(rules));
            if (!_rules.TryAdd(rule.Code.Trim(), rule))
            {
                throw new ArgumentException($"«{rule.Code}» коды екі рет тіркелген.", nameof(rules));
            }
        }
    }

    public static DiscountRuleCatalog CreateDefault() => new([new Percent10Rule()]);

    public bool TryGet(string? code, out IDiscountRule rule)
    {
        if (!string.IsNullOrWhiteSpace(code) && _rules.TryGetValue(code.Trim(), out var found))
        {
            rule = found;
            return true;
        }

        rule = null!;
        return false;
    }
}
