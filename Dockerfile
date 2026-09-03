ARG DOTNET_RUNTIME=10.0.11-jammy
ARG ASPNET_CORE_RUNTIME=${DOTNET_RUNTIME}
ARG UBUNTU_VERSION=22.04
ARG STEPWISE_BUILD_CONFIGURATION=Release
ARG STEPWISE_BUILD_FRAMEWORK=net10.0

FROM mcr.microsoft.com/dotnet/runtime:${DOTNET_RUNTIME} as dotnet_runtime

FROM mcr.microsoft.com/dotnet/aspnet:${ASPNET_CORE_RUNTIME} as aspnet_core_runtime

FROM ubuntu:${UBUNTU_VERSION}

ARG STEPWISE_BUILD_CONFIGURATION
ARG STEPWISE_BUILD_FRAMEWORK

ENV LANG C.UTF-8
ENV LC_ALL C.UTF-8

COPY --from=dotnet_runtime /usr/share/dotnet  /usr/share/dotnet
COPY --from=aspnet_core_runtime /usr/share/dotnet/shared/Microsoft.AspNetCore.App /usr/share/dotnet/shared/Microsoft.AspNetCore.App

RUN ln -s /usr/share/dotnet/dotnet /usr/bin/dotnet

RUN set -eux; \
    groupadd --system stepwise; \
    adduser --system --home /stepwise --ingroup stepwise stepwise

RUN set -eux; \
    apt-get update; \
    apt-get install -y --no-install-recommends \
	  ca-certificates; \
    rm -rf /var/lib/apt/lists/*


USER stepwise
WORKDIR /stepwise

COPY server/bin/${STEPWISE_BUILD_CONFIGURATION}/${STEPWISE_BUILD_FRAMEWORK}/linux-x64/publish .

CMD ["/stepwise/StepWise.Server"]