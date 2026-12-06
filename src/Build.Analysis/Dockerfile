FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Build.Shared/Build.Shared.csproj src/Build.Shared/
COPY src/Build.Analysis/Build.Analysis.csproj src/Build.Analysis/
RUN dotnet restore src/Build.Analysis/Build.Analysis.csproj
COPY src/Build.Shared/ src/Build.Shared/
COPY src/Build.Analysis/ src/Build.Analysis/
RUN dotnet publish src/Build.Analysis/Build.Analysis.csproj -c Release --no-restore -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
RUN mkdir -p /data && chown "$APP_UID" /data
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Build.Analysis.dll"]
