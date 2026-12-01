ARG DOTNET_RUNTIME=11.0.0
ARG ASPNET_CORE_RUNTIME=${DOTNET_RUNTIME}
ARG UBUNTU_VERSION=26.04
ARG STEPWISE_BUILD_CONFIGURATION=Release
ARG STEPWISE_BUILD_FRAMEWORK=net11.0

FROM mcr.microsoft.com/dotnet/runtime:${DOTNET_RUNTIME} AS dotnet_runtime

FROM mcr.microsoft.com/dotnet/aspnet:${ASPNET_CORE_RUNTIME} AS aspnet_core_runtime

FROM ubuntu:${UBUNTU_VERSION}

ARG STEPWISE_BUILD_CONFIGURATION
ARG STEPWISE_BUILD_FRAMEWORK

ENV LANG=C.UTF-8
ENV LC_ALL=C.UTF-8

COPY --from=dotnet_runtime /usr/share/dotnet  /usr/share/dotnet
COPY --from=aspnet_core_runtime /usr/share/dotnet/shared/Microsoft.AspNetCore.App /usr/share/dotnet/shared/Microsoft.AspNetCore.App

RUN ln -s /usr/share/dotnet/dotnet /usr/bin/dotnet

RUN set -eux; \
    apt-get update; \
    apt-get install -y --no-install-recommends \
        adduser \
        ca-certificates \
        libgssapi-krb5-2; \
    rm -rf /var/lib/apt/lists/*

RUN set -eux; \
    groupadd --system stepwise; \
    adduser --system --home /stepwise --ingroup stepwise stepwise

USER stepwise
WORKDIR /stepwise

COPY StepWise.Server/bin/${STEPWISE_BUILD_CONFIGURATION}/${STEPWISE_BUILD_FRAMEWORK}/linux-x64/publish .

CMD ["/stepwise/StepWise.Server"]
