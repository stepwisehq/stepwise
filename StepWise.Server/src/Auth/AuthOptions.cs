namespace StepWise.Configuration.Options;

public record AuthOptions {
    public bool
    AllowRegistration { get; set; } = false;
    public bool
    AutoCreateUserOrg { get; set; } = false;
    public OrganizationSignInPolicy? OrganizationPolicy { get; set; }
    public GoogleAuthOptions?
    Google { get; set; }
}

public record OpenIdConnectOptions {
    public required string ClientId { get; set; }
    public required string ClientSecret { get; set; }
}

public record GoogleAuthOptions : OpenIdConnectOptions {}

public record OrganizationSignInPolicy(int OrgId, string Revision, bool RequiresSso, DateTimeOffset? AccessUntil = null);
