using AutoMapper;
using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.External;

namespace ErpIntegerationApi.MapperProfiles;

public class TenantUserMappingProfile : Profile
{
    public TenantUserMappingProfile()
    {
        CreateMap<CreateTenantUserRequestDto, TenantUser>()
            .ForMember(dest => dest.UserId,
                opt => opt.MapFrom(src => src.MobileNumber));

        CreateMap<UpdateTenantUserRequestDto, TenantUser>();
    }

}