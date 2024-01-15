ARG dotnet_version=8.0.1
ARG aspnetcore_version=8.0.1
ARG framework=net8.0
ARG configuration=Release

# Installer image
FROM amd64/buildpack-deps:jammy-curl AS installer

ARG dotnet_version
ARG aspnetcore_version

# Retrieve .NET Runtime
RUN curl -fSL --output dotnet.tar.gz https://dotnetcli.azureedge.net/dotnet/Runtime/$dotnet_version/dotnet-runtime-$dotnet_version-linux-x64.tar.gz \
    && dotnet_sha512='cbd03325280ff93cd0edab71c5564a50bb2423980f63d04602914db917c9c811a0068d848cab07d82e3260bff6684ad7cffacc2f449c06fc0b0aa8f845c399b6' \
    && echo "$dotnet_sha512  dotnet.tar.gz" | sha512sum -c - \
    && mkdir -p /dotnet \
    && tar -oxzf dotnet.tar.gz -C /dotnet \
    && rm dotnet.tar.gz

# Retrieve ASP.NET Core
RUN curl -fSL --output aspnetcore.tar.gz https://dotnetcli.azureedge.net/dotnet/aspnetcore/Runtime/$aspnetcore_version/aspnetcore-runtime-$aspnetcore_version-linux-x64.tar.gz \
    && aspnetcore_sha512='64eecc0fc50f8c68205123355c43eae5ee29b7f6061a260315818960153fdf25f2bb25a51dd3f051e2362e228c032f2d0b9e7b6b476ac52141c17cfd8de0bfd2' \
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