# Retrospective

Use Aspire's certificate integration instead of making every checkout provision
its own certificate. `AddViteApp` disables automatic HTTPS by default in 13.5.3;
changing an endpoint's URI scheme alone does not enable certificate injection.
`WithHttpsDeveloperCertificate()` enables the wrapper and updates the existing
endpoint, so a second HTTPS endpoint is unnecessary.

Resource readiness alone does not prove TLS works. A Vite process can be healthy
while serving HTTP behind an endpoint advertised as HTTPS. Validate an actual
HTTPS request and a backend request through the UI proxy.

On Linux, a valid user certificate and OpenSSL trust are separate checks. Include
the .NET trust directory in `SSL_CERT_DIR`; remote browsers need their own trust
installation of the public certificate.
