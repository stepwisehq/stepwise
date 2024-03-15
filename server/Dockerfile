ARG dotnet_version=8.0.3
ARG aspnetcore_version=8.0.3
ARG framework=net8.0
ARG configuration=Release

# Installer image
FROM amd64/buildpack-deps:jammy-curl AS installer

ARG dotnet_version
ARG aspnetcore_version

# Retrieve .NET Runtime
RUN curl -fSL --output dotnet.tar.gz https://dotnetcli.azureedge.net/dotnet/Runtime/$dotnet_version/dotnet-runtime-$dotnet_version-linux-x64.tar.gz \
    && dotnet_sha512='08ad7065abf73d09bd718963bd1277c4736f9d51c7c51849255732db03b59f2321d321235be8be35ca5ef2bbd4f331a0fecaefb48d3e1075659e075bcd1f0169' \
    && echo "$dotnet_sha512  dotnet.tar.gz" | sha512sum -c - \
    && mkdir -p /dotnet \
    && tar -oxzf dotnet.tar.gz -C /dotnet \
    && rm dotnet.tar.gz

# Retrieve ASP.NET Core
RUN curl -fSL --output aspnetcore.tar.gz https://dotnetcli.azureedge.net/dotnet/aspnetcore/Runtime/$aspnetcore_version/aspnetcore-runtime-$aspnetcore_version-linux-x64.tar.gz \
    && aspnetcore_sha512='73a16e08402989f25ca780acc981c2ae3a41ef39b4bb6b6b4962053144b6eda7c175fdd5ee3c25bcd0c86a27d1a83d4f8b9b2f69f37d4e3972f5901a9e0600b6' \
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