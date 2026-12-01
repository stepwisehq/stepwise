namespace StepWise.Configuration.Options;

public record AuthOptions {
    public bool
    AllowRegistration { get; set; } = false;
    public bool
    AutoCreateUserOrg { get; set; } = false;
    public GoogleAuthOptions?
    Google { get; set; }
}

public record OpenIdConnectOptions {
    public required string ClientId { get; set; }
    public required string ClientSecret { get; set; }
}

public record GoogleAuthOptions : OpenIdConnectOptions {}
