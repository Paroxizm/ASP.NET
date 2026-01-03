using System.Threading.Tasks;

namespace Pcf.ReceivingFromPartner.WebHost.Models;

public interface IMessageBus
{
    Task SendMessage<T>(T message);
}