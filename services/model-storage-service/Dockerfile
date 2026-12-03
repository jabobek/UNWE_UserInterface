FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ModelStorageService.csproj ./
RUN dotnet restore ModelStorageService.csproj

COPY . ./
RUN dotnet publish ModelStorageService.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./

ENV ASPNETCORE_URLS=http://+:5004
EXPOSE 5004

ENTRYPOINT ["dotnet", "ModelStorageService.dll"]
