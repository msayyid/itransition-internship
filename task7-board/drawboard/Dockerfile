# ---------- Stage 1: BUILD ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

# Set the working directory
WORKDIR /src

# Copy the project file and restore NuGet packages
COPY drawboard.csproj .
RUN dotnet restore

# Copy all the source code
COPY . .

# Compile a release version into /app
RUN dotnet publish -c Release -o /app

# ---------- Stage 2: RUN ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0

WORKDIR /app

# Copy the compiled application from stage 1
COPY --from=build /app .

# Configure the port for Render
ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000

# Start the application
ENTRYPOINT ["dotnet", "drawboard.dll"]