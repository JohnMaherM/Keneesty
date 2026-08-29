FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG PROJECT_PATH
ARG ASSEMBLY_NAME
WORKDIR /source
COPY . .
RUN dotnet publish "$PROJECT_PATH" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
ARG ASSEMBLY_NAME
ENV ASPNETCORE_URLS=http://+:8080
ENV SERVICE_DLL=$ASSEMBLY_NAME.dll
COPY --from=build /app/publish .
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["sh", "-c", "dotnet \"$SERVICE_DLL\""]
