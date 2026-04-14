FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj files and restore
COPY Arc.Shared.EfCore/Arc.Shared.EfCore.csproj Arc.Shared.EfCore/
COPY Arc.Shared.Logger/Arc.Shared.Logger.csproj Arc.Shared.Logger/
COPY Arc.Shared.Scheduler/Arc.Shared.Scheduler.csproj Arc.Shared.Scheduler/
COPY Arc.Scheduler.ExampleWorker/Arc.Scheduler.ExampleWorker.csproj Arc.Scheduler.ExampleWorker/
RUN dotnet restore Arc.Scheduler.ExampleWorker/Arc.Scheduler.ExampleWorker.csproj

# Copy source and publish
COPY Arc.Shared.EfCore/ Arc.Shared.EfCore/
COPY Arc.Shared.Logger/ Arc.Shared.Logger/
COPY Arc.Shared.Scheduler/ Arc.Shared.Scheduler/
COPY Arc.Scheduler.ExampleWorker/ Arc.Scheduler.ExampleWorker/
RUN dotnet publish Arc.Scheduler.ExampleWorker/Arc.Scheduler.ExampleWorker.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
RUN apt-get update && apt-get install -y libgssapi-krb5-2 && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .
COPY Arc.Scheduler.ExampleWorker/Migrations/ /app/Migrations/

ENTRYPOINT ["dotnet", "Arc.Scheduler.ExampleWorker.dll"]
