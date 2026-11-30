using System.Reflection;
using PizzaDelivery.Core.Domain;

namespace PizzaDelivery.Tests;

/// <summary>Checks the CLAUDE.md code rules over the whole Core assembly with reflection.</summary>
public class ArchitectureTests
{
    private static readonly Type[] CorePublicTypes = typeof(Order).Assembly.GetExportedTypes();

    private static IEnumerable<(Type Owner, string Member, Type Type)> PublicMembers() =>
        CorePublicTypes.SelectMany(t =>
            t.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                .Select(p => (t, p.Name, p.PropertyType))
                .Concat(t.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                    .Select(f => (t, f.Name, f.FieldType)))
                .Concat(t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                    .Where(m => !m.IsSpecialName)
                    .Select(m => (t, m.Name + "()", m.ReturnType))));

    [Fact]
    public void Money_IsNeverDoubleOrFloat()
    {
        var offenders = PublicMembers()
            .Where(m => Unwrap(m.Type) == typeof(double) || Unwrap(m.Type) == typeof(float))
            .Select(m => $"{m.Owner.Name}.{m.Member}");

        Assert.Empty(offenders);
    }

    [Fact]
    public void NoMutableCollectionIsExposed()
    {
        var offenders = PublicMembers()
            .Where(m => IsMutableCollection(m.Type))
            .Select(m => $"{m.Owner.Name}.{m.Member}: {m.Type.Name}");

        Assert.Empty(offenders);
    }

    [Fact]
    public void NoPublicSetterChangesOrderStatus()
    {
        var statusProperties = CorePublicTypes
            .SelectMany(t => t.GetProperties())
            .Where(p => p.PropertyType == typeof(OrderStatus) && p.DeclaringType == typeof(Order));

        Assert.All(statusProperties, p => Assert.Null(p.GetSetMethod(nonPublic: false)));
    }

    private static Type Unwrap(Type type) => Nullable.GetUnderlyingType(type) ?? type;

    private static bool IsMutableCollection(Type type) =>
        type.IsArray
        || (type.IsGenericType && type.GetGenericTypeDefinition() is var g
            && (g == typeof(List<>) || g == typeof(Dictionary<,>) || g == typeof(HashSet<>)
                || g == typeof(IList<>) || g == typeof(ICollection<>) || g == typeof(IDictionary<,>)));
}
