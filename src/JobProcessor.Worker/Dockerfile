FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Directory.Build.props .
COPY src/JobProcessor.Domain/JobProcessor.Domain.csproj src/JobProcessor.Domain/
COPY src/JobProcessor.Application/JobProcessor.Application.csproj src/JobProcessor.Application/
COPY src/JobProcessor.Infrastructure/JobProcessor.Infrastructure.csproj src/JobProcessor.Infrastructure/
COPY src/JobProcessor.Worker/JobProcessor.Worker.csproj src/JobProcessor.Worker/
RUN dotnet restore src/JobProcessor.Worker/JobProcessor.Worker.csproj

COPY src/ src/
RUN dotnet publish src/JobProcessor.Worker/JobProcessor.Worker.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/runtime:8.0 AS runtime
WORKDIR /app
COPY --from=build /app .

ENTRYPOINT ["dotnet", "JobProcessor.Worker.dll"]
