# Pizza Delivery — оператор қосымшасы

Пиццерия операторына арналған қосымша: тапсырыс қабылдау, промокод, жеткізу аймағы,
күйлерді басқару, ингредиент қоры және есептер. Екі нұсқасы бар: **консольдік** және **веб** (Blazor).
Екеуі де бір Core-ды және бір `data/` папкасындағы JSON файлдарын қолданады.

## Онлайн нұсқа

Веб нұсқаны Render.com тегін хостингіне бір батырмамен орнатуға болады (`Dockerfile` және `render.yaml` дайын):

[![Deploy to Render](https://render.com/images/deploy-to-render-button.svg)](https://render.com/deploy?repo=https://github.com/dost2000/PizzaDelivery)

Тегін тарифтің шектеулері: 15 минут ешкім кірмесе, сайт «ұйықтайды», келесі ашылуы ~1 минут алады;
қайта іске қосылғанда деректер (тапсырыстар, қор) бастапқы күйге оралады.

## Іске қосу

> Қадамдық нұсқаулық (жобаны жүктеп алу, іске қосу, жиі кездесетін мәселелер): [НҰСҚАУЛЫҚ.md](НҰСҚАУЛЫҚ.md).

Қажет: .NET 8 SDK (немесе одан жаңа — жобада `RollForward=LatestMajor` қосулы, сондықтан .NET 9/10-да да жұмыс істейді).
Командаларды solution түбірінен (`PizzaDelivery.sln` жатқан папкадан) орындаңыз.

```powershell
dotnet build                                   # жинау
dotnet test                                    # тесттер (184 + 15 веб тест)

dotnet run --project src/PizzaDelivery.App     # консольдік нұсқа
dotnet run --project src/PizzaDelivery.Web     # веб нұсқа → http://localhost:5080
```

> ⚠️ **Екеуін бір уақытта іске қоспаңыз.** Консоль мен веб бір `data/` файлдарын қолданады, бірақ әрқайсысы
> оларды іске қосылғанда бір рет оқып, жадта ұстайды. Біреуі жазған өзгерісті екіншісі көрмейді және
> келесі сақтауда оны өшіріп жібереді. Біреуін жауып, сосын екіншісін іске қосыңыз.

Деректер solution түбіріндегі `data/` папкасында (қосымша қай папкадан іске қосылса да, `PizzaDelivery.sln`
табылғанша жоғары қарай ізделеді). Жолды өзгерту:

- веб — `src/PizzaDelivery.Web/appsettings.json` ішіндегі `PizzaDelivery:DataPath` (салыстырмалы жол solution түбіріне қатысты);
- екеуі де — `PizzaDelivery__DataPath` орта айнымалысы (мысалы, `$env:PizzaDelivery__DataPath = "D:\pizza-data"`).

Файлдар:

| Файл | Мазмұны | Жоқ болса |
|---|---|---|
| `data/menu.json` | пиццалар (3 өлшем), қоспалар, Алматыдағы филиалдар | бастапқы мәзір жасалады: 5 пицца, 6 қоспа, 4 филиал |
| `data/inventory.json` | ингредиент қалдығы және брондаулар | бастапқы қор жасалады: 18 ингредиент |
| `data/orders.json` | тапсырыстар, күй тарихы | бірінші тапсырыс расталғанда пайда болады |

Файлдар атомдық түрде жазылады: алдымен `*.tmp` файлына, сосын `File.Move(overwrite: true)`.

**Демо-сценарий** — басты мәзірдегі 10-пункт. Ол уақытша папкада жұмыс істейді (сіздің `data/` өзгермейді)
және Enter басқан сайын бір қадам көрсетеді: тапсырыс жинау → PIZZA10 және оны қайта қолданудан бас тарту →
санды 0-ге өзгертуден бас тарту → есепшот → мәзір бағасы өзгергенде тапсырыс бағасы өзгермейтіні →
New → Preparing → OnTheWay → Delivered → Delivered → Preparing ауысуынан бас тарту → түсім есебі.

### Веб нұсқа

Blazor Web App (.NET 8, Interactive Server, Bootstrap). Әр беттің жоғарғы жағында **«Соңғы өзгерістер»** тізімі
тұрады: ол `StatusChanged` оқиғасынан жаңарады, басқа браузер қойындысында болған өзгерістерді де көрсетеді.
Бизнес-ереже бұзылса (`DomainException` тұқымдары, сан 0 т.б.), бет құламайды: хабарлама қызыл alert болып шығады.

| Бет | Не істейді |
|---|---|
| `/menu` | әр пиццаның фотосы, өлшемдері, бағасы мен салмағы (г); қор жетпейтін позицияда «⚠ Қолжетімсіз: … жетпейді», стоп-лист; филиалдар картасы |
| `/new-order` | клиент, мекенжай, жеткізу нүктесі (аудан немесе картадан басу → ең жақын филиал, км, баға, уақыт) → позиция + өлшем + қоспалар + саны → себет (санды өзгерту, қоспа қосу/алу, жою) → промокод → есепшот → растау |
| `/queue` | белсенді тапсырыстар; тек рұқсат етілген келесі күй батырмалары; қорғау үшін «Кез келген күйге ауыстыру» dropdown-ы (рұқсатсыз ауысу → қызыл alert) |
| `/orders/{number}` | құрамы, snapshot бағалары (қазіргі мәзір бағасымен салыстыру), мекенжай, филиал мен маршрут картасы, күй тарихы |
| `/delivery` | жеткізу қызметі: Алматы картасында филиалдар мен белсенді тапсырыстар, жолдағы курьерлердің маршруты, филиалдар жүктемесі, кез келген нүктеге жеткізу бағасын есептеу |
| `/search` | нөмір және күн (аралық) бойынша іздеу |
| `/reports` | танымал тағамдар, жеткізілген тапсырыстар түсімі, күйлер жиынтығы |
| `/inventory` | ингредиент қоры, брондалған мөлшер, толықтыру |
| `/menu/edit` | мәзір бағасын өңдеу; осы позициясы бар ескі тапсырыстардың бағасы өзгермейтінін кестеден көруге болады |

Қорғауда көрсетуге ыңғайлы реттілік: `/new-order`-де тапсырыс жасау (сан 0 → қате, PIZZA10 екі рет → қате) →
`/menu/edit`-те бағаны өзгерту → `/orders/{number}`-де snapshot баға өзгермегенін көрсету → `/queue`-де
«Кез келген күйге» арқылы New → Delivered (қызыл alert), сосын батырмалармен Preparing → OnTheWay → Delivered →
жоғарғы «Соңғы өзгерістер» тізімі → `/reports`.

## Архитектура

```
src/PizzaDelivery.Core            домен және сервистер — Console-ға да, JSON-ға да, вебке де тәуелді емес
  Domain/                         Order, OrderLine, MenuItem, Extra, DeliveryZone, Inventory, snapshot record-тары
  Exceptions/                     DomainException және оның тұқымдары
  Discounts/                      IDiscountRule, Percent10Rule, DiscountRuleCatalog
  Repositories/                   IOrderRepository, IMenuRepository, IInventoryRepository
  Services/                       Cart, Pricing, Discount, OrderStatus, Inventory, Query, Report, NumberGenerator
src/PizzaDelivery.Infrastructure  екі қосымшаға ортақ
  Persistence/                    DTO, mapper, Json*Repository, OrderAutoSaver, бастапқы мәзір мен қор
  ServiceCollectionExtensions.cs  services.AddPizzaDelivery(dataPath) — барлық сервис Singleton
  DataDirectory.cs                data/ жолын solution түбіріне қатысты анықтау
  DisplayFormat.cs                «4 500 ₸» форматы, қате мәтіні
src/PizzaDelivery.App             консольдік UI
  Ui/                             MainMenu, экрандар, ConsoleInput/ConsoleOutput, DemoScenario
  AppServices.cs                  DI контейнерінен алынған сервистер жиыны
src/PizzaDelivery.Web             Blazor Web App (Interactive Server)
  Components/Pages/               беттер (Menu, NewOrder, Queue, OrderDetails, Search, Reports, Inventory, MenuEdit)
  Components/Shared/              StatusFeedPanel, OrderBill, StatusBadge, Alerts
  Components/OperatorPage.cs      DomainException-ді ұстап, alert-ке айналдыратын базалық класс
  Services/StatusFeed.cs          StatusChanged → соңғы өзгерістер тізімі
tests/PizzaDelivery.Tests         xUnit тесттері (Core, Infrastructure, консоль)
tests/PizzaDelivery.Web.Tests     bUnit тесттері (веб беттер)
```

```mermaid
flowchart LR
    UI["App / Ui<br/>консоль экрандары"] --> S["Core / Services"]
    WEB["Web / Pages<br/>Blazor беттері"] --> S
    DI["Infrastructure<br/>AddPizzaDelivery()"] -. тіркейді .-> S
    UI -. DI .-> DI
    WEB -. DI .-> DI
    S --> D["Core / Domain"]
    S --> R["Core / Repositories<br/>(интерфейстер)"]
    P["Infrastructure / Persistence<br/>Json*Repository"] -. іске асырады .-> R
    P --> D
    H["InventoryStatusHook"] -. IStatusTransitionHook .-> OS["OrderStatusService"]
    OS -- StatusChanged --> AS["OrderAutoSaver"]
    OS -- StatusChanged --> LOG["StatusChangeLog (консоль)"]
    OS -- StatusChanged --> FEED["StatusFeed (веб)"]
```

Негізгі шешімдер:

- **Snapshot.** `OrderLine` мәзірге сілтеме сақтамайды: атауды, өлшемді, бағаны және қоспаларды
  тапсырыс жасалған сәттегі күйінде көшіріп алады. `Order` жеткізу шарттарын да (филиал, баға, маршрут)
  `ZoneSnapshot` ретінде сақтайды: тариф кейін өзгерсе де, ескі тапсырыс өзгермейді.
- **Композиция.** `Order` — агрегат түбірі. Позицияны тек `Order` әдістері арқылы өзгертуге болады;
  `OrderLine`-дың өзгерту әдістері `internal`.
- **Күйді тек `OrderStatusService` өзгертеді.** `Order.Status` — `private set`, `Order.SetStatus` — `internal`.
  Қосымша мінез-құлық сервиске араластырылмайды:
  - `IStatusTransitionHook` — ауысудан **бұрын**, оған тыйым сала алады (қор жетпесе — Preparing болмайды);
  - `StatusChanged` оқиғасы — ауысудан **кейін** (автосақтау, лог).
- **DTO қабаты.** Домен кластарында JSON атрибуттары жоқ. Файлдан оқылған деректер `Order.Restore` /
  `OrderLine.Restore` арқылы барлық тексеруден қайта өтеді.
- **Есептеу сақталмайды.** `PricingService` бағаны әр жолы позициялардан қайта есептейді.
- **Ортақ DI, Singleton сервистер.** Репозиторий әр тапсырыстың бір ғана объектісін жадта ұстайды, сондықтан
  барлық сервис пен барлық браузер қойындысы бір объектілермен жұмыс істеуі тиіс. Веб беттердегі өзгерістер
  `OperatorPage.Run` ішінде бір құлыппен (`lock`) кезекпен орындалады.

## Бизнес-ережелер

| Ереже | Қай жерде | Тест |
|---|---|---|
| Саны > 0; 0 және теріс сан → `ArgumentOutOfRangeException` (қазақша хабарлама) | `OrderLine` | `OrderTests`, `CartServiceTests` |
| Барлық ақша — тек `decimal` | бүкіл Core | `ArchitectureTests` |
| Құрамды (позиция, саны, қоспа, промокод) тек New күйінде өзгертуге болады → `OrderLockedException` | `Order` | `OrderTests`, `DiscountServiceTests` |
| Бір тапсырысқа тек бір промокод → `DiscountException` | `Order`, `DiscountService` | `PricingServiceTests` |
| PIZZA10: Subtotal ≥ 5000 болса, позицияларға 10% | `Percent10Rule` | `PricingServiceTests` |
| Жеңілдік ешқашан Subtotal-дан аспайды, теріс болмайды | `PricingService` | `PricingServiceTests` |
| Жеткізуді клиент нүктесіне **ең жақын филиал** орындайды (Алматыда 4 филиал) | `DeliveryService` | `DeliveryServiceTests` |
| Қашықтық = түзу сызық × 1,3; жеткізу = 500 ₸ + 150 ₸/км, 50 ₸-ге дейін жоғары дөңгелектеледі; 10 000 ₸ бастап тегін | `DeliveryTariff` | `DeliveryServiceTests` |
| Уақыт = 20 мин дайындау + курьер (25 км/сағ), 5 минутқа дейін жоғары дөңгелектеледі | `DeliveryTariff` | `DeliveryServiceTests` |
| 15 км-ден алыс мекенжайға жеткізілмейді → `DeliveryOutOfRangeException` | `DeliveryService` | `DeliveryServiceTests`, `WebPageTests` |
| DeliveryFee = Subtotal ≥ тегін жеткізу шегі ? 0 : жеткізу ақысы | `ZoneSnapshot` | `PricingServiceTests`, `MenuModelTests`, `DeliveryServiceTests` |
| Пицца салмағы = рецепт (г, Орта) × өлшем коэффициенті, 10 г-ға дөңгелектеледі | `MenuItem.GetWeightGrams` | `MenuModelTests` |
| Total = max(0, Subtotal − Discount) + DeliveryFee; дөңгелектеу `AwayFromZero`, бүтін теңгеге | `PricingService` | `PricingServiceTests` |
| Бос тапсырысты растауға болмайды → `EmptyOrderException` | `Order.EnsureCanBeConfirmed` | `PricingServiceTests`, `OrderStatusServiceTests` |
| Күй ауысулары тек кесте бойынша → `InvalidStatusTransitionException` | `OrderStatusService` | `OrderStatusServiceTests` |
| Мәзір бағасы өзгерсе, ескі тапсырыс өзгермейді (snapshot) | `CartService`, `OrderLine` | `CartServiceTests`, `PersistenceTests` |
| Стоп-листтегі позиция, рұқсат етілмеген қоспа, жоқ өлшем қабылданбайды | `CartService`, `MenuItem` | `CartServiceTests` |
| New → Preparing кезінде қор шегеріледі; жетпесе → `OutOfStockException`, ауысу болмайды | `InventoryService`, `InventoryStatusHook` | `InventoryTests` |
| Preparing → Cancelled кезінде қор қайтарылады | `InventoryService` | `InventoryTests` |
| Рецепт өлшемге байланысты: Small ×0.7, Medium ×1, Large ×1.4 | `RecipeScaling` | `InventoryTests` |
| Тапсырыс нөмірі `P-ЖЖЖЖААКК-NNNN`, қайта іске қосылғаннан кейін де қайталанбайды | `OrderNumberGenerator` | `PersistenceTests` |

## Күй диаграммасы

```mermaid
stateDiagram-v2
    state "Жаңа (New)" as New
    state "Дайындалуда (Preparing)" as Preparing
    state "Жолда (OnTheWay)" as OnTheWay
    state "Жеткізілді (Delivered)" as Delivered
    state "Жойылды (Cancelled)" as Cancelled

    [*] --> New: тапсырыс расталды
    New --> Preparing: бос емес + қор жетеді (қор брондалады)
    New --> Cancelled
    Preparing --> OnTheWay: брондау жабылады
    Preparing --> Cancelled: қор қайтарылады
    OnTheWay --> Delivered
    Delivered --> [*]
    Cancelled --> [*]
```

Құрамды өзгертуге тек **Жаңа** күйінде болады. **Жеткізілді** мен **Жойылды** — соңғы күйлер.

## C# тақырыптары қай файлда

| Тақырып | Файл |
|---|---|
| Класс, инкапсуляция, `private set`, конструктордағы валидация | [Order.cs](src/PizzaDelivery.Core/Domain/Order.cs), [MenuItem.cs](src/PizzaDelivery.Core/Domain/MenuItem.cs), [Guard.cs](src/PizzaDelivery.Core/Domain/Guard.cs) |
| `private List<T>` → сыртқа `IReadOnlyList<T>` / `IReadOnlyDictionary` | [Order.cs](src/PizzaDelivery.Core/Domain/Order.cs), [OrderLine.cs](src/PizzaDelivery.Core/Domain/OrderLine.cs), [Inventory.cs](src/PizzaDelivery.Core/Domain/Inventory.cs) |
| Композиция, агрегат, `internal` + `InternalsVisibleTo` | [Order.cs](src/PizzaDelivery.Core/Domain/Order.cs), [PizzaDelivery.Core.csproj](src/PizzaDelivery.Core/PizzaDelivery.Core.csproj) |
| `record` (positional, валидацияланатын қасиеттер, теңдік) | [Snapshots.cs](src/PizzaDelivery.Core/Domain/Snapshots.cs), [Ingredient.cs](src/PizzaDelivery.Core/Domain/Ingredient.cs), [PricingService.cs](src/PizzaDelivery.Core/Services/PricingService.cs), [ReportService.cs](src/PizzaDelivery.Core/Services/ReportService.cs) |
| `enum` және extension әдістер | [OrderStatus.cs](src/PizzaDelivery.Core/Domain/OrderStatus.cs), [DisplayNames.cs](src/PizzaDelivery.Core/Domain/DisplayNames.cs), [RecipeScaling.cs](src/PizzaDelivery.Core/Domain/RecipeScaling.cs) |
| Exception иерархиясы | [Exceptions/](src/PizzaDelivery.Core/Exceptions/) |
| Primary constructors (C# 12) | [DomainException.cs](src/PizzaDelivery.Core/Exceptions/DomainException.cs), [DiscountService.cs](src/PizzaDelivery.Core/Services/DiscountService.cs), [ReportService.cs](src/PizzaDelivery.Core/Services/ReportService.cs) |
| Collection expressions `[...]` (C# 12) | [OrderStatusService.cs](src/PizzaDelivery.Core/Services/OrderStatusService.cs), [DefaultMenu.cs](src/PizzaDelivery.Infrastructure/Persistence/DefaultMenu.cs) |
| Интерфейс, полиморфизм (Strategy) | [IDiscountRule.cs](src/PizzaDelivery.Core/Discounts/IDiscountRule.cs), [Percent10Rule.cs](src/PizzaDelivery.Core/Discounts/Percent10Rule.cs), [IStatusTransitionHook.cs](src/PizzaDelivery.Core/Services/IStatusTransitionHook.cs) |
| Репозиторий үлгісі, тәуелділікті инверсиялау | [Repositories/](src/PizzaDelivery.Core/Repositories/), [JsonOrderRepository.cs](src/PizzaDelivery.Infrastructure/Persistence/JsonOrderRepository.cs), [AppServices.cs](src/PizzaDelivery.App/AppServices.cs) |
| `event` / `EventHandler<T>` / `EventArgs` | [OrderStatusService.cs](src/PizzaDelivery.Core/Services/OrderStatusService.cs), [OrderStatusChangedEventArgs.cs](src/PizzaDelivery.Core/Services/OrderStatusChangedEventArgs.cs), [OrderAutoSaver.cs](src/PizzaDelivery.Infrastructure/Persistence/OrderAutoSaver.cs), [StatusChangeLog.cs](src/PizzaDelivery.App/Ui/StatusChangeLog.cs) |
| `IDisposable`, `using` | [OrderAutoSaver.cs](src/PizzaDelivery.Infrastructure/Persistence/OrderAutoSaver.cs), [AppServices.cs](src/PizzaDelivery.App/AppServices.cs), [Program.cs](src/PizzaDelivery.App/Program.cs) |
| LINQ: `GroupBy`, `SelectMany`, `OrderBy`, `Sum`, `Take` | [ReportService.cs](src/PizzaDelivery.Core/Services/ReportService.cs), [OrderQueryService.cs](src/PizzaDelivery.Core/Services/OrderQueryService.cs) |
| Pattern matching, switch expression, tuple pattern, property pattern | [InventoryStatusHook.cs](src/PizzaDelivery.Core/Services/InventoryStatusHook.cs), [DisplayNames.cs](src/PizzaDelivery.Core/Domain/DisplayNames.cs), [ConsoleOutput.cs](src/PizzaDelivery.App/Ui/ConsoleOutput.cs) |
| Generics, `where T : class` | [JsonFileStore.cs](src/PizzaDelivery.Infrastructure/Persistence/JsonFileStore.cs), [DemoScenario.cs](src/PizzaDelivery.App/Ui/DemoScenario.cs) |
| Nullable reference types, `decimal?` | [Directory.Build.props](Directory.Build.props), [DeliveryZone.cs](src/PizzaDelivery.Core/Domain/DeliveryZone.cs) |
| `System.Text.Json`, `JsonStringEnumConverter`, DTO, атомдық жазу | [JsonFileStore.cs](src/PizzaDelivery.Infrastructure/Persistence/JsonFileStore.cs), [Dtos.cs](src/PizzaDelivery.Infrastructure/Persistence/Dtos.cs), [Mappers.cs](src/PizzaDelivery.Infrastructure/Persistence/Mappers.cs) |
| `TimeProvider`, `DateOnly`, уақыт белдеулері | [OrderNumberGenerator.cs](src/PizzaDelivery.Core/Services/OrderNumberGenerator.cs), [OrderQueryService.cs](src/PizzaDelivery.Core/Services/OrderQueryService.cs) |
| Dependency Injection, IServiceCollection extension әдісі, Singleton | [ServiceCollectionExtensions.cs](src/PizzaDelivery.Infrastructure/ServiceCollectionExtensions.cs), [AppServices.cs](src/PizzaDelivery.App/AppServices.cs), [Program.cs (веб)](src/PizzaDelivery.Web/Program.cs) |
| Blazor компоненттері, @inject, @bind, параметрлер, базалық класс | [Pages/](src/PizzaDelivery.Web/Components/Pages/), [OrderBill.razor](src/PizzaDelivery.Web/Components/Shared/OrderBill.razor), [OperatorPage.cs](src/PizzaDelivery.Web/Components/OperatorPage.cs) |
| Оқиғаға жазылу/жазылымнан шығу (IDisposable), InvokeAsync арқылы басқа ағыннан UI жаңарту | [StatusFeed.cs](src/PizzaDelivery.Web/Services/StatusFeed.cs), [StatusFeedPanel.razor](src/PizzaDelivery.Web/Components/Shared/StatusFeedPanel.razor), [Queue.razor](src/PizzaDelivery.Web/Components/Pages/Queue.razor) |
| `lock`, ағынға қауіпсіз репозиторий | [JsonOrderRepository.cs](src/PizzaDelivery.Infrastructure/Persistence/JsonOrderRepository.cs), [OperatorPage.cs](src/PizzaDelivery.Web/Components/OperatorPage.cs) |
| Консоль енгізу/шығару, `Console.OutputEncoding`, түстер | [ConsoleInput.cs](src/PizzaDelivery.App/Ui/ConsoleInput.cs), [ConsoleOutput.cs](src/PizzaDelivery.App/Ui/ConsoleOutput.cs) |
| xUnit: `[Fact]`, `[Theory]`/`[InlineData]`, builder, fake `TimeProvider` | [tests/PizzaDelivery.Tests/](tests/PizzaDelivery.Tests/), [TestData.cs](tests/PizzaDelivery.Tests/TestData.cs) |
| bUnit: Blazor беттерін тестілеу (батырма басу, alert тексеру) | [WebPageTests.cs](tests/PizzaDelivery.Web.Tests/WebPageTests.cs) |
| Reflection (архитектуралық тесттер) | [ArchitectureTests.cs](tests/PizzaDelivery.Tests/ArchitectureTests.cs) |

## Фотолар

Пицца фотолары — Wikimedia Commons, еркін лицензиялар (CC0, CC BY, CC BY-SA). Авторлары мен лицензиялары
[PizzaPhotos.cs](src/PizzaDelivery.Web/Services/PizzaPhotos.cs) файлында және `/menu` бетінің төменгі жағында көрсетілген.
Карта: © [OpenStreetMap](https://www.openstreetmap.org/copyright) қатысушылары, [Leaflet](https://leafletjs.com).
