using System.Threading.Tasks;

namespace RaceTech.Services
{
    public interface ILabEmailSender
    {
        bool IsConfigured { get; }
        Task SendAsync(string email, string subject, string htmlBody, string textBody);
    }
}
