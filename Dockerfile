FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /source

# Os manifestos vêm antes do código para que a restauração fique em cache.
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/Protocolai.Domain/*.csproj src/Protocolai.Domain/
COPY src/Protocolai.Application/*.csproj src/Protocolai.Application/
COPY src/Protocolai.Infrastructure/*.csproj src/Protocolai.Infrastructure/
COPY src/Protocolai.Api/*.csproj src/Protocolai.Api/
RUN dotnet restore src/Protocolai.Api

COPY src/ src/
RUN dotnet publish src/Protocolai.Api --no-restore --configuration Release --output /app -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /app .

# O volume herda este dono, o que permite gravar provas sem privilégio de root.
RUN mkdir -p /data/evidences && chown -R $APP_UID /data
ENV EvidenceStorage__RootPath=/data/evidences
VOLUME /data

USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Protocolai.Api.dll"]
