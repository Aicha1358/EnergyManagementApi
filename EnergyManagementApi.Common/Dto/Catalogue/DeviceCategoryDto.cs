namespace EnergyManagementApi.Common.Dto.Catalogue
{
    public class DeviceCategoryDto
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string? Description { get; set; }
    }
}
