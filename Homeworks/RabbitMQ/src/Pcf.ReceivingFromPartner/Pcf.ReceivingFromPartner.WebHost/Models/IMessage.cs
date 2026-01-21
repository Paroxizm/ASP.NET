using System;
using Pcf.ReceivingFromPartner.Core.Domain;

namespace Pcf.ReceivingFromPartner.WebHost.Models;

public interface IMessage
{
    
}

public class PromoCodeDto
{
    public string Code { get; set; }
    public Guid PromoCodeId { get; set; }
    public Guid PartnerId { get; set; }
    public string ServiceInfo { get; set; }
    public string BeginDate { get; set; }
    public string EndDate { get; set; }
    public Guid PreferenceId { get; set; }
}

public class PromoCodeNotification : IMessage
{
    public PromoCodeDto PromoCode { get; set; }
    public Guid PartnerManagerId { get; set; }
    
}