# Retrospective

- The manual server build survived the .NET 10 upgrade; the separate root Dockerfile used by CI already existed beforehand. Compare each entry point with its own history before attributing differences to an upgrade.
- Ubuntu base-image package contents can change between releases. Check the new image directly: 26.04 no longer includes `adduser` or the Kerberos library supplied by the inspected 22.04 image.
- A successful installer stage validates downloads and checksums, but runtime compatibility needs execution in the final image as its configured user.
- Package command-line behavior can change too: use `usermod -aG` for supplementary group membership rather than the removed two-argument `addgroup` operation.
