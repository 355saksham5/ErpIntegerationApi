using AutoMapper;
using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.External;
using ErpIntegerationApi.Repository;
using System.Data;

namespace ErpIntegerationApi.Business
{
    public class MarginDataService : IMarginDataService
    {
        private readonly IMarginDataRepository _marginDataRepository;
        private readonly IMapper _mapper;
        private readonly ILogger<MarginDataService> _logger;

        public MarginDataService(IMarginDataRepository marginDataRepository, IMapper mapper,
            ILogger<MarginDataService> logger)
        {
            _marginDataRepository = marginDataRepository;
            _mapper = mapper;
            _logger = logger;
        }
        public async Task<MarginData?> GetByProductIdAsync(Guid tenantId, string productId)
        {
            _logger.LogInformation(
                "Fetching margin data for TenantId: {TenantId}",
                tenantId);

            return await _marginDataRepository.GetByProductAsync(tenantId, productId);
        }

        public async Task<byte[]?> UpdateAsync(Guid tenantId, Guid productId, MarginDataRequestDto request)
        {
            var marginData = await GetByProductIdAsync(tenantId, productId.ToString());

            if (marginData == null)
            {
                _logger.LogWarning(
                    "Margin data not found for TenantId: {TenantId}, ProductId: {ProductId}", tenantId, productId);
                return null;
            }
            PopulateMarginModel(marginData, request);

            return await _marginDataRepository.UpdateAsync(marginData, null);
        }

        private static void PopulateMarginModel(MarginData margin, MarginDataRequestDto request)
        {
            margin.MarginAdmin = request.MarginAdmin ?? margin.MarginAdmin;
            margin.MarginSalesman = request.MarginSalesman ?? margin.MarginSalesman;
            margin.MarginDiamondRetailer = request.MarginDiamondRetailer ?? margin.MarginDiamondRetailer;
            margin.MarginGoldRetailer = request.MarginGoldRetailer ?? margin.MarginGoldRetailer;
            margin.MarginSilverRetailer = request.MarginSilverRetailer ?? margin.MarginSilverRetailer;
            margin.MarginCustomer = request.MarginCustomer ?? margin.MarginCustomer;
            margin.RowVersion = request.RowVersion ?? margin.RowVersion;
        }
    }
}
