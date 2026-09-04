ARG dotnet_version=10.0.11
ARG aspnetcore_version=10.0.11
ARG framework=net10.0
ARG configuration=Release

# Installer image
FROM amd64/buildpack-deps:jammy-curl AS installer

ARG dotnet_version
ARG aspnetcore_version

# Retrieve .NET Runtime
RUN curl -fSL --output dotnet.tar.gz https://builds.dotnet.microsoft.com/dotnet/Runtime/$dotnet_version/dotnet-runtime-$dotnet_version-linux-x64.tar.gz \
    && dotnet_sha512='64c77a5f98d6dfc63393ed5d2fed47c2855c7cdd4322008b3b13e1d0b710aefc1fba7e56612f25f7e8a2b1b6cef5cf77cb3a834ff3685e723ad286703c3396d8' \
    && echo "$dotnet_sha512  dotnet.tar.gz" | sha512sum -c - \
    && mkdir -p /dotnet \
    && tar -oxzf dotnet.tar.gz -C /dotnet \
    && rm dotnet.tar.gz

# Retrieve ASP.NET Core
RUN curl -fSL --output aspnetcore.tar.gz https://builds.dotnet.microsoft.com/dotnet/aspnetcore/Runtime/$aspnetcore_version/aspnetcore-runtime-$aspnetcore_version-linux-x64.tar.gz \
    && aspnetcore_sha512='4c6be0623330074e699dab8084be15a1baebb7a518c0dd8ce99f93cf79777cd46f3a38ef9d25edc152ed606f084b63736bd9e4082eb32d188fc357bf6ac4d1d6' \
    && echo "$aspnetcore_sha512  aspnetcore.tar.gz" | sha512sum -c - \
    && tar -oxzf aspnetcore.tar.gz ./shared/Microsoft.AspNetCore.App \
    && rm aspnetcore.tar.gz


FROM ubuntu:22.04

ARG dotnet_version
ARG aspnetcore_version
ARG framework
ARG configuration

ENV DEBIAN_FRONTEND noninteractive
ENV LANG C.UTF-8
ENV LC_ALL C.UTF-8

## BASH
RUN echo "dash dash/sh boolean false" | debconf-set-selections \
    && dpkg-reconfigure dash

## Install .Net deps
RUN apt-get update \
    && apt-get install -y --no-install-recommends \
        ca-certificates \
#         \
        # .NET dependencies
        # libc6 \
        # libgcc1 \
        # libgssapi-krb5-2 \
        # libicu70 \
        # libssl3 \
        # libstdc++6 \
        # zlib1g \
    && rm -rf /var/lib/apt/lists/*

COPY --from=installer ["/dotnet", "/usr/share/dotnet"]

RUN ln -s /usr/share/dotnet/dotnet /usr/bin/dotnet

COPY --from=installer ["/shared/Microsoft.AspNetCore.App", "/usr/share/dotnet/shared/Microsoft.AspNetCore.App"]

## General package configuration
RUN set -euxo pipefail \
    && adduser --gid 0 --shell /bin/bash --home /home/stepwise --gecos "" --disabled-password stepwise \
    && chmod 0775 /home/stepwise \
    && passwd -d stepwise \
    && addgroup stepwise sudo \
    && chmod g+w /etc/passwd

USER stepwise

WORKDIR /home/stepwise

COPY --chown=stepwise:root bin/${configuration}/${framework}/linux-x64/publish .

CMD ["./StepWise.Server"]