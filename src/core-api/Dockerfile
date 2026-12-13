FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY src/Directory.Build.props src/Directory.Packages.props ./src/
COPY src/WebObserver.CoreApi.Core/WebObserver.CoreApi.Core.csproj ./src/WebObserver.CoreApi.Core/
COPY src/WebObserver.CoreApi.Feature/WebObserver.CoreApi.Feature.csproj ./src/WebObserver.CoreApi.Feature/
COPY src/WebObserver.CoreApi.Infrastructure/WebObserver.CoreApi.Infrastructure.csproj ./src/WebObserver.CoreApi.Infrastructure/
COPY src/WebObserver.CoreApi.Web/WebObserver.CoreApi.Web.csproj ./src/WebObserver.CoreApi.Web/
RUN dotnet restore ./src/WebObserver.CoreApi.Web/WebObserver.CoreApi.Web.csproj

COPY src/ ./src/
RUN dotnet publish ./src/WebObserver.CoreApi.Web/WebObserver.CoreApi.Web.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
USER $APP_UID

ENTRYPOINT ["dotnet", "WebObserver.CoreApi.Web.dll"]
