namespace DemoSite.Contracts.Auth
{
    public record LoginRequests
    {
        public string Email { get; set; }
        public string Password { get; set; }
    }
}
