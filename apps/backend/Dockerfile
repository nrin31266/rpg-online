FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY HuyenLo.Backend/HuyenLo.Backend.csproj HuyenLo.Backend/
RUN dotnet restore HuyenLo.Backend/HuyenLo.Backend.csproj

COPY HuyenLo.Backend/ HuyenLo.Backend/
RUN dotnet publish HuyenLo.Backend/HuyenLo.Backend.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish ./
ENV ASPNETCORE_URLS=http://0.0.0.0:5080
EXPOSE 5080

ENTRYPOINT ["dotnet", "HuyenLo.Backend.dll"]
