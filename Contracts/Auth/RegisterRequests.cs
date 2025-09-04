namespace DemoSite.Contracts.Auth
{
    public record RegisterRequests
    {
        public string Email { get; set; }
        public string UserName { get; set; }
        public string Password { get; set; }
    }
}
