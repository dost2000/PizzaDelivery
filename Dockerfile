# Web version for hosting (Render.com and other Docker hosts).
# Build: docker build -t pizza-delivery .   Run: docker run -p 8080:8080 pizza-delivery

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restore first so this layer is cached while only code changes.
COPY Directory.Build.props ./
COPY src/PizzaDelivery.Core/PizzaDelivery.Core.csproj src/PizzaDelivery.Core/
COPY src/PizzaDelivery.Infrastructure/PizzaDelivery.Infrastructure.csproj src/PizzaDelivery.Infrastructure/
COPY src/PizzaDelivery.Web/PizzaDelivery.Web.csproj src/PizzaDelivery.Web/
RUN dotnet restore src/PizzaDelivery.Web/PizzaDelivery.Web.csproj

COPY src/ src/
RUN dotnet publish src/PizzaDelivery.Web/PizzaDelivery.Web.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .

# JSON files live in a writable folder. On free hosting the disk is temporary:
# after a restart the default menu and stock are created again and orders start from scratch.
ENV PizzaDelivery__DataPath=/tmp/pizza-data \
    ASPNETCORE_ENVIRONMENT=Production \
    TZ=Asia/Almaty

USER app
EXPOSE 8080

# Render passes the port in $PORT; locally 8080 is used.
CMD ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} exec dotnet PizzaDelivery.Web.dll"]
