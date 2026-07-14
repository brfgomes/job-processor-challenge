FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Directory.Build.props .
COPY src/JobProcessor.Domain/JobProcessor.Domain.csproj src/JobProcessor.Domain/
COPY src/JobProcessor.Application/JobProcessor.Application.csproj src/JobProcessor.Application/
COPY src/JobProcessor.Infrastructure/JobProcessor.Infrastructure.csproj src/JobProcessor.Infrastructure/
COPY src/JobProcessor.Api/JobProcessor.Api.csproj src/JobProcessor.Api/
RUN dotnet restore src/JobProcessor.Api/JobProcessor.Api.csproj

COPY src/ src/
RUN dotnet publish src/JobProcessor.Api/JobProcessor.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "JobProcessor.Api.dll"]
