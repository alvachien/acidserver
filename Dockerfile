# Image assembly only — compile happens on the host before this build:
#   dotnet publish src/acidserver/acidserver.csproj -c Release -o out
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY out/ ./
# HTTPS on 7228 so SelfAuthority (https://localhost:7228) resolves the same way
# from the host and from inside the container (JWT metadata discovery).
ENV ASPNETCORE_URLS=https://+:7228
EXPOSE 7228
ENTRYPOINT ["dotnet", "acidserver.dll"]
