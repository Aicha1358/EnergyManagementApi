using EnergyManagementApi.Common.Dto.Catalogue;
using EnergyManagementApi.Common.Dto.Tariffs;
using EnergyManagementApi.Common.Model;

namespace EnergyManagementApi.Business.Mapping
{
    public static class CatalogueMappings
    {
        public static DeviceCategoryDto ToDto(this DeviceCategory category) => new()
        {
            CategoryId = category.CategoryId,
            CategoryName = category.CategoryName,
            Description = category.Description
        };

        public static DeviceTemplateDto ToDto(this DeviceTemplate template) => new()
        {
            TemplateId = template.TemplateId,
            CategoryId = template.CategoryId,
            CategoryName = template.Category?.CategoryName ?? string.Empty,
            TemplateName = template.TemplateName,
            RatedPowerW = template.RatedPowerW,
            MinPowerW = template.MinPowerW,
            MaxPowerW = template.MaxPowerW,
            StandbyPowerW = template.StandbyPowerW,
            AvgDailyHours = template.AvgDailyHours,
            IsShiftable = template.IsShiftable,
            IsPortable = template.IsPortable
        };

        public static void ApplyFrom(this DeviceTemplate template, SaveDeviceTemplateRequest request)
        {
            template.CategoryId = request.CategoryId;
            template.TemplateName = request.TemplateName.Trim();
            template.RatedPowerW = request.RatedPowerW;
            template.MinPowerW = request.MinPowerW;
            template.MaxPowerW = request.MaxPowerW;
            template.StandbyPowerW = request.StandbyPowerW;
            template.AvgDailyHours = request.AvgDailyHours;
            template.IsShiftable = request.IsShiftable;
            template.IsPortable = request.IsPortable;
        }

        public static TariffDto ToDto(this Tariff tariff) => new()
        {
            TariffId = tariff.TariffId,
            TariffName = tariff.TariffName,
            Description = tariff.Description,
            Rates = tariff.TariffRates
                .OrderBy(r => r.RateId)
                .Select(r => new TariffRateDto
                {
                    RateId = r.RateId,
                    PeriodName = r.PeriodName,
                    StartHour = r.StartHour,
                    EndHour = r.EndHour,
                    PricePerKwh = r.PricePerKwh
                }).ToList()
        };
    }
}
