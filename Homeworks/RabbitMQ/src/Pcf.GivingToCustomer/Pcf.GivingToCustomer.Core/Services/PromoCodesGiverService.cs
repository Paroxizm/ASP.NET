using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Pcf.GivingToCustomer.Core.Abstractions.Repositories;
using Pcf.GivingToCustomer.Core.Domain;
using Pcf.GivingToCustomer.Core.Dto;

namespace Pcf.GivingToCustomer.Core.Services;

public class PromoCodesGiverService(
    ILogger<PromoCodesGiverService> logger,
    IRepository<Preference> preferencesRepository,
    IRepository<Customer> customersRepository,
    IRepository<PromoCode> promoCodesRepository)
{
    public async Task<bool?> GivePromoCodes(
        Guid preferenceId,
        PromoCodeDto promoCodeDto
    )
    {
        try
        {
            //Получаем предпочтение по имени
            var preference = await preferencesRepository.GetByIdAsync(preferenceId);

            if (preference == null)
                return false;

            //  Получаем клиентов с этим предпочтением:
            var customers = await customersRepository
                .GetWhere(d => d.Preferences.Any(x =>
                    x.Preference.Id == preference.Id));

            var promoCode = MapFromModel(promoCodeDto, preference, customers);

            await promoCodesRepository.AddAsync(promoCode);
            return true;
        }
        catch (Exception e)
        {
            logger.LogError("Failed to give promoCode: {msg}", e.Message);
            return null;
        }
    }

    private static PromoCode MapFromModel(PromoCodeDto promoCodeDto, Preference preference,
        IEnumerable<Customer> customers)
    {
        var promoCode = new PromoCode
        {
            Id = promoCodeDto.PromoCodeId,
            PartnerId = promoCodeDto.PartnerId,
            Code = promoCodeDto.PromoCode,
            ServiceInfo = promoCodeDto.ServiceInfo,
            BeginDate = DateTime.Parse(promoCodeDto.BeginDate),
            EndDate = DateTime.Parse(promoCodeDto.EndDate),
            Preference = preference,
            PreferenceId = preference.Id,
            Customers = new List<PromoCodeCustomer>()
        };

        foreach (var item in customers)
        {
            promoCode.Customers.Add(new PromoCodeCustomer()
            {
                CustomerId = item.Id,
                Customer = item,
                PromoCodeId = promoCode.Id,
                PromoCode = promoCode
            });
        }

        ;

        return promoCode;
    }
}