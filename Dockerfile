# The game server (Backend/Server) as an image. It holds no setting: they arrive as environment variables
# (see README.md), and it runs as Production.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG TARGETARCH
WORKDIR /src

# The project files first, so a code change does not download the packages again
COPY Backend/Server/Server.csproj Backend/Server/
COPY Backend/Libraries/Common/Common.csproj Backend/Libraries/Common/
COPY Backend/Libraries/Core/Core.csproj Backend/Libraries/Core/
COPY Backend/Libraries/Engine/Engine.csproj Backend/Libraries/Engine/
COPY Backend/Libraries/ViewModels/ViewModels.csproj Backend/Libraries/ViewModels/
# The project, not the solution: the solution lists the test projects, which are not in the build context
RUN dotnet restore Backend/Server/Server.csproj -a $TARGETARCH

COPY Backend/ Backend/
RUN dotnet publish Backend/Server -c Release -a $TARGETARCH --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
# The base image creates an unprivileged user but does not switch to it
USER $APP_UID
# The base image's ASPNETCORE_HTTP_PORTS; a host may set PORT instead
EXPOSE 8080
ENTRYPOINT ["dotnet", "GaiaProject.Server.dll"]
