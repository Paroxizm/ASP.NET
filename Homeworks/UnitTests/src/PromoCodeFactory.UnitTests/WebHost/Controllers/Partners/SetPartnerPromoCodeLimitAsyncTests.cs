using System.Threading.Tasks;
using Xunit;

namespace PromoCodeFactory.UnitTests.WebHost.Controllers.Partners
{
    public class SetPartnerPromoCodeLimitAsyncTests
    {
        [Fact]
        public async Task GetPartnerLimit_If_Partner_Not_Found_Should_Return_NotFound()
        {
            
        }
        
        [Fact]
        public async Task GetPartnerLimit_If_Limit_Not_Found_Should_Return_BadRequest()
        {
            
        }
        
        [Fact]
        public async Task GetPartnerLimit_If_Partner_Not_Active_Should_Return_BadRequest()
        {
            
        }

        [Fact]
        public async Task SetPartnerPromoCodeLimit_If_Partner_Not_Found_Shoult_Return_NotFound()
        {
            
        }
        
        [Fact]
        public async Task SetPartnerPromoCodeLimit_If_Limit_Not_Positive_Should_Return_BadRequest()
        {
            
        }
        
        //TODO: Add Unit Tests
        /*
         
Если партнер не найден, то также нужно выдать ошибку 404;
Если партнер заблокирован, то есть поле IsActive=false в классе Partner, то также нужно выдать ошибку 400;
Если партнеру выставляется лимит, то мы должны обнулить количество промокодов, которые партнер выдал NumberIssuedPromoCodes, если лимит закончился, то количество не обнуляется;
При установке лимита нужно отключить предыдущий лимит;
Лимит должен быть больше 0;
Нужно убедиться, что сохранили новый лимит в базу данных (это нужно проверить Unit-тестом);


Использовать именование: ИмяЕдиницыТестирования_Условие_ОжидаемыйРезультат;
Для Arrange этапа должен использоваться фабричный метод при определении данных;
Для Stub и Mock использовать Moq;
Для создания тестируемого класса, например, PartnersController можно использовать AutoFixture (https://habr.com/ru/post/262435/), чтобы избежать ошибок компиляции при добавлении новых зависимостей в конструктор или также использовать фабричный метод;
Для проверки утверждения в тестах должен использоваться FluentAssertions;
В качестве дополнительного условия тестовые данные должны формироваться с помощью Builder, если не будет использоваться AutoFixture, то Mock и Stub также должны настраиваться через Builder;
В качестве дополнительного условия можно провести рефакторинг PartnersController или только метода SetPartnerPromoCodeLimitAsync на свое усмотрение, может быть ввести дополнительные классы для повышения удобства тестирования и сопровождения, если появятся дополнительные классы и методы, то они тоже должны быть протестированы, принцип расположения тестов в проекте соответствующий тестам в примере (Например, WebHost/Controllers/PartnersControllerTests); Если будет сделан рефакторинг, то при сдаче ДЗ поясните какие классы были введены;
В качестве дополнительного условия можно добавить прогон тестов CI и при сдаче ДЗ прислать ссылку на прогон.
          
         */
    }
}