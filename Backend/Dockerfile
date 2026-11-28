# The game server (Backend/Server) as an image, built with Backend/ as the context ("docker build Backend"). It holds no setting: they arrive as environment variables
# (see README.md), and it runs as Production.
# BuildKit sets BUILDPLATFORM and TARGETARCH itself, and its values win over these defaults. A builder without BuildKit
# (Google Cloud Build, which "gcloud run deploy --source" uses) sets neither: the defaults make it build for amd64 on amd64.
ARG BUILDPLATFORM=linux/amd64
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG TARGETARCH=amd64
# The context is Backend/ itself; /src/Backend keeps the folder layout the project references rely on
WORKDIR /src/Backend

# The project files first, so a code change does not download the packages again
COPY Server/Server.csproj Server/
COPY Libraries/Common/Common.csproj Libraries/Common/
COPY Libraries/Core/Core.csproj Libraries/Core/
COPY Libraries/Engine/Engine.csproj Libraries/Engine/
COPY Libraries/ViewModels/ViewModels.csproj Libraries/ViewModels/
# The project, not the solution: the solution lists the test projects, which are not in the build context
RUN dotnet restore Server/Server.csproj -a $TARGETARCH

COPY . .
RUN dotnet publish Server -c Release -a $TARGETARCH --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
# The base image creates an unprivileged user but does not switch to it
USER $APP_UID
# The base image's ASPNETCORE_HTTP_PORTS; a host may set PORT instead
EXPOSE 8080
ENTRYPOINT ["dotnet", "GaiaProject.Server.dll"]
