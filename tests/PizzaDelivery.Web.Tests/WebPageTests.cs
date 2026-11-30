using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Repositories;
using PizzaDelivery.Core.Services;
using PizzaDelivery.Infrastructure;
using PizzaDelivery.Infrastructure.Persistence;
using PizzaDelivery.Web.Components.Pages;
using PizzaDelivery.Web.Components.Shared;
using PizzaDelivery.Web.Services;

namespace PizzaDelivery.Web.Tests;

/// <summary>
/// The web pages rendered with bUnit over the real services and JSON files (temp folder):
/// clicks go through the same Core services as the console app.
/// </summary>
public sealed class WebPageTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);
    private readonly TempDirectory _dir = new();
    private readonly BunitContext _ctx = new();

    public WebPageTests()
    {
        _ctx.Services.AddSingleton<TimeProvider>(new FixedTimeProvider(Now));
        _ctx.Services.AddPizzaDelivery(_dir.Path);
        _ctx.Services.AddSingleton<StatusFeed>();
        _ctx.Services.GetRequiredService<OrderAutoSaver>(); // as StartPizzaDelivery does in Program.cs
        _ctx.Services.GetRequiredService<StatusFeed>();
    }

    public void Dispose()
    {
        _ctx.Dispose();
        _dir.Dispose();
    }

    private T Get<T>() where T : notnull => _ctx.Services.GetRequiredService<T>();

    private Order SeedOrder(PizzaSize size = PizzaSize.Medium, int quantity = 1)
    {
        var menu = Get<IMenuRepository>();
        var order = new Order(Get<OrderNumberGenerator>().Next(), Now, "Айгерім", "+77001234567", "Абай даңғылы, 1",
            ZoneSnapshot.From(menu.GetZones()[0]));
        order.AddLine(Get<CartService>().CreateLine(menu.FindMenuItem("margherita")!, size, [], quantity));
        Get<IOrderRepository>().Add(order);
        return order;
    }

    private static IElement Button<T>(IRenderedComponent<T> cut, string text)
        where T : Microsoft.AspNetCore.Components.IComponent =>
        cut.FindAll("button").First(b => b.TextContent.Contains(text, StringComparison.Ordinal));

    [Fact]
    public void Queue_ShowsOnlyAllowedNextStatuses()
    {
        SeedOrder();

        var cut = _ctx.Render<Queue>();

        var nextButtons = cut.FindAll("button").Where(b => b.TextContent.Contains('→')).Select(b => b.TextContent.Trim());
        Assert.Equal(["→ Дайындалуда", "→ Жойылды"], nextButtons);
    }

    [Fact]
    public void Queue_ForbiddenManualTransition_ShowsRedAlert_AndKeepsStatus()
    {
        var order = SeedOrder();
        var cut = _ctx.Render<Queue>();

        cut.Find("select").Change(nameof(OrderStatus.Delivered));
        Button(cut, "Ауыстыру").Click();

        var alert = cut.Find(".alert-danger");
        Assert.Contains("«Жаңа» күйінен «Жеткізілді» күйіне ауысуға болмайды", alert.TextContent);
        Assert.Equal(OrderStatus.New, order.Status);
    }

    [Fact]
    public void Queue_AllowedTransition_IsSaved_AndAppearsInStatusFeed()
    {
        var order = SeedOrder();
        var cut = _ctx.Render<Queue>();

        Button(cut, "→ Жойылды").Click();

        Assert.Contains("«Жаңа» → «Жойылды»", cut.Find(".alert-success").TextContent);
        Assert.Equal(OrderStatus.Cancelled, new JsonOrderRepository(_dir.File("orders.json")).GetByNumber(order.Number)!.Status);
        Assert.Equal(order.Number, Get<StatusFeed>().Recent[0].OrderNumber);
        Assert.Empty(cut.FindAll("tbody tr")); // no longer active
    }

    [Fact]
    public void StatusFeedPanel_UpdatesWhenStatusChangesElsewhere()
    {
        var order = SeedOrder();
        var cut = _ctx.Render<StatusFeedPanel>();
        Assert.DoesNotContain(order.Number, cut.Markup);

        Get<OrderStatusService>().ChangeStatus(order, OrderStatus.Cancelled, "клиент бас тартты");

        cut.WaitForAssertion(() =>
        {
            Assert.Contains(order.Number, cut.Markup);
            Assert.Contains("клиент бас тартты", cut.Markup);
        });
    }

    [Fact]
    public void NewOrder_QuantityZero_ShowsServiceMessage_AndCartStaysEmpty()
    {
        var cut = OpenNewOrder();

        cut.Find("#qty").Change("0");
        Button(cut, "Себетке қосу").Click();

        Assert.Contains(OrderLine.QuantityMustBePositiveMessage, cut.Find(".alert-danger").TextContent);
        Assert.Contains("Себет бос", cut.Markup);
    }

    [Fact]
    public void NewOrder_FullFlow_PromoOnce_ThenConfirm()
    {
        var cut = OpenNewOrder();

        cut.Find("#item").Change("margherita");
        cut.Find("#size").Change(nameof(PizzaSize.Large));
        cut.Find("#qty").Change("2");
        Button(cut, "Себетке қосу").Click();
        Assert.Contains("× 2 қосылды", cut.Find(".alert-success").TextContent);

        // Changing the quantity in the cart to 0 is refused by Order.ChangeLineQuantity.
        cut.Find("tbody input[type=number]").Change("0");
        Button(cut, "✓").Click();
        Assert.Contains(OrderLine.QuantityMustBePositiveMessage, cut.Find(".alert-danger").TextContent);

        cut.Find("input[placeholder='мысалы, PIZZA10']").Change("PIZZA10");
        Button(cut, "Қолдану").Click();
        Assert.Contains("«PIZZA10» қолданылды", cut.Find(".alert-success").TextContent);

        cut.Find("input[placeholder='мысалы, PIZZA10']").Change("PIZZA10");
        Button(cut, "Қолдану").Click();
        Assert.Contains(Order.OneDiscountPerOrderMessage, cut.Find(".alert-danger").TextContent);

        Button(cut, "Растау").Click();
        Assert.Contains("кезекке қойылды", cut.Find(".alert-success").TextContent);

        var saved = Assert.Single(Get<IOrderRepository>().GetAll());
        Assert.Equal("PIZZA10", saved.AppliedDiscountCode);
        Assert.Equal(2, saved.Lines.Single().Quantity);
        Assert.Equal(OrderStatus.New, saved.Status);
    }

    [Fact]
    public void NewOrder_ConfirmEmptyCart_IsRefused()
    {
        var cut = OpenNewOrder();

        Button(cut, "Растау").Click();

        Assert.NotNull(cut.Find(".alert-danger"));
        Assert.Empty(Get<IOrderRepository>().GetAll());
    }

    [Fact]
    public void MenuEdit_NewPrice_DoesNotChangeExistingOrder()
    {
        var order = SeedOrder(PizzaSize.Medium, 2);
        var pricing = Get<PricingService>();
        var totalBefore = pricing.Calculate(order).Total;
        var snapshot = order.Lines[0].UnitPriceSnapshot;

        var cut = _ctx.Render<MenuEdit>();
        cut.Find("#item").Change("margherita");
        var priceInputs = cut.FindAll("input[type=number]").Count;
        for (var i = 0; i < priceInputs; i++)
        {
            cut.FindAll("input[type=number]")[i].Change("9999"); // every change re-renders: query again
        }

        Button(cut, "Сақтау").Click();

        Assert.Contains("Ескі тапсырыстардың бағасы өзгермеді", cut.Find(".alert-success").TextContent);
        Assert.Equal(9999m, Get<IMenuRepository>().FindMenuItem("margherita")!.GetPrice(PizzaSize.Medium));
        Assert.Equal(snapshot, order.Lines[0].UnitPriceSnapshot);
        Assert.Equal(totalBefore, pricing.Calculate(order).Total);
        Assert.Contains(order.Number, cut.Markup);
    }

    [Fact]
    public void MenuEdit_NegativePrice_IsRefused()
    {
        var cut = _ctx.Render<MenuEdit>();
        cut.FindAll("input[type=number]")[0].Change("-1");

        Button(cut, "Сақтау").Click();

        Assert.NotNull(cut.Find(".alert-danger"));
    }

    [Fact]
    public void MenuPage_MarksItemsWithoutStock()
    {
        // Send to the kitchen as many Small Margheritas as the stock allows: the rest is not enough for one more.
        var inventoryService = Get<InventoryService>();
        var inventory = inventoryService.GetInventory();
        var margherita = Get<IMenuRepository>().FindMenuItem("margherita")!;
        var perPizza = inventoryService.CalculateRequirement(margherita, PizzaSize.Small, [], 1);
        var maxPizzas = perPizza.Min(r => (int)(inventory.GetStock(r.Key) / r.Value));
        var order = SeedOrder(PizzaSize.Small, maxPizzas);
        Get<OrderStatusService>().ChangeStatus(order, OrderStatus.Preparing); // reserves the stock

        var cut = _ctx.Render<MenuPage>();

        var row = cut.FindAll("tbody tr").First(r => r.TextContent.Contains("Маргарита"));
        Assert.Contains("⚠ Қолжетімсіз:", row.TextContent);
        Assert.Contains("жетпейді", row.TextContent);
    }

    private IRenderedComponent<NewOrder> OpenNewOrder()
    {
        var cut = _ctx.Render<NewOrder>();
        cut.Find("#customer").Change("Айгерім");
        cut.Find("#phone").Change("+77001234567");
        cut.Find("#address").Change("Абай даңғылы, 1");
        Button(cut, "Тапсырысты ашу").Click();
        Assert.Contains("тапсырысы ашылды", cut.Find(".alert-success").TextContent);
        return cut;
    }
}
