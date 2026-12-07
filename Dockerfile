# Builds and runs the SpeakEasy Admin panel (ASP.NET Core 8).
# Used by Railway (and any Docker host). Required env var at runtime: SUPABASE_DB_URL.

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY SpeakEasyAdmin/SpeakEasy.Admin.csproj SpeakEasyAdmin/
RUN dotnet restore SpeakEasyAdmin/SpeakEasy.Admin.csproj
COPY SpeakEasyAdmin/ SpeakEasyAdmin/
RUN dotnet publish SpeakEasyAdmin/SpeakEasy.Admin.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true
# Railway sets $PORT; Program.cs binds to it. 8080 is the fallback for plain `docker run`.
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "SpeakEasy.Admin.dll"]
