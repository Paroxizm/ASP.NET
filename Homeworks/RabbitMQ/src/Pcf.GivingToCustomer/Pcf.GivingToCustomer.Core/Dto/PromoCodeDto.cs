using System;

namespace Pcf.GivingToCustomer.Core.Dto;

public class PromoCodeDto
{
    public string ServiceInfo { get; set; }

    public Guid PartnerId { get; set; }

    public Guid PromoCodeId { get; set; }

    public string PromoCode { get; set; }

    public Guid PreferenceId { get; set; }

    public string BeginDate { get; set; }

    public string EndDate { get; set; }
}