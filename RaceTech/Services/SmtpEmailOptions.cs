namespace RaceTech.Services
{
    public class SmtpEmailOptions
    {
        public string Host { get; set; }
        public int Port { get; set; } = 587;
        public string Username { get; set; }
        public string Password { get; set; }
        public string FromAddress { get; set; }
        public string FromName { get; set; } = "RaceTech";
        public string TlsMode { get; set; } = "StartTls";

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(FromAddress);
    }

    public class PasswordResetOptions
    {
        public string PublicBaseUrl { get; set; }
        public int TokenLifetimeMinutes { get; set; } = 60;
        public int MaxRequestsPerWindow { get; set; } = 5;
        public int WindowMinutes { get; set; } = 15;
    }
}
