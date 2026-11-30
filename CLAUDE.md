# Pizza Delivery — оператор қосымшасы

## Стек
.NET 8, C# 12, консольдік қосымша, System.Text.Json, xUnit.

## Құрылым
- src/PizzaDelivery.Core — домен және сервистер (Console-ға тәуелді емес)
- src/PizzaDelivery.App — консольдік UI, JSON репозиторийлер
- tests/PizzaDelivery.Tests — xUnit тесттері

## Код ережелері
- Идентификаторлар ағылшынша, UI мәтіндері мен хабарламалар қазақша.
- Барлық ақша мөлшері тек `decimal`. double/float қолдануға болмайды.
- Коллекциялар сыртқа IReadOnlyList<T> ретінде беріледі, ішкі List<T> private.
- Тапсырыстың күйін тек OrderStatusService өзгертеді (Order.Status сыртқа private set).
- Ережелер бұзылса, арнайы exception лақтырылады (DomainException тұқымдары).
- Nullable reference types қосулы.

## Бизнес-ережелер
- Саны > 0 болуы тиіс. 0 мен теріс сан ArgumentOutOfRangeException тудырады.
- Бір тапсырысқа тек бір промокод. PIZZA10: Subtotal >= 5000 болса, позицияларға 10%.
- Total = max(0, Subtotal - Discount) + DeliveryFee.
- Күйлер: New→Preparing|Cancelled, Preparing→OnTheWay|Cancelled, OnTheWay→Delivered.
- Құрамды тек New күйінде өзгертуге болады.
- OrderLine бағаны, атауды және қоспаларды snapshot ретінде сақтайды.

## Командалар
dotnet build | dotnet test | dotnet run --project src/PizzaDelivery.App
