namespace StepWise.Configuration.Options;

public record StepWiseOptions
{
    public StepWiseDataOptions
    Data { get; set; } = new();
    public MailOptions
    Mail { get; set; } = new();
    public AuthOptions
    Auth { get; set; } = new();
    public DataProtectionOptions
    DataProtection { get; set; } = new();
}

public record StepWiseDataOptions {
    public bool
    AutoMigrate { get; set; }
    public string?
    DbHost { get; set; }
    public string?
    DbUsername { get; set; }
    public string?
    DbPassword { get; set; }
}

public record MailOptions {
    public string
    DefaultFromAddress { get; set; } = "noreply@localhost";
    public string
    DefaultFromName { get; set; } = "StepWise";
    public string
    DefaultSenderAddress { get; set; } = "mail@localhost";
    public string
    DefaultSenderName { get; set; } = "noreply";
    public string
    DefaultReplyAddress { get; set; } = "reply.localhost";
    public string
    DefaultReplyName { get; set; } = "noreply";
    public SmtpOptions
    Smtp { get; set; } = new();
}

public record SmtpOptions {
    public string?
    Host { get; set; } = "localhost";
    public int
    Port { get; set; } = 25;
    public bool
    UseStartTls { get; set; } = false;
    public bool
    UseTls { get; set; } = false;
    public string?
    Username { get; set; }
    public string?
    Password { get; set; }
}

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


public record DataProtectionOptions {
    public AwsSsmOptions?
    AwsSsm { get; set; }
}

public record AwsSsmOptions {
    public required string
    ParameterNamePrefix { get; set; }
}