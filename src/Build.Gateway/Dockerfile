FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Build.Shared/Build.Shared.csproj src/Build.Shared/
COPY src/Build.Gateway/Build.Gateway.csproj src/Build.Gateway/
RUN dotnet restore src/Build.Gateway/Build.Gateway.csproj
COPY src/Build.Shared/ src/Build.Shared/
COPY src/Build.Gateway/ src/Build.Gateway/
RUN dotnet publish src/Build.Gateway/Build.Gateway.csproj -c Release --no-restore -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Build.Gateway.dll"]
