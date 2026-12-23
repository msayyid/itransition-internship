# Stage 1: a big image with the .NET tools, used only to build the app
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish -c Release -o /out

# Stage 2: a small image with only what's needed to run the app
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
# Render sends traffic to port 10000, so make the app listen there
ENV ASPNETCORE_HTTP_PORTS=10000
ENTRYPOINT ["dotnet", "rpsgame.dll"]