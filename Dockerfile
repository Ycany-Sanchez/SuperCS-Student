# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /app

# Copy project files first for Docker layer caching
COPY src/SuperCsStudent.Core/SuperCsStudent.Core.csproj src/SuperCsStudent.Core/
COPY src/SuperCsStudent.Algorithms/SuperCsStudent.Algorithms.csproj src/SuperCsStudent.Algorithms/
COPY src/SuperCsStudent.Automata/SuperCsStudent.Automata.csproj src/SuperCsStudent.Automata/
COPY src/SuperCsStudent.Structures/SuperCsStudent.Structures.csproj src/SuperCsStudent.Structures/
COPY src/SuperCsStudent.Web/SuperCsStudent.Web.csproj src/SuperCsStudent.Web/

RUN dotnet restore src/SuperCsStudent.Web/SuperCsStudent.Web.csproj

# Copy source and publish Release bundle (pre-built CSS/JS/KaTeX assets are in wwwroot/)
COPY src/ src/
RUN dotnet publish src/SuperCsStudent.Web/SuperCsStudent.Web.csproj \
    -c Release \
    -o /out \
    --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

COPY --from=build /out ./

ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 10000

ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://+:${PORT:-10000} exec dotnet SuperCsStudent.Web.dll"]
